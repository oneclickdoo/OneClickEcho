using MediatR;
using OneClickEcho.Application.Common.Services;
using OneClickEcho.Application.Scheduling.Queries.GetSentMessages;
using OneClickEcho.Domain.ApiMessageAggregate.Enums;
using Quartz;

namespace OneClickEcho.Infrastructure.Services.Scheduling.Jobs;

/// <summary>
/// One delivery poll at a time. Spawning a new job every minute let a slower poll
/// write "seen" over a click that a newer poll had already stored.
/// </summary>
[DisallowConcurrentExecution]
public class ApiMessageDeliveryJob(IMessageDeliveryService messageDeliveryService, IMediator mediator) : IJob
{
    private readonly IMessageDeliveryService _messageDeliveryService = messageDeliveryService;
    private readonly IMediator _mediator = mediator;

    public async Task Execute(IJobExecutionContext context)
    {
        var response = await _mediator.Send(new GetSentMessagesQuery(), context.CancellationToken);

        var messageGroups = response.Value.ApiMessages
            .GroupBy(m => new { m.CompanyId, m.MessageType })
            .Where(g => g.Any())
            .ToList();

        foreach (var group in messageGroups)
        {
            if (group.Key.MessageType == ApiMessageType.Viber)
            {
                await _messageDeliveryService.GetViberDeliveryForApiMessages(group.Key.CompanyId, group.ToList());
            }
            else if (group.Key.MessageType == ApiMessageType.Sms)
            {
                await _messageDeliveryService.GetSmsDeliveryForApiMessages(group.Key.CompanyId, group.ToList());
            }
        }
    }
}