using System.Security.Claims;
using EkubCircle.Application.DTOs.Audit;
using EkubCircle.Application.Queries.Audit;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EkubCircle.API.Controllers;

[Authorize]
[ApiController]
[Route("api/audit-logs")]
public class AuditLogsController : ControllerBase
{
    private readonly ISender _sender;

    public AuditLogsController(ISender sender)
    {
        _sender = sender;
    }

    private int GetCurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    [HttpGet("/api/circles/{circleId:int}/audit-logs")]
    [ProducesResponseType(typeof(List<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs(int? circleId = null, [FromQuery] int limit = 50)
    {
        try
        {
            var logs = await _sender.Send(new GetAuditLogsQuery(GetCurrentUserId(), circleId, limit));
            return Ok(logs);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }
}
