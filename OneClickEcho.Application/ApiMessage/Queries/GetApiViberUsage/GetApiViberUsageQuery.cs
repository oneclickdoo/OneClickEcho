using OneClickEcho.Application.Common.Messaging;

namespace OneClickEcho.Application.ApiMessage.Queries.GetApiViberUsage;

public sealed record GetApiViberUsageQuery(
    Guid CompanyId,
    string ApiPassword,
    string? StartDate,
    string? EndDate
) : IQuery<GetApiViberUsageResponse>;
