using EkubCircle.Application.DTOs.Audit;
using EkubCircle.Application.Queries.Audit;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EkubCircle.API.Controllers;

[Authorize]
[ApiController]
[Route("api/audit-logs")]
public class AuditLogsController : ApiControllerBase
{
    private readonly ISender _sender;

    public AuditLogsController(ISender sender)
    {
        _sender = sender;
    }

    private int GetCurrentUserId() => GetCurrentUserIdOrThrow();

    [HttpGet]
    [HttpGet("/api/circles/{circleId:int}/audit-logs")]
    [ProducesResponseType(typeof(List<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs(
        int? circleId = null,
        [FromQuery] int limit = 50,
        [FromQuery] string? severity = null,
        [FromQuery] string? action = null)
    {
        var logs = await _sender.Send(new GetAuditLogsQuery(GetCurrentUserId(), circleId, limit, severity, action));
        return Ok(logs);
    }

    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportAuditLogsCsv(
        [FromQuery] int? circleId = null,
        [FromQuery] string? severity = null,
        [FromQuery] string? action = null)
    {
        var logs = await _sender.Send(new GetAuditLogsQuery(GetCurrentUserId(), circleId, 200, severity, action));
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Id,CircleId,ActorName,Action,Severity,EntityType,EntityId,CreatedAtUtc,Summary");
        foreach (var l in logs)
        {
            static string Esc(string? s)
            {
                var raw = s ?? string.Empty;
                if (raw.Length > 0 && raw[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n') raw = "'" + raw;
                return $"\"{raw.Replace("\"", "\"\"")}\"";
            }
            sb.AppendLine($"{l.Id},{l.CircleId},{Esc(l.ActorName)},{Esc(l.Action)},{Esc(l.Severity)},{Esc(l.EntityType)},{l.EntityId},{l.CreatedAt:O},{Esc(l.Summary)}");
        }
        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", $"ekub-audit-export-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
