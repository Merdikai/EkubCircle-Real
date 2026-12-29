using EkubCircle.Application.Commands.Notifications;
using EkubCircle.Application.DTOs.Notifications;
using EkubCircle.Application.Queries.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EkubCircle.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ApiControllerBase
{
    private readonly ISender _sender;

    public NotificationsController(ISender sender)
    {
        _sender = sender;
    }

    private int GetCurrentUserId() => GetCurrentUserIdOrThrow();

    /// <summary>
    /// Get current user's notifications
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications([FromQuery] bool? unreadOnly)
    {
        var query = new GetUserNotificationsQuery
        {
            UserId = GetCurrentUserId(),
            UnreadOnly = unreadOnly
        };

        var result = await _sender.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Mark a notification as read
    /// </summary>
    [HttpPut("{id:int}/read")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var command = new MarkNotificationAsReadCommand
        {
            NotificationId = id,
            UserId = GetCurrentUserId()
        };

        var result = await _sender.Send(command);
        return Ok(new { success = result });
    }

    /// <summary>
    /// Mark all notifications for the current user as read
    /// </summary>
    [HttpPut("read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var count = await _sender.Send(new MarkAllNotificationsAsReadCommand(GetCurrentUserId()));
        return Ok(new { success = true, updatedCount = count });
    }

    /// <summary>
    /// Delete a notification belonging to the current user
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteNotification(int id)
    {
        await _sender.Send(new DeleteNotificationCommand(id, GetCurrentUserId()));
        return NoContent();
    }
}
