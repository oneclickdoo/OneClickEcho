using OneClickEcho.Domain.ApiMessageAggregate.Enums;
using OneClickEcho.Domain.ApiMessageAggregate.ValueObjects;
using OneClickEcho.Domain.Common.Queries;
using OneClickEcho.Domain.Common.Repositories;
using OneClickEcho.Domain.CompanyAggregate.ValueObjects;

namespace OneClickEcho.Domain.ApiMessageAggregate.Repositories;

public interface IApiMessageRepository : IRepository<ApiMessage, ApiMessageId>
{
    Task<ApiMessage?> GetByIdAsync(ApiMessageId id, CancellationToken cancellationToken = default);
    Task<IPagedList<ApiMessage>> GetPagedAsync(IPagedQuery query, CancellationToken cancellationToken = default);
    Task<List<ApiMessage>> GetUnsentApiMessages(DateTime startDate, CancellationToken cancellationToken = default);
    Task<List<ApiMessage>> GetSentApiMessages(DateTime startDate, CancellationToken cancellationToken = default);

    /// <summary>True when the stored row is already Clicked, including a commit from another delivery poll.</summary>
    Task<bool> IsViberClickedAsync(ApiMessageId id, CancellationToken cancellationToken = default);

    /// <summary>Sent API Viber messages whose sender was two-way, still inside the answer window.</summary>
    Task<List<ApiMessage>> GetReceivableApiMessages(DateTime startDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Same company + phone + channel + content (text/media/button/sender) within [dayStartUtc, dayEndUtc).
    /// </summary>
    Task<ApiMessage?> FindIdenticalSameDayAsync(
        CompanyId companyId,
        string phoneNumber,
        string message,
        ApiMessageType messageType,
        string? sender,
        string? viberMedia,
        string? viberButtonUrl,
        string? viberButtonUrlTitle,
        string? viberImageFormat,
        string? viberImageRatio,
        string? viberSurveyOptionsJson,
        short? viberSurveyUiType,
        string? viberCarouselJson,
        Guid? viberTemplateId,
        string? viberTemplateParamsJson,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        CancellationToken cancellationToken = default);

    void Add(ApiMessage apiMessage);
}
