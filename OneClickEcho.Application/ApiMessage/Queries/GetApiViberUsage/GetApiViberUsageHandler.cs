using System.Globalization;
using OneClickEcho.Application.Common.Messaging;
using OneClickEcho.Domain.Common.Shared;
using OneClickEcho.Domain.CompanyAggregate;
using OneClickEcho.Domain.CompanyAggregate.Repositories;
using OneClickEcho.Domain.CompanyAggregate.ValueObjects;

namespace OneClickEcho.Application.ApiMessage.Queries.GetApiViberUsage;

public sealed class GetApiViberUsageHandler(ICompanyRepository companyRepository)
    : IQueryHandler<GetApiViberUsageQuery, GetApiViberUsageResponse>
{
    public async Task<Result<GetApiViberUsageResponse>> Handle(
        GetApiViberUsageQuery request,
        CancellationToken cancellationToken)
    {
        CompanyId companyId = CompanyId.Create(request.CompanyId);
        if (!await companyRepository.CompanyApiValidation(companyId, request.ApiPassword, cancellationToken))
        {
            return Result.Failure<GetApiViberUsageResponse>(new Error(
                "Company.InvalidApiPassword",
                "The company api password is invalid."));
        }

        if (!TryResolvePeriod(request.StartDate, request.EndDate, out DateTime startDate, out DateTime endDate, out string? periodError))
        {
            return Result.Failure<GetApiViberUsageResponse>(new Error(
                "ApiMessage.InvalidPeriod",
                periodError ?? "The date range is invalid."));
        }

        ViberUsageCounts counts = await companyRepository.GetViberUsageCountsAsync(
            companyId,
            startDate,
            endDate,
            cancellationToken);

        return new GetApiViberUsageResponse(
            StartDate: startDate,
            EndDate: endDate,
            Api: new ApiViberUsage(
                counts.ApiTotal,
                counts.ApiSent,
                counts.ApiDelivered,
                counts.ApiUndelivered,
                counts.ApiPending),
            Sessions: new SessionViberUsage(
                counts.SessionOutboundSent,
                counts.SessionBilledAsSession,
                counts.SessionBilledAsPromotion),
            TotalMessages: counts.TotalMessages,
            ByCountry: counts.ByCountry
                .Select(c => new CountryViberUsage(
                    c.CountryCode,
                    c.CountryName,
                    c.DialCode,
                    c.ApiTotal,
                    c.ApiSent,
                    c.ApiDelivered,
                    c.ApiUndelivered,
                    c.ApiPending,
                    c.SessionOutboundSent,
                    c.SessionBilledAsSession,
                    c.SessionBilledAsPromotion,
                    c.TotalMessages))
                .ToList(),
            Campaigns: new CampaignViberUsage(
                counts.CampaignSent,
                counts.CampaignDelivered,
                counts.CampaignUndelivered),
            TestDelivered: counts.TestDelivered);
    }

    private static bool TryResolvePeriod(
        string? startDateText,
        string? endDateText,
        out DateTime startDate,
        out DateTime endDate,
        out string? error)
    {
        DateTime utcNow = DateTime.UtcNow;
        startDate = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        endDate = utcNow;
        error = null;

        if (!string.IsNullOrWhiteSpace(startDateText))
        {
            if (!TryParseDate(startDateText, out startDate))
            {
                error = "fromDate must be a date, for example 2026-12-01.";
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(endDateText))
        {
            if (!TryParseDate(endDateText, out DateTime parsedEnd))
            {
                error = "toDate must be a date, for example 2026-12-31.";
                return false;
            }

            endDate = parsedEnd.Date.AddDays(1).AddTicks(-1);
            if (endDate.Kind == DateTimeKind.Unspecified)
            {
                endDate = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);
            }
        }

        if (startDate > endDate)
        {
            error = "fromDate must be on or before toDate.";
            return false;
        }

        return true;
    }

    private static bool TryParseDate(string text, out DateTime value)
    {
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out value))
        {
            value = DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
            return true;
        }

        value = default;
        return false;
    }
}
