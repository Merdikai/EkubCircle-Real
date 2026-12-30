using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Auth;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Auth;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Auth;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, AuthResponseDto>
{
    private readonly IEkubDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public RegisterUserCommandHandler(
        IEkubDbContext context,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<AuthResponseDto> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 2 || request.FullName.Trim().Length > 150)
        {
            throw new ArgumentException("Full name must be between 2 and 150 characters.");
        }

        var normalizedEmail = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedEmail) || !normalizedEmail.Contains('@') || !normalizedEmail.Contains('.'))
        {
            throw new ArgumentException("A valid email address is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            throw new ArgumentException("Password must be at least 8 characters long.");
        }

        if (System.Text.Encoding.UTF8.GetByteCount(request.Password) > 72)
        {
            throw new ArgumentException("Password cannot exceed 72 bytes.");
        }

        var existingUser = await _context.Users
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (existingUser)
        {
            throw new InvalidOperationException("A user with this email address already exists.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            Phone = request.PhoneNumber?.Trim(),
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            Role = UserRole.NormalizePublicRegistrationRole(request.Role),
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        _context.AuditLogs.Add(new AuditLog
        {
            ActorName = user.FullName,
            Action = "USER_REGISTERED",
            EntityType = "User",
            Summary = $"New {user.Role} account registered ({user.Email}).",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);

        var tokenResult = _tokenService.GenerateToken(user);

        return new AuthResponseDto
        {
            Token = tokenResult.Token,
            ExpiresAt = tokenResult.ExpiresAt,
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.Phone,
                Role = user.Role,
                PreferredLanguage = user.PreferredLanguage,
                LatePaymentCount = user.LatePaymentCount,
                CompletedCirclesCount = user.CompletedCirclesCount,
                CreatedAt = user.CreatedAt
            }
        };
    }
}
