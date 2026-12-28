namespace OneClickEcho.Application.ApiMessage.Queries.GetApiViberUsage;

public sealed record GetApiViberUsageResponse(
    DateTime StartDate,
    DateTime EndDate,
    ApiViberUsage Api,
    SessionViberUsage Sessions,
    int TotalMessages,
    IReadOnlyList<CountryViberUsage> ByCountry,
    CampaignViberUsage Campaigns,
    int TestDelivered);

public sealed record ApiViberUsage(
    int Total,
    int Sent,
    int Delivered,
    int Undelivered,
    int Pending);

public sealed record CampaignViberUsage(
    int Sent,
    int Delivered,
    int Undelivered);

public sealed record SessionViberUsage(
    int OutboundSent,
    int BilledAsSession,
    int BilledAsPromotion);

public sealed record CountryViberUsage(
    string CountryCode,
    string CountryName,
    string DialCode,
    int ApiTotal,
    int ApiSent,
    int ApiDelivered,
    int ApiUndelivered,
    int ApiPending,
    int SessionOutboundSent,
    int SessionBilledAsSession,
    int SessionBilledAsPromotion,
    int TotalMessages);
