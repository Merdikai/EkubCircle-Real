using MediatR;
using EkubCircle.Application.Commands.Profile;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Auth;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Profile;

public class UpdateProfileCommandHandler : IRequestHandler<UpdateProfileCommand, UserDto>
{
    private readonly IEkubDbContext _context;

    public UpdateProfileCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<UserDto> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 2)
            throw new ArgumentException("Full name must be at least 2 characters.");

        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        user.FullName = request.FullName.Trim();
        user.Phone = request.PhoneNumber?.Trim();
        user.Bio = request.Bio?.Trim();
        if (!string.IsNullOrWhiteSpace(request.PreferredLanguage))
        {
            user.PreferredLanguage = request.PreferredLanguage.Trim().ToLower() == "am" ? "am" : "en";
        }
        if (request.AvatarUrl != null)
        {
            user.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        }

        _context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            ActorName = user.FullName,
            Action = "PROFILE_UPDATED",
            EntityType = "User",
            EntityId = user.Id,
            Summary = $"{user.FullName} updated profile settings.",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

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
            LastLoginAt = user.LastLoginAt,
            CreatedAt = user.CreatedAt
        };
    }
}

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, bool>
{
    private readonly IEkubDbContext _context;
    private readonly IPasswordHasher _passwordHasher;

    public ChangePasswordCommandHandler(IEkubDbContext context, IPasswordHasher passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<bool> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            throw new ArgumentException("New password must be at least 6 characters.");

        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);

        _context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            ActorName = user.FullName,
            Action = "PASSWORD_CHANGED",
            EntityType = "User",
            EntityId = user.Id,
            Summary = "Account password was successfully updated.",
            Severity = AuditSeverity.Security,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
