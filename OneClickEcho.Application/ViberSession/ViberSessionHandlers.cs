using MediatR;
using OneClickEcho.Application.Common.Messaging;
using OneClickEcho.Application.Common.Viber;
using OneClickEcho.Domain.Common;
using OneClickEcho.Domain.Common.Shared;
using OneClickEcho.Domain.CampaignLeadAggregate.Repositories;
using OneClickEcho.Domain.CompanyAggregate.Repositories;
using OneClickEcho.Domain.CompanyAggregate.ValueObjects;
using OneClickEcho.Domain.ViberSessionAggregate;
using OneClickEcho.Domain.ViberSessionAggregate.Entities;
using SessionEntity = OneClickEcho.Domain.ViberSessionAggregate.ViberSession;
using OneClickEcho.Domain.ViberSessionAggregate.Repositories;
using OneClickEcho.Domain.ViberSessionAggregate.ValueObjects;

namespace OneClickEcho.Application.ViberSession;

public class ListViberSessionsHandler(IViberSessionRepository sessions, ICampaignLeadRepository campaignLeads)
    : IQueryHandler<ListViberSessionsQuery, List<ViberSessionListItemResponse>>
{
    public async Task<Result<List<ViberSessionListItemResponse>>> Handle(ListViberSessionsQuery query, CancellationToken cancellationToken)
    {
        CompanyId companyId = CompanyId.Create(query.CompanyId);
        List<SessionEntity> rows = await sessions.ListByCompanyAsync(companyId, query.Phone, query.Sender, cancellationToken);
        List<ViberSessionLatestMessage> previews = await sessions.GetLatestMessagesAsync(rows.Select(row => row.Id).ToList(), cancellationToken);
        Dictionary<Guid, ViberSessionLatestMessage> previewBySession = previews.ToDictionary(preview => preview.SessionId);
        List<PhoneCampaignLink> campaigns = await campaignLeads.GetViberCampaignsForPhonesAsync(
            companyId,
            rows.Select(row => row.PhoneNumber).Distinct().ToList(),
            cancellationToken);
        ILookup<(string Sender, string Phone), PhoneCampaignLink> campaignByPhone = campaigns
            .ToLookup(link => (Sender: link.Sender, Phone: link.Phone));

        DateTime utcNow = DateTime.UtcNow;
        List<ViberSessionListItemResponse> result = [];
        foreach (IGrouping<(string Sender, string Phone), SessionEntity> handset in rows.GroupBy(row =>
                     (Sender: row.Sender, Phone: PhoneNumberHelper.Standardize(row.PhoneNumber))))
        {
            SessionEntity row = handset
                .OrderByDescending(session => session.LastInboundAt ?? session.StartedAt)
                .First();
            ViberSessionLatestMessage? preview = handset
                .Select(session => previewBySession.GetValueOrDefault(session.Id.Value))
                .Where(item => item is not null)
                .OrderByDescending(item => item!.At)
                .FirstOrDefault();
            List<PhoneCampaignLink> links = campaignByPhone[(handset.Key.Sender, handset.Key.Phone)]
                .GroupBy(link => link.CampaignId)
                .Select(group => group.OrderByDescending(link => link.SentAt).First())
                .OrderByDescending(link => link.SentAt)
                .ToList();
            DateTime activity = preview?.At
                ?? links.FirstOrDefault()?.SentAt
                ?? row.LastInboundAt
                ?? row.StartedAt;
            result.Add(new ViberSessionListItemResponse(
                row.Id.Value,
                row.Sender,
                handset.Key.Phone,
                handset.Any(session => session.IsOpen(utcNow)),
                row.ExpiresAt,
                activity,
                TrimPreview(preview?.Text),
                links.Select(link => new ViberSessionCampaignRef(link.CampaignId, link.CampaignName)).ToList()));
        }

        result.Sort((a, b) => b.LastActivityAt.CompareTo(a.LastActivityAt));
        return result;
    }

    private static string? TrimPreview(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string oneLine = text.Replace('\n', ' ').Trim();
        return oneLine.Length <= 80 ? oneLine : oneLine[..80] + "…";
    }
}

public class GetViberSessionHandler(IViberSessionRepository sessions, ICampaignLeadRepository campaignLeads)
    : IQueryHandler<GetViberSessionQuery, ViberSessionResponse>
{
    public async Task<Result<ViberSessionResponse>> Handle(GetViberSessionQuery query, CancellationToken cancellationToken)
    {
        SessionEntity? session = await sessions.GetByIdAsync(ViberSessionId.Create(query.SessionId), cancellationToken);
        if (session is null || session.CompanyId.Value != query.CompanyId)
        {
            return Result.Failure<ViberSessionResponse>(new Error("ViberSession.NotFound", "Session was not found."));
        }

        ViberSessionResponse mapped = await ViberSessionThread.MapAsync(sessions, campaignLeads, session, cancellationToken);
        if (query.CampaignId is not Guid campaignId)
        {
            return mapped;
        }

        return mapped with
        {
            Messages = mapped.Messages.Where(message => message.CampaignId == campaignId).ToList()
        };
    }
}

