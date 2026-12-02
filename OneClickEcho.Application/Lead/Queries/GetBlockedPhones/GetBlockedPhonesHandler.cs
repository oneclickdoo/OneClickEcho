using OneClickEcho.Application.Common.Messaging;
using OneClickEcho.Domain.Common;
using OneClickEcho.Domain.Common.Shared;
using OneClickEcho.Domain.CompanyAggregate.Repositories;
using OneClickEcho.Domain.CompanyAggregate.ValueObjects;
using OneClickEcho.Domain.LeadAggregate.Repositories;

namespace OneClickEcho.Application.Lead.Queries.GetBlockedPhones;

public sealed class GetBlockedPhonesHandler(ILeadRepository leadRepository, ICompanyRepository companyRepository)
    : IQueryHandler<GetBlockedPhonesQuery, GetBlockedPhonesResponse>
{
    public async Task<Result<GetBlockedPhonesResponse>> Handle(GetBlockedPhonesQuery request, CancellationToken cancellationToken)
    {
        CompanyId companyId = CompanyId.Create(request.CompanyId);
        if (!await companyRepository.CompanyApiValidation(companyId, request.ApiPassword, cancellationToken))
        {
            return Result.Failure<GetBlockedPhonesResponse>(new Error(
                "Company.InvalidApiPassword",
                "The company api password is invalid."));
        }

        List<BlockedLeadPhone> rows = await leadRepository.GetBlockedPhonesAsync(companyId, cancellationToken);
        Dictionary<string, (bool Unsubscribed, bool Blacklisted)> merged = new(StringComparer.Ordinal);

        foreach (BlockedLeadPhone row in rows)
        {
            string phone = PhoneNumberHelper.Standardize(row.PhoneNumber);
            if (string.IsNullOrEmpty(phone))
            {
                continue;
            }

            if (merged.TryGetValue(phone, out (bool Unsubscribed, bool Blacklisted) current))
            {
                merged[phone] = (current.Unsubscribed || row.IsUnsubscribed, current.Blacklisted || row.IsBlacklisted);
            }
            else
            {
                merged[phone] = (row.IsUnsubscribed, row.IsBlacklisted);
            }
        }

        List<BlockedPhoneItem> phones = merged
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new BlockedPhoneItem(pair.Key, pair.Value.Unsubscribed, pair.Value.Blacklisted))
            .ToList();

        return new GetBlockedPhonesResponse(phones);
    }
}
