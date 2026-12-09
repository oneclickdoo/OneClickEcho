using System.Text.Json;
using System.Text.Json.Serialization;

namespace OneClickEcho.Application.Common.Services.ViberService.Response.Common
{
    public class ViberAnswer
    {
        /// <summary>Viber service name on the account-wide Answers pull (for example Autohub.rs). AnswersById does not send this.</summary>
        public string? Display { get; set; }

        public required string MSISDN { get; set; } = string.Empty;

        /// <summary>Outbound id from AnswersById. The account-wide Answers pull does not include it.</summary>
        public long MessageId { get; set; }

        /// <summary>Empty when the reply is only a picture or a document.</summary>
        public string MessageText { get; set; } = string.Empty;

        public string? MessageToken { get; set; }

        public string? Media { get; set; }

        public string? MediaUrl { get; set; }

        public string? ImageUrl { get; set; }

        public string? FileUrl { get; set; }

        public string? Url { get; set; }

        public string? Thumbnail { get; set; }

        /// <summary>Comtrade sends <c>/Date(milliseconds+offset)/</c>, not an ISO timestamp.</summary>
        [JsonConverter(typeof(ComtradeDateTimeJsonConverter))]
        public required DateTime Received { get; set; }

        /// <summary>Any other answer field, so a new media property name is not dropped.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Extra { get; set; }
    }
}
