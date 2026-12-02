using OneClickEcho.Application.Common.Messaging;

namespace OneClickEcho.Application.Lead.Queries.GetBlockedPhones;

public sealed record GetBlockedPhonesQuery(Guid CompanyId, string ApiPassword) : IQuery<GetBlockedPhonesResponse>;

public sealed record GetBlockedPhonesResponse(IReadOnlyList<BlockedPhoneItem> Phones);

public sealed record BlockedPhoneItem(string PhoneNumber, bool Unsubscribed, bool Blacklisted);
