using MediatR;
using Microsoft.AspNetCore.Mvc;
using OneClickEcho.App.Abstractions;
using OneClickEcho.App.Abstractions.Queries;
using OneClickEcho.App.Infrastructure.Utils;
using OneClickEcho.Application.ApiMessage.Commands.SendApiMessage;
using OneClickEcho.Application.ApiMessage.Queries.GetApiMessageStatus;
using OneClickEcho.Application.ApiMessage.Queries.GetApiMessages;
using OneClickEcho.Application.ApiMessage.Queries.GetApiViberUsage;
using OneClickEcho.Application.Lead.Queries.GetBlockedPhones;
using OneClickEcho.Domain.Common.Shared;

namespace OneClickEcho.App.Controllers;

[Route("api/Message")]
public class ApiMessageController(IMediator mediator) : ApiController(mediator)
{
    /// <summary>
    /// Enqueues a message for async send. Response includes initial status; poll status endpoint for delivery updates.
    /// </summary>
    [HttpPost("Send"), IgnoreAntiforgeryToken, Produces("application/json")]
    public async Task<IActionResult> SendApiMessage([FromBody] SendApiMessageCommand sendApiMessageCommand, CancellationToken cancellationToken)
    {
        Result<SendApiMessageResponse> response = await Mediator.Send(sendApiMessageCommand, cancellationToken);
        if (response.IsSuccess)
        {
            return Ok(response.Value);
        }

        if (response.Error.Code == "ApiMessage.DuplicateSameDay")
        {
            return Conflict(response.Error);
        }

        if (response.Error.Code == "Company.InvalidApiPassword")
        {
            return Unauthorized(response.Error);
        }

        return NotFound(response.Error);
    }

    /// <summary>
    /// Public status poll (same auth as Send: companyId + apiPassword). Delivery is updated by background jobs.
    /// </summary>
    [HttpGet("{id:guid}/status"), IgnoreAntiforgeryToken, Produces("application/json")]
    public async Task<IActionResult> GetApiMessageStatus(
        [FromRoute] Guid id,
        [FromQuery] Guid companyId,
        [FromQuery] string apiPassword,
        CancellationToken cancellationToken)
    {
        GetApiMessageStatusQuery query = new(id, companyId, apiPassword ?? string.Empty);
        Result<GetApiMessageStatusResponse> response = await Mediator.Send(query, cancellationToken);

        if (!response.IsSuccess)
        {
            if (response.Error.Code == "ApiMessage.NotFound")
            {
                return NotFound(response.Error);
            }

            return Unauthorized(response.Error);
        }

        return Ok(response.Value);
    }

    /// <summary>
    /// Phones this company must not message: unsubscribed, blacklisted, or both.
    /// Same auth as Send: companyId + apiPassword.
    /// </summary>
    [HttpGet("blocked"), IgnoreAntiforgeryToken, Produces("application/json")]
    public async Task<IActionResult> GetBlockedPhones(
        [FromQuery] Guid companyId,
        [FromQuery] string apiPassword,
        CancellationToken cancellationToken)
    {
        Result<GetBlockedPhonesResponse> response = await Mediator.Send(
            new GetBlockedPhonesQuery(companyId, apiPassword ?? string.Empty),
            cancellationToken);

        if (!response.IsSuccess)
        {
            return Unauthorized(response.Error);
        }

        return Ok(response.Value);
    }

    /// <summary>
    /// Current Viber usage for this company. Same auth as Send: companyId + apiPassword.
    /// fromDate/toDate (or startDate/endDate) limit the count to those days, inclusive.
    /// Without dates, the period is the current UTC month through now.
    /// </summary>
    [HttpGet("usage"), IgnoreAntiforgeryToken, Produces("application/json")]
    public async Task<IActionResult> GetApiViberUsage(
        [FromQuery] Guid companyId,
        [FromQuery] string apiPassword,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        [FromQuery] string? fromDate,
        [FromQuery] string? toDate,
        CancellationToken cancellationToken)
    {
        Result<GetApiViberUsageResponse> response = await Mediator.Send(
            new GetApiViberUsageQuery(
                companyId,
                apiPassword ?? string.Empty,
                FirstDate(fromDate, startDate),
                FirstDate(toDate, endDate)),
            cancellationToken);

        if (!response.IsSuccess)
        {
            if (response.Error.Code == "ApiMessage.InvalidPeriod")
            {
                return BadRequest(response.Error);
            }

            return Unauthorized(response.Error);
        }

        return Ok(response.Value);
    }

    private static string? FirstDate(string? preferred, string? fallback) =>
        string.IsNullOrWhiteSpace(preferred) ? fallback : preferred;
    
    [HttpGet, Produces("application/json")]
    public async Task<IActionResult> GetApiMessages([FromQuery] PagedQueryParams pagedQueryParams, CancellationToken cancellationToken)
    {
        pagedQueryParams.Filter = UpdateFilter.WithCompanyId(User, pagedQueryParams.Filter);

        GetApiMessagesQuery query = pagedQueryParams.ConvertToBasePagedQuery<GetApiMessagesQuery>();

        if ((!User.IsInRole("Administrator") && !string.IsNullOrEmpty(query.Filter) && !query.Filter.Contains("CompanyId")) ||
            (!User.IsInRole("Administrator") && string.IsNullOrEmpty(query.Filter)))
        {
            return BadRequest("You are not authorized to filter by CompanyId.");
        }

        Result<GetApiMessagesResponse> response = await Mediator.Send(query, cancellationToken);

        return response.IsSuccess ? Ok(response.Value) : NotFound(response.Error);
    }
}