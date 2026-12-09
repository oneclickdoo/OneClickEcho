using OneClickEcho.Application.Common.Services.ViberService.Request.Common;

namespace OneClickEcho.Application.Common.Services.ViberService.Request;

public class AnswerViberMessageDto
{
    public required ViberUserCredentials UserCredentials { get; set; }

    public List<long> IDList { get; set; } = null!;
}

/// <summary>Account-wide Answers pull. Comtrade accepts credentials only; an id list would not belong on this call.</summary>
public class PullViberAnswersDto
{
    public required ViberUserCredentials UserCredentials { get; set; }
}