using MediatR;
using EkubCircle.Application.DTOs.Auth;

namespace EkubCircle.Application.Commands.Profile;

public record UpdateProfileCommand(int UserId, string FullName, string? PhoneNumber, string? Bio, string? PreferredLanguage, string? AvatarUrl) : IRequest<UserDto>;
public record ChangePasswordCommand(int UserId, string CurrentPassword, string NewPassword) : IRequest<bool>;
