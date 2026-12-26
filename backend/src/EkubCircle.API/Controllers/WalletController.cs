using System.Security.Claims;
using EkubCircle.Application.Commands.Wallet;
using EkubCircle.Application.DTOs.Wallet;
using EkubCircle.Application.Queries.Wallet;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EkubCircle.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class WalletController : ControllerBase
{
    private readonly ISender _sender;

    public WalletController(ISender sender)
    {
        _sender = sender;
    }

    private int GetCurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    [ProducesResponseType(typeof(WalletSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWalletSummary([FromQuery] string? type = null)
    {
        var summary = await _sender.Send(new GetWalletSummaryQuery(GetCurrentUserId(), type));
        return Ok(summary);
    }

    [HttpPost("deposit")]
    [ProducesResponseType(typeof(WalletTransactionDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Deposit([FromBody] WalletActionRequestDto request)
    {
        try
        {
            var tx = await _sender.Send(new DepositWalletCommand(GetCurrentUserId(), request.Amount, request.Channel, request.Notes));
            return StatusCode(StatusCodes.Status201Created, tx);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("withdraw")]
    [ProducesResponseType(typeof(WalletTransactionDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Withdraw([FromBody] WalletActionRequestDto request)
    {
        try
        {
            var tx = await _sender.Send(new WithdrawWalletCommand(GetCurrentUserId(), request.Amount, request.Channel, request.Notes));
            return StatusCode(StatusCodes.Status201Created, tx);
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
}
