using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Payments;
using EkubCircle.Application.Queries.Payments;

namespace EkubCircle.Application.Handlers.Payments;

public class GetPaymentsQueryHandler : IRequestHandler<GetPaymentsQuery, List<PaymentDto>>
{
    private readonly IEkubDbContext _context;

    public GetPaymentsQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<List<PaymentDto>> Handle(GetPaymentsQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Payments
            .AsNoTracking()
            .Include(p => p.Round)
                .ThenInclude(r => r!.Circle)
            .Include(p => p.Member)
                .ThenInclude(m => m!.User)
            .AsQueryable();

        // Authorization / IDOR prevention
        if (request.CircleId.HasValue && request.CircleId.Value > 0)
        {
            var canAccessCircle = await _context.Circles
                .AnyAsync(c => c.Id == request.CircleId.Value &&
                               (c.CreatedByUserId == request.UserId || c.Members.Any(m => m.UserId == request.UserId)),
                    cancellationToken);

            if (!canAccessCircle)
            {
                throw new UnauthorizedAccessException("You are not authorized to view payments for this circle.");
            }

            query = query.Where(p => p.Round != null && p.Round.CircleId == request.CircleId.Value);
        }

        if (request.RoundId.HasValue && request.RoundId.Value > 0)
        {
            var roundCircleId = await _context.Rounds
                .Where(r => r.Id == request.RoundId.Value)
                .Select(r => (int?)r.CircleId)
                .FirstOrDefaultAsync(cancellationToken);

            if (roundCircleId.HasValue)
            {
                var canAccessRound = await _context.Circles
                    .AnyAsync(c => c.Id == roundCircleId.Value &&
                                   (c.CreatedByUserId == request.UserId || c.Members.Any(m => m.UserId == request.UserId)),
                        cancellationToken);

                if (!canAccessRound)
                {
                    throw new UnauthorizedAccessException("You are not authorized to view payments for this round.");
                }
            }

            query = query.Where(p => p.RoundId == request.RoundId.Value);
        }

        if ((!request.CircleId.HasValue || request.CircleId.Value <= 0) &&
            (!request.RoundId.HasValue || request.RoundId.Value <= 0))
        {
            var allowedCircleIds = await _context.Circles
                .Where(c => c.CreatedByUserId == request.UserId || c.Members.Any(m => m.UserId == request.UserId))
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);

            query = query.Where(p => p.Round != null && allowedCircleIds.Contains(p.Round.CircleId));
        }

        var payments = await query
            .OrderByDescending(p => p.PaidAt)
            .ToListAsync(cancellationToken);

        return payments.Select(p => new PaymentDto
        {
            Id = p.Id,
            RoundId = p.RoundId,
            RoundNumber = p.Round?.RoundNumber ?? 0,
            MemberId = p.MemberId,
            MemberName = p.Member?.User?.FullName ?? string.Empty,
            Amount = p.Amount,
            PenaltyAmount = p.PenaltyAmount,
            PaymentType = p.PaymentType,
            ChanceCount = p.ChanceCount,
            Status = p.Status,
            PaymentMethod = p.PaymentMethod,
            TransactionReference = p.TransactionReference,
            ReceiptUrl = p.ReceiptUrl,
            Notes = p.Notes,
            RejectionReason = p.RejectionReason,
            IsLate = p.IsLate,
            PaidAt = p.PaidAt,
            VerifiedByUserId = p.VerifiedByUserId,
            VerifiedAt = p.VerifiedAt
        }).ToList();
    }
}
