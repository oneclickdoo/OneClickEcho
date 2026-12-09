using OneClickEcho.Application.Common.Messaging;
using OneClickEcho.Domain.ViberSessionAggregate.Enums;

namespace OneClickEcho.Application.ViberSession;

public record ViberSessionMessageResponse(
    Guid Id,
    string Direction,
    int ComtradeMessageType,
    string? Body,
    string? Media,
    string? SurveyOptionsJson,
    long ViberMessageId,
    bool IsSent,
    bool BilledAsPromotion,
    string? SendError,
    DateTime CreatedAt,
    Guid? CampaignId = null,
    string? CampaignName = null);

public record ViberSessionResponse(
    Guid Id,
    Guid CompanyId,
    string Sender,
    string PhoneNumber,
    string? ComtradeSessionId,
    DateTime StartedAt,
    DateTime ExpiresAt,
    DateTime? LastInboundAt,
    int TotalOutbound,
    int ConsecutiveOutbound,
    bool IsOpen,
    IReadOnlyList<ViberSessionMessageResponse> Messages);

public record ViberSessionListItemResponse(
    Guid Id,
    string Sender,
    string PhoneNumber,
    bool IsOpen,
    DateTime ExpiresAt,
    DateTime LastActivityAt,
    string? LastPreview,
    IReadOnlyList<ViberSessionCampaignRef> Campaigns);

public record ViberSessionCampaignRef(Guid Id, string Name);

public record ListViberSessionsQuery(Guid CompanyId, string? Phone = null, string? Sender = null)
    : IQuery<List<ViberSessionListItemResponse>>;

public record GetViberSessionQuery(Guid CompanyId, Guid SessionId, Guid? CampaignId = null) : IQuery<ViberSessionResponse>;

public record GetViberSessionByPhoneQuery(Guid CompanyId, string Sender, string PhoneNumber) : IQuery<ViberSessionResponse>;

public record GetViberSessionByPhoneApiQuery(Guid CompanyId, string ApiPassword, string Sender, string PhoneNumber)
    : IQuery<ViberSessionResponse>;

public record ListViberSessionsApiQuery(Guid CompanyId, string ApiPassword, string? Sender = null)
    : IQuery<List<ViberSessionListItemResponse>>;

public record SendViberSessionCommand(
    Guid CompanyId,
    string Sender,
    string PhoneNumber,
    ViberSessionContentKind Kind,
    string? Text,
    string? Media,
    string? QuickRepliesJson,
    short? SurveyUiType,
    bool AllowOutsideSession) : ICommand<ViberSessionResponse>;

public record SendViberSessionApiCommand(
    Guid CompanyId,
    string ApiPassword,
    string Sender,
    string PhoneNumber,
    ViberSessionContentKind Kind,
    string? Text,
    string? Media,
    string? QuickRepliesJson,
    short? SurveyUiType,
    bool AllowOutsideSession) : ICommand<ViberSessionResponse>;
