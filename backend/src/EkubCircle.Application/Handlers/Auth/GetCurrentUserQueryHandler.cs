using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Auth;
using EkubCircle.Application.Queries.Auth;

namespace EkubCircle.Application.Handlers.Auth;

public class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, UserDto>
{
    private readonly IEkubDbContext _context;

    public GetCurrentUserQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<UserDto> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        if (user == null)
        {
            throw new KeyNotFoundException($"User with ID {request.UserId} was not found.");
        }

        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.Phone,
            Role = user.Role,
            WalletBalance = user.WalletBalance,
            PreferredLanguage = user.PreferredLanguage,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            LatePaymentCount = user.LatePaymentCount,
            CompletedCirclesCount = user.CompletedCirclesCount,
            LastLoginAt = user.LastLoginAt,
            CreatedAt = user.CreatedAt
        };
    }
}
