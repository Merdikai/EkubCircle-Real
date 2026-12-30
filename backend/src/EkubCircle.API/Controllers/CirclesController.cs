using EkubCircle.Application.Commands.Circles;
using EkubCircle.Application.Queries.Circles;
using EkubCircle.Application.DTOs.Circles;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace EkubCircle.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CirclesController : ApiControllerBase
{
    private readonly ISender _sender;
    private readonly IMemoryCache _cache;

    public CirclesController(ISender sender, IMemoryCache cache)
    {
        _sender = sender;
        _cache = cache;
    }

    private int GetCurrentUserId() => GetCurrentUserIdOrThrow();

    /// <summary>
    /// Create a new Ekub circle
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCircle([FromBody] CreateCircleRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Circle name is required." });
        }

        try
        {
            var userId = GetCurrentUserId();
            var command = new CreateCircleCommand(
                userId,
                request.Name,
                request.ContributionAmount,
                request.MeetingLabel,
                request.Description,
                request.Category,
                request.IsPublic,
                request.MaxMembers,
                request.GracePeriodHours,
                request.LateFeePercent,
                request.OrganizerFeePercent,
                request.MeetingLocation,
                request.Rules
            );
            var circle = await _sender.Send(command);
            return CreatedAtAction(nameof(GetCircleById), new { id = circle.Id }, circle);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get all circles the current user belongs to
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<CircleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCircles([FromQuery] string? status)
    {
        var userId = GetCurrentUserId();
        var query = new GetUserCirclesQuery(userId, status);
        var circles = await _sender.Send(query);
        return Ok(circles);
    }

    /// <summary>
    /// Get details of a specific circle including members and current round
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCircleById(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetCircleByIdQuery(id, userId);
            var circle = await _sender.Send(query);
            return Ok(circle);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get all members of a circle
    /// </summary>
    [HttpGet("{id:int}/members")]
    [ProducesResponseType(typeof(List<CircleMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCircleMembers(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetCircleByIdQuery(id, userId);
            var circle = await _sender.Send(query);
            return Ok(circle.Members);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Add a member to a forming circle by registered email (Organizer only)
    /// </summary>
    [HttpPost("{id:int}/members")]
    [ProducesResponseType(typeof(CircleMemberDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddMember(int id, [FromBody] AddMemberRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Member email is required." });
        }

        try
        {
            var userId = GetCurrentUserId();
            var command = new AddMemberCommand(id, userId, request.Email);
            var member = await _sender.Send(command);
            return StatusCode(StatusCodes.Status201Created, member);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Remove a member from a forming circle (Organizer only)
    /// </summary>
    [HttpDelete("{id:int}/members/{memberId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(int id, int memberId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var command = new RemoveMemberCommand(id, userId, memberId);
            await _sender.Send(command);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Reorder payout rotation sequence for a forming circle (Organizer only)
    /// </summary>
    [HttpPut("{id:int}/members/reorder")]
    [ProducesResponseType(typeof(List<CircleMemberDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReorderMembers(int id, [FromBody] ReorderMembersRequestDto request)
    {
        var members = await _sender.Send(new ReorderMembersCommand(id, GetCurrentUserId(), request.OrderedMemberIds));
        return Ok(members);
    }

    /// <summary>
    /// Start the circle: locks member list, sets deterministic payout order, and generates rounds
    /// </summary>
    [HttpPost("{id:int}/start")]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> StartCircle(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var command = new StartCircleCommand(id, userId);
            var circle = await _sender.Send(command);
            return Ok(circle);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Discover public forming Ekub circles open for join requests
    /// </summary>
    [HttpGet("discover")]
    [ProducesResponseType(typeof(List<CircleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DiscoverCircles([FromQuery] string? category = null, [FromQuery] string? search = null)
    {
        var userId = GetCurrentUserId();
        var circles = await _sender.Send(new DiscoverCirclesQuery(userId, category, search));
        return Ok(circles);
    }

    /// <summary>
    /// Join a forming Ekub circle directly using its unique invite code
    /// </summary>
    [HttpPost("join-by-code")]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> JoinByInviteCode([FromBody] JoinByInviteCodeRequestDto request)
    {
        var circle = await _sender.Send(new JoinCircleByInviteCodeCommand(GetCurrentUserId(), request.InviteCode));
        return Ok(circle);
    }

    /// <summary>
    /// Pause an active circle temporarily (Organizer only)
    /// </summary>
    [HttpPost("{id:int}/pause")]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> PauseCircle(int id)
    {
        var circle = await _sender.Send(new PauseCircleCommand(id, GetCurrentUserId()));
        _cache.Remove($"circle-summary-{id}");
        return Ok(circle);
    }

    /// <summary>
    /// Resume a paused circle (Organizer only)
    /// </summary>
    [HttpPost("{id:int}/resume")]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResumeCircle(int id)
    {
        var circle = await _sender.Send(new ResumeCircleCommand(id, GetCurrentUserId()));
        _cache.Remove($"circle-summary-{id}");
        return Ok(circle);
    }

    /// <summary>
    /// Cancel a forming/active/paused circle and refund open-round contributions (Creator only)
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelCircle(int id)
    {
        var circle = await _sender.Send(new CancelCircleCommand(id, GetCurrentUserId()));
        _cache.Remove($"circle-summary-{id}");
        return Ok(circle);
    }

    /// <summary>
    /// Regenerate the shareable invite code for a circle (Organizer only)
    /// </summary>
    [HttpPost("{id:int}/regenerate-code")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RegenerateInviteCode(int id)
    {
        var code = await _sender.Send(new RegenerateInviteCodeCommand(id, GetCurrentUserId()));
        return Ok(new { inviteCode = code });
    }

    /// <summary>
    /// Leave a forming circle (non-creator members)
    /// </summary>
    [HttpPost("{id:int}/leave")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LeaveCircle(int id)
    {
        await _sender.Send(new LeaveCircleCommand(id, GetCurrentUserId()));
        return NoContent();
    }

    /// <summary>
    /// Update settings for a forming circle (Organizer only)
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CircleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateCircle(int id, [FromBody] UpdateCircleRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var updated = await _sender.Send(new UpdateCircleCommand(
                id,
                userId,
                request.Name,
                request.Description,
                request.Category,
                request.IsPublic,
                request.ContributionAmount,
                request.MeetingLabel,
                request.MaxMembers,
                request.GracePeriodHours,
                request.LateFeePercent,
                request.OrganizerFeePercent,
                request.MeetingLocation,
                request.Rules
            ));
            _cache.Remove($"circle-summary-{id}");
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Delete a forming/draft circle (Creator only)
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCircle(int id)
    {
        try
        {
            await _sender.Send(new DeleteCircleCommand(id, GetCurrentUserId()));
            _cache.Remove($"circle-summary-{id}");
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Extra Credit: Completed-circle audit summary and metrics report (cached for completed circles).
    /// </summary>
    [HttpGet("{id:int}/summary")]
    [ProducesResponseType(typeof(CircleSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCircleSummary(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetCircleSummaryQuery(id, userId);
            // Authorize first, then return cached completed-circle summary when available
            var summary = await _sender.Send(query);
            var cacheKey = $"circle-summary-{id}";

            if (string.Equals(summary.Status, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                if (_cache.TryGetValue<CircleSummaryDto>(cacheKey, out var cached) && cached != null)
                {
                    return Ok(cached);
                }
                _cache.Set(cacheKey, summary, TimeSpan.FromMinutes(10));
            }
            return Ok(summary);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }
}
