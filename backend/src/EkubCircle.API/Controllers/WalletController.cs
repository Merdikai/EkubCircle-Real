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
public class WalletController : ApiControllerBase
{
    private readonly ISender _sender;
    private readonly IConfiguration _configuration;

    public WalletController(ISender sender, IConfiguration configuration)
    {
        _sender = sender;
        _configuration = configuration;
    }

    private int GetCurrentUserId() => GetCurrentUserIdOrThrow();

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
        if (!_configuration.GetValue("Wallet:AllowDirectDeposits", false))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Direct unverified wallet deposits are disabled in this environment. Use an authorized payment gateway." });
        }

        try
        {
            var tx = await _sender.Send(new DepositWalletCommand(GetCurrentUserId(), request.Amount, request.Channel, request.Notes, request.DestinationAccount));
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
            var tx = await _sender.Send(new WithdrawWalletCommand(GetCurrentUserId(), request.Amount, request.Channel, request.Notes, request.DestinationAccount));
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
