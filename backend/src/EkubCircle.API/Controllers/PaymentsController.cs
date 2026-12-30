using EkubCircle.Application.Commands.Payments;
using EkubCircle.Application.Queries.Payments;
using EkubCircle.Application.DTOs.Payments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EkubCircle.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ApiControllerBase
{
    private readonly ISender _sender;

    public PaymentsController(ISender sender)
    {
        _sender = sender;
    }

    private int GetCurrentUserId() => GetCurrentUserIdOrThrow();

    /// <summary>
    /// Record a member contribution payment for a round (Organizer/Admin only).
    /// Prevents duplicate contributions for the same round.
    /// </summary>
    [HttpPost]
    [HttpPost("/api/rounds/{roundId:int}/payments")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecordPayment([FromBody] RecordPaymentRequestDto request, int? roundId = null)
    {
        var effectiveRoundId = roundId.HasValue && roundId.Value > 0 ? roundId.Value : request.RoundId;
        var effectiveMemberId = request.EffectiveMemberId;

        if (effectiveRoundId <= 0 || effectiveMemberId <= 0 || request.Amount <= 0)
        {
            return BadRequest(new { message = "RoundId, MemberId, and a positive Amount are required." });
        }

        try
        {
            var userId = GetCurrentUserId();
            var command = new RecordPaymentCommand(
                userId,
                effectiveRoundId,
                effectiveMemberId,
                request.Amount,
                request.PaymentMethod,
                request.Notes,
                request.IsLate,
                request.ReceiptUrl
            );
            var payment = await _sender.Send(command);
            return StatusCode(StatusCodes.Status201Created, payment);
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
    /// Verify a pending member self-payment (Organizer only)
    /// </summary>
    [HttpPost("{id:int}/verify")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyPayment(int id)
    {
        var payment = await _sender.Send(new VerifyPaymentCommand(id, GetCurrentUserId()));
        return Ok(payment);
    }

    /// <summary>
    /// Reject a pending member self-payment with optional reason (Organizer only)
    /// </summary>
    [HttpPost("{id:int}/reject")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RejectPayment(int id, [FromBody] RejectPaymentRequestDto? request = null)
    {
        var payment = await _sender.Send(new RejectPaymentCommand(id, GetCurrentUserId(), request?.Reason));
        return Ok(payment);
    }

    /// <summary>
    /// Get payment audit history filtered by circleId or roundId
    /// </summary>
    [HttpGet]
    [HttpGet("/api/circles/{circleId:int}/history")]
    [HttpGet("/api/history")]
    [ProducesResponseType(typeof(List<PaymentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPayments(int? circleId, [FromQuery] int? roundId)
    {
        var userId = GetCurrentUserId();
        var query = new GetPaymentsQuery(circleId, roundId, userId);
        var payments = await _sender.Send(query);
        return Ok(payments);
    }

    /// <summary>
    /// Export payment audit history as RFC 4180 CSV file (formula-injection hardened)
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportPaymentsCsv([FromQuery] int? circleId, [FromQuery] int? roundId)
    {
        var userId = GetCurrentUserId();
        var payments = await _sender.Send(new GetPaymentsQuery(circleId, roundId, userId));

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Id,RoundNumber,MemberName,AmountETB,PenaltyETB,Type,Method,Reference,IsLate,Status,PaidAtUtc,Notes");
        foreach (var p in payments)
        {
            static string Esc(string? s)
            {
                var raw = s ?? string.Empty;
                if (raw.Length > 0 && raw[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n')
                {
                    raw = "'" + raw;
                }
                return $"\"{raw.Replace("\"", "\"\"")}\"";
            }
            sb.AppendLine($"{p.Id},{p.RoundNumber},{Esc(p.MemberName)},{p.Amount:F2},{p.PenaltyAmount:F2},{Esc(p.PaymentType)},{Esc(p.PaymentMethod)},{Esc(p.TransactionReference)},{p.IsLate},{Esc(p.Status)},{p.PaidAt:O},{Esc(p.Notes)}");
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv; charset=utf-8", $"ekub-payments-export-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