public class GetViberSessionByPhoneHandler(IViberSessionRepository sessions, ICampaignLeadRepository campaignLeads)
    : IQueryHandler<GetViberSessionByPhoneQuery, ViberSessionResponse>
{
    public async Task<Result<ViberSessionResponse>> Handle(GetViberSessionByPhoneQuery query, CancellationToken cancellationToken)
    {
        SessionEntity? session = await sessions.FindLatestAsync(
            CompanyId.Create(query.CompanyId),
            query.Sender.Trim(),
            ViberPhone.Normalize(query.PhoneNumber),
            cancellationToken);

        if (session is null)
        {
            return Result.Failure<ViberSessionResponse>(new Error("ViberSession.NotFound", "Session was not found."));
        }

        return await ViberSessionThread.MapAsync(sessions, campaignLeads, session, cancellationToken);
    }
}

static class ViberSessionThread
{
    public static async Task<ViberSessionResponse> MapAsync(
        IViberSessionRepository sessions,
        ICampaignLeadRepository campaignLeads,
        SessionEntity session,
        CancellationToken cancellationToken)
    {
        List<SessionEntity> handset = await sessions.ListSameHandsetAsync(
            session.CompanyId,
            session.Sender,
            session.PhoneNumber,
            cancellationToken);
        if (handset.All(row => row.Id != session.Id))
        {
            handset.Add(session);
        }

        List<ViberSessionMessage> thread = [];
        HashSet<Guid> seenMessages = [];
        foreach (SessionEntity row in handset)
        {
            foreach (ViberSessionMessage message in await sessions.ListMessagesAsync(row.Id, cancellationToken))
            {
                if (seenMessages.Add(message.Id.Value))
                {
                    thread.Add(message);
                }
            }
        }
        List<CampaignPhoneExchange> exchanges = await campaignLeads.GetViberExchangesForPhoneAsync(
            session.CompanyId,
            session.Sender,
            session.PhoneNumber,
            cancellationToken);
        return ViberSessionMapper.Map(session, thread, DateTime.UtcNow, exchanges);
    }
}

public class GetViberSessionByPhoneApiHandler(ICompanyRepository companies, IMediator mediator)
    : IQueryHandler<GetViberSessionByPhoneApiQuery, ViberSessionResponse>
{
    public async Task<Result<ViberSessionResponse>> Handle(GetViberSessionByPhoneApiQuery query, CancellationToken cancellationToken)
    {
        if (!await companies.CompanyApiValidation(CompanyId.Create(query.CompanyId), query.ApiPassword, cancellationToken))
        {
            return Result.Failure<ViberSessionResponse>(new Error("Company.InvalidApiPassword", "The company api password is invalid."));
        }

        return await mediator.Send(new GetViberSessionByPhoneQuery(query.CompanyId, query.Sender, query.PhoneNumber), cancellationToken);
    }
}

public class ListViberSessionsApiHandler(ICompanyRepository companies, IMediator mediator)
    : IQueryHandler<ListViberSessionsApiQuery, List<ViberSessionListItemResponse>>
{
    public async Task<Result<List<ViberSessionListItemResponse>>> Handle(ListViberSessionsApiQuery query, CancellationToken cancellationToken)
    {
        if (!await companies.CompanyApiValidation(CompanyId.Create(query.CompanyId), query.ApiPassword, cancellationToken))
        {
            return Result.Failure<List<ViberSessionListItemResponse>>(new Error("Company.InvalidApiPassword", "The company api password is invalid."));
        }

        string? sender = string.IsNullOrWhiteSpace(query.Sender) ? null : query.Sender.Trim();
        return await mediator.Send(new ListViberSessionsQuery(query.CompanyId, null, sender), cancellationToken);
    }
}

public class SendViberSessionHandler(IViberSessionSender sender)
    : ICommandHandler<SendViberSessionCommand, ViberSessionResponse>
{
    public Task<Result<ViberSessionResponse>> Handle(SendViberSessionCommand request, CancellationToken cancellationToken) =>
        sender.SendAsync(request, cancellationToken);
}

public class SendViberSessionApiHandler(ICompanyRepository companies, IMediator mediator)
    : ICommandHandler<SendViberSessionApiCommand, ViberSessionResponse>
{
    public async Task<Result<ViberSessionResponse>> Handle(SendViberSessionApiCommand request, CancellationToken cancellationToken)
    {
        if (!await companies.CompanyApiValidation(CompanyId.Create(request.CompanyId), request.ApiPassword, cancellationToken))
        {
            return Result.Failure<ViberSessionResponse>(new Error("Company.InvalidApiPassword", "The company api password is invalid."));
        }

        return await mediator.Send(new SendViberSessionCommand(
            request.CompanyId,
            request.Sender,
            request.PhoneNumber,
            request.Kind,
            request.Text,
            request.Media,
            request.QuickRepliesJson,
            request.SurveyUiType,
            request.AllowOutsideSession), cancellationToken);
    }
}
