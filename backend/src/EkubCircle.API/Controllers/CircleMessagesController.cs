using System.Security.Claims;
using EkubCircle.Application.Commands.Messages;
using EkubCircle.Application.DTOs.Messages;
using EkubCircle.Application.Queries.Messages;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EkubCircle.API.Controllers;

[Authorize]
[ApiController]
[Route("api/circles/{circleId:int}/messages")]
public class CircleMessagesController : ControllerBase
{
    private readonly ISender _sender;

    public CircleMessagesController(ISender sender)
    {
        _sender = sender;
    }

    private int GetCurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    [ProducesResponseType(typeof(List<CircleMessageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMessages(int circleId)
    {
        try
        {
            var messages = await _sender.Send(new GetCircleMessagesQuery(circleId, GetCurrentUserId()));
            return Ok(messages);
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

    [HttpPost]
    [ProducesResponseType(typeof(CircleMessageDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> PostMessage(int circleId, [FromBody] PostCircleMessageRequestDto request)
    {
        try
        {
            var message = await _sender.Send(new PostCircleMessageCommand(circleId, GetCurrentUserId(), request.Content, request.IsAnnouncement, request.IsPinned));
            return StatusCode(StatusCodes.Status201Created, message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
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

    [HttpDelete("{messageId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteMessage(int circleId, int messageId)
    {
        try
        {
            await _sender.Send(new DeleteCircleMessageCommand(circleId, messageId, GetCurrentUserId()));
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
    }
}
