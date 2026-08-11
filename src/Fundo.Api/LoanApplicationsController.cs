using Fundo.Application;
using Fundo.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Fundo.Api;

/// <summary>
/// Thin submit endpoint. Status code IS the created-vs-updated signal
/// (design D2): 201 new / 200 updated / 422 rule denial / 400 invalid.
/// </summary>
[ApiController]
[Route("api/loan-applications")]
public sealed class LoanApplicationsController : ControllerBase
{
    private readonly LoanApplicationService _service;

    public LoanApplicationsController(LoanApplicationService service)
    {
        _service = service;
    }

    [HttpPost]
    public IActionResult Submit([FromBody] SubmitLoanApplicationRequest body)
    {
        var valid = LoanApplicationRequest.TryCreate(
            body.FullName,
            body.Ssn,
            body.Amount,
            body.State,
            body.Address,
            body.CompanyName,
            out var request,
            out var errors);

        if (!valid)
        {
            return BadRequest(new { errors });
        }

        var outcome = _service.Submit(request!);

        if (!outcome.IsApproved)
        {
            return UnprocessableEntity(new { decision = "Denied", reason = outcome.DenialReason });
        }

        var result = outcome.Result!;
        var response = new
        {
            applicationId = result.ApplicationId,
            amount = request!.Amount,
            status = "Approved",
        };

        return result.Created
            ? StatusCode(StatusCodes.Status201Created, response)
            : Ok(response);
    }
}

/// <summary>HTTP request body for the loan application submit endpoint.</summary>
public sealed record SubmitLoanApplicationRequest(
    string? FullName,
    string? Ssn,
    decimal Amount,
    string? State,
    string? Address,
    string? CompanyName);
