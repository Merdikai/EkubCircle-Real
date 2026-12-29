using MediatR;
using EkubCircle.Application.DTOs.Audit;

namespace EkubCircle.Application.Queries.Audit;

public record GetAuditLogsQuery(int UserId, int? CircleId = null, int Limit = 50, string? Severity = null, string? Action = null) : IRequest<List<AuditLogDto>>;
