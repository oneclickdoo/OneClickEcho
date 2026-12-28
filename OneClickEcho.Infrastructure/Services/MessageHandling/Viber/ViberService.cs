using OneClickEcho.Application.Common.Helpers;
using OneClickEcho.Application.Common.Services.ViberService;
using OneClickEcho.Application.Common.Services.ViberService.Request;
using OneClickEcho.Application.Common.Services.ViberService.Request.Enum;
using OneClickEcho.Application.Common.Services.ViberService.Response;
using OneClickEcho.Application.Common.Services.ViberService.Response.Common;
using OneClickEcho.Domain.CampaignAggregate;
using OneClickEcho.Domain.CampaignAggregate.Enums;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using OneClickEcho.Domain.ApiMessageAggregate;
using System.Net;
using System.Net.Http;
using Polly;
using System.IO;

namespace OneClickEcho.Infrastructure.Services.MessageHandling.Viber
{
    public class ViberService(HttpClient httpClient) : IViberService
    {
        private readonly HttpClient _httpClient = httpClient;

        public async Task<SendViberMessageResponseDto?> Send(SendViberMessageDto request, int retryCountParam = 6)
        {
            // Only retry transport / server errors. Retrying on arbitrary Exception after HTTP 200 would re-POST the same
            // payload (same MessageId) and can duplicate delivery at the provider.
            var retryPolicy = Policy
                .Handle<HttpRequestException>()
                .OrResult<HttpResponseMessage>(static r =>
                {
                    int c = (int)r.StatusCode;
                    return c >= (int)HttpStatusCode.InternalServerError
                        || c == (int)HttpStatusCode.RequestTimeout
                        || r.StatusCode == HttpStatusCode.TooManyRequests;
                })
                .WaitAndRetryAsync(
                    retryCount: retryCountParam,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                        // Console.WriteLine($"Retry {retryCount} of Viber Send after {timespan.TotalSeconds} seconds.");
                    });
            
            int outboundCount = request.ViberMessages?.Count ?? 0;
            string baseUrl = _httpClient.BaseAddress?.ToString().TrimEnd('/') ?? "(no BaseAddress)";
            // Console.WriteLine(
            //     $"[{DateTime.UtcNow:O}] [ComTrade] Viber bulk Send starting: {outboundCount} message(s) -> {baseUrl}/ViberCTOC/ReceivingService.svc/json/Send");

            try
            {
                // Build a fresh request per attempt — StringContent/HttpRequestMessage must not be reused across Polly retries.
                HttpResponseMessage response = await retryPolicy.ExecuteAsync(async () =>
                {
                    string json = JsonSerializer.Serialize(request, new JsonSerializerOptions()
                    {
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                    });

                    // Log outbound MessageType(s) without credentials (helps verify 108 vs 106/109).
                    if (request.ViberMessages is { Count: > 0 })
                    {
                        string types = string.Join(", ",
                            request.ViberMessages.Select(m =>
                                $"id={m.MessageId} type={(int)m.MessageType} btn={(m.ButtonUrl is null ? "n" : "y")} img={(m.ImageUrl is null ? "n" : "y")}"));
                        Console.WriteLine($"{DateTime.UtcNow:O} [ComTrade Send] {types}");
                    }

                    using StringContent content = new(json, Encoding.UTF8, "application/json");
                    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/ViberCTOC/ReceivingService.svc/json/Send")
                    {
                        Content = content
                    };
                    return await _httpClient.SendAsync(httpRequestMessage);
                });

                response.EnsureSuccessStatusCode();

                // get response
                string responseStream = await response.Content.ReadAsStringAsync();

                // serialize response
                SendViberMessageResponseDto? responseDto = JsonSerializer
                    .Deserialize<SendViberMessageResponseDto>(responseStream, new JsonSerializerOptions()
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (responseDto?.ViberMessageResponses is null)
                {
                    throw new InvalidOperationException(
                        $"Viber Send returned an empty or invalid JSON body. Raw length: {responseStream?.Length ?? 0}.");
                }

                // Console.WriteLine(
                //     $"[{DateTime.UtcNow:O}] [ComTrade] Viber Send HTTP OK: {(int)response.StatusCode} {response.StatusCode}, {responseDto.ViberMessageResponses.Count} status row(s) in JSON body.");

                return responseDto;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                throw;
            }
        }

        public async Task<DeliveryViberMessageResponseDto?> DeliveryById(DeliveryViberMessageDto request)
        {
            var retryPolicy = Policy
                .Handle<Exception>()
                .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                .WaitAndRetryAsync(
                    retryCount: 6,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                        // Console.WriteLine($"Retry {retryCount} of Viber Send after {timespan.TotalSeconds} seconds.");
                    });
            
            try
            {
                HttpResponseMessage response = await retryPolicy.ExecuteAsync(async () =>
                {
                    using StringContent content = new(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
                    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/ViberCTOC/ReceivingService.svc/json/DeliveryById")
                    {
                        Content = content
                    };
                    return await _httpClient.SendAsync(httpRequestMessage);
                });

                response.EnsureSuccessStatusCode();

                // get response
                string responseStream = await response.Content.ReadAsStringAsync();

                // serialize response
                DeliveryViberMessageResponseDto? responseDto = JsonSerializer
                    .Deserialize<DeliveryViberMessageResponseDto>(responseStream, new JsonSerializerOptions()
                    {
                        PropertyNameCaseInsensitive = true
                    });

                return responseDto;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        public async Task<AnswerViberMessageResponseDto?> AnswersById(AnswerViberMessageDto request)
        {
            var retryPolicy = Policy
                .Handle<Exception>()
                .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                .WaitAndRetryAsync(
                    retryCount: 6,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                        // Console.WriteLine($"Retry {retryCount} of Viber Send after {timespan.TotalSeconds} seconds.");
                    });
            
            try
            {
                HttpResponseMessage response = await retryPolicy.ExecuteAsync(async () =>
                {
                    using StringContent content = new(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
                    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/ViberCTOC/ReceivingService.svc/json/AnswersById")
                    {
                        Content = content
                    };
                    return await _httpClient.SendAsync(httpRequestMessage);
                });

                response.EnsureSuccessStatusCode();

                // get response
                string responseStream = await response.Content.ReadAsStringAsync();

                // serialize response
                AnswerViberMessageResponseDto? responseDto = JsonSerializer
                    .Deserialize<AnswerViberMessageResponseDto>(responseStream, new JsonSerializerOptions()
                    {
                        PropertyNameCaseInsensitive = true
                    });

                return responseDto;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        public async Task<AnswerViberMessageResponseDto?> Answers(PullViberAnswersDto request)
        {
            var retryPolicy = Policy
                .Handle<Exception>()
                .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                .WaitAndRetryAsync(
                    retryCount: 6,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                    });

            try
            {
                HttpResponseMessage response = await retryPolicy.ExecuteAsync(async () =>
                {
                    using StringContent content = new(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
                    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/ViberCTOC/ReceivingService.svc/json/Answers")
                    {
                        Content = content
                    };
                    return await _httpClient.SendAsync(httpRequestMessage);
                });

                response.EnsureSuccessStatusCode();
                string responseStream = await response.Content.ReadAsStringAsync();
                return ReadAnswers(responseStream);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        /// <summary>
        /// One bad row must not drop the rest. Answers already consumed the batch.
        /// </summary>
        private static AnswerViberMessageResponseDto ReadAnswers(string json)
        {
            JsonSerializerOptions options = new()
            {
                PropertyNameCaseInsensitive = true
            };

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException("Answers body is not an object.");
            }

            JsonElement array = default;
            bool found = false;
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (property.Name.Equals("ViberAnswers", StringComparison.OrdinalIgnoreCase))
                {
                    array = property.Value;
                    found = true;
                    break;
                }
            }

            if (!found || array.ValueKind == JsonValueKind.Null)
            {
                return new AnswerViberMessageResponseDto { ViberAnswers = [] };
            }

            if (array.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException("ViberAnswers is not an array.");
            }

            List<ViberAnswer> answers = [];
            int index = 0;
            foreach (JsonElement item in array.EnumerateArray())
            {
                try
                {
                    ViberAnswer? answer = item.Deserialize<ViberAnswer>(options);
                    if (answer is not null)
                    {
                        answers.Add(answer);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{DateTime.UtcNow:O} [Viber Answers] Skipping unreadable row {index}: {ex.Message}");
                }

                index++;
            }

            return new AnswerViberMessageResponseDto { ViberAnswers = answers };
        }

        public Task<CreateViberTemplateResponseDto?> CreateTemplate(CreateViberTemplateRequestDto request) =>
            PostJson<CreateViberTemplateResponseDto>("/ViberCTOC/ReceivingService.svc/json/CreateTemplate", request);

        public Task<DeleteViberTemplateResponseDto?> DeleteTemplate(ViberTemplateIdRequestDto request) =>
            PostJson<DeleteViberTemplateResponseDto>("/ViberCTOC/ReceivingService.svc/json/DeleteTemplate", request);

        public Task<ViberTemplateListResponseDto?> GetTemplates(ViberTemplatesListRequestDto request) =>
            PostJson<ViberTemplateListResponseDto>("/ViberCTOC/ReceivingService.svc/json/GetTemplates", request);

        public Task<ViberTemplateListResponseDto?> GetTemplateById(ViberTemplateIdRequestDto request) =>
            PostJson<ViberTemplateListResponseDto>("/ViberCTOC/ReceivingService.svc/json/GetTemplateById", request);

        public Task<ViberTemplateListResponseDto?> RefreshTemplate(ViberTemplateIdRequestDto request) =>
            PostJson<ViberTemplateListResponseDto>("/ViberCTOC/ReceivingService.svc/json/RefreshTemplate", request);

        private async Task<T?> PostJson<T>(string path, object request) where T : class
        {
            try
            {
                string json = JsonSerializer.Serialize(request, new JsonSerializerOptions
                {
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                });
                using StringContent content = new(json, Encoding.UTF8, "application/json");
                using HttpRequestMessage httpRequest = new(HttpMethod.Post, path) { Content = content };
                HttpResponseMessage response = await _httpClient.SendAsync(httpRequest);
                response.EnsureSuccessStatusCode();
                string body = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<T>(body, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        public static ViberSendMessageType DetermineMessageType(Campaign campaign)
        {
            CampaignViberContentKind kind = campaign.ViberContentKind;
            if (kind == CampaignViberContentKind.Text && !string.IsNullOrWhiteSpace(campaign.ViberSurveyOptionsJson))
            {
                kind = CampaignViberContentKind.Survey;
            }

            if (kind == CampaignViberContentKind.Text && !string.IsNullOrEmpty(campaign.ViberMedia))
            {
                kind = InferLegacyContentKindFromMedia(campaign.ViberMedia);
            }

            return kind switch
            {
                CampaignViberContentKind.Carousel => ViberSendMessageType.OneWayCarousel,
                CampaignViberContentKind.TransactionalTemplate => ViberSendMessageType.TransactionalTemplate,
                CampaignViberContentKind.Survey => ViberSendMessageType.OneWaySurveyList,
                CampaignViberContentKind.File => ViberSendMessageType.OneWayFile,
                CampaignViberContentKind.Image => string.IsNullOrWhiteSpace(campaign.ViberButtonUrl)
                    ? ViberSendMessageType.OneWayImageOnly
                    : ViberSendMessageType.OneWayTextImageButton,
                CampaignViberContentKind.Video => DetermineVideoMessageType(campaign),
                _ => DetermineTextOnlyMessageType(campaign)
            };
        }

        private static CampaignViberContentKind InferLegacyContentKindFromMedia(string media)
        {
            try
            {
                return MediaHelper.GetMediaType(media) == CampaignMediaType.Image
                    ? CampaignViberContentKind.Image
                    : CampaignViberContentKind.Video;
            }
            catch (Exception)
            {
                return MediaHelper.TryGetViberDocumentFileType(media, out _)
                    ? CampaignViberContentKind.File
                    : CampaignViberContentKind.Text;
            }
        }

        /// <summary>
        /// Comtrade 230–233: 230–232 carry the video URL in <c>ButtonUrl</c>; 233 carries video in <c>MediaUrl</c> and the action in <c>ButtonUrl</c>.
        /// Use <see cref="VideoButtonUrlMatchesMedia"/> so a duplicate/pasted video link does not force type 233.
        /// </summary>
        public static ViberSendMessageType DetermineVideoOutboundType(
            string? viberMedia,
            string? messageText,
            string? viberButtonUrl,
            string? viberButtonUrlTitle)
        {
            if (string.IsNullOrEmpty(viberMedia))
            {
                return ViberSendMessageType.OneWayTextOnly;
            }

            try
            {
                if (MediaHelper.GetMediaType(viberMedia) != CampaignMediaType.Video)
                {
                    return ViberSendMessageType.OneWayTextOnly;
                }
            }
            catch (Exception)
            {
                return ViberSendMessageType.OneWayTextOnly;
            }

            bool hasMsg = !string.IsNullOrWhiteSpace(messageText);
            bool hasCaption = !string.IsNullOrWhiteSpace(viberButtonUrlTitle);
            bool hasBtnUrl = !string.IsNullOrWhiteSpace(viberButtonUrl);

            if (!hasMsg)
            {
                return ViberSendMessageType.OneWayVideo;
            }

            if (!hasCaption)
            {
                if (!hasBtnUrl)
                {
                    return ViberSendMessageType.OneWayVideoText;
                }

                return VideoButtonUrlMatchesMedia(viberMedia, viberButtonUrl)
                    ? ViberSendMessageType.OneWayVideoText
                    : ViberSendMessageType.OneWayVideoTextActionButton;
            }

            if (!hasBtnUrl || VideoButtonUrlMatchesMedia(viberMedia, viberButtonUrl))
            {
                return ViberSendMessageType.OneWayVideoTextButton;
            }

            return ViberSendMessageType.OneWayVideoTextActionButton;
        }

        /// <summary>True if <paramref name="viberButtonUrl"/> refers to the same video asset as <paramref name="viberMedia"/> (equality or same file name in path/URL).</summary>
        public static bool VideoButtonUrlMatchesMedia(string? viberMedia, string? viberButtonUrl)
        {
            if (string.IsNullOrWhiteSpace(viberButtonUrl) || string.IsNullOrWhiteSpace(viberMedia))
            {
                return false;
            }

            string m = viberMedia.Trim();
            string b = viberButtonUrl.Trim();

            if (string.Equals(m, b, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string fileNameFromRef(string s)
            {
                if (s.Contains("://", StringComparison.Ordinal))
                {
                    try
                    {
                        var u = new Uri(s, UriKind.Absolute);
                        return Path.GetFileName(u.AbsolutePath);
                    }
                    catch (UriFormatException)
                    {
                        int q = s.IndexOf('?', StringComparison.Ordinal);
                        if (q >= 0)
                        {
                            s = s[..q];
                        }

                        return Path.GetFileName(s.Replace('\\', '/'));
                    }
                }

                int q2 = s.IndexOf('?', StringComparison.Ordinal);
                if (q2 >= 0)
                {
                    s = s[..q2];
                }

                return Path.GetFileName(s.Replace('\\', '/'));
            }

            string fm = fileNameFromRef(m);
            string fb = fileNameFromRef(b);
            return fm.Length > 0 && fb.Length > 0 && string.Equals(fm, fb, StringComparison.OrdinalIgnoreCase);
        }

        private static ViberSendMessageType DetermineVideoMessageType(Campaign campaign) =>
            DetermineVideoOutboundType(
                campaign.ViberMedia,
                campaign.ViberMessage,
                campaign.ViberButtonUrl,
                campaign.ViberButtonUrlTitle);

        private static ViberSendMessageType DetermineTextOnlyMessageType(Campaign campaign)
        {
            if (string.IsNullOrEmpty(campaign.ViberMedia) && string.IsNullOrEmpty(campaign.ViberButtonUrl))
            {
                return ViberSendMessageType.OneWayTextOnly;
            }

            if (string.IsNullOrEmpty(campaign.ViberMedia) && !string.IsNullOrEmpty(campaign.ViberButtonUrl))
            {
                return ViberSendMessageType.OneWayTextButton;
            }

            return ViberSendMessageType.OneWayTextOnly;
        }
        
        public static ViberSendMessageType DetermineApiMessageType(ApiMessage apiMessage)
        {
            if (apiMessage.ViberTemplateId is not null)
            {
                return ViberSendMessageType.TransactionalTemplate;
            }

            if (!string.IsNullOrWhiteSpace(apiMessage.ViberCarouselJson))
            {
                return ViberSendMessageType.OneWayCarousel;
            }

            if (!string.IsNullOrWhiteSpace(apiMessage.ViberSurveyOptionsJson))
            {
                return ViberSendMessageType.OneWaySurveyList;
            }

            bool hasMedia = !string.IsNullOrWhiteSpace(apiMessage.ViberMedia);
            bool hasButton = !string.IsNullOrWhiteSpace(apiMessage.ViberButtonUrl);

            // Text only
            if (!hasMedia && !hasButton)
            {
                return ViberSendMessageType.OneWayTextOnly; // 106
            }

            // Text + button (no media)
            if (!hasMedia && hasButton)
            {
                return ViberSendMessageType.OneWayTextButton; // 109
            }

            if (hasMedia && MediaHelper.TryGetViberDocumentFileType(apiMessage.ViberMedia!, out _))
            {
                return ViberSendMessageType.OneWayFile; // 220, one-way, no caption
            }

            // Video (230–233) when media extension is a known video type
            ViberSendMessageType videoType = DetermineVideoOutboundType(
                apiMessage.ViberMedia,
                apiMessage.Message,
                apiMessage.ViberButtonUrl,
                apiMessage.ViberButtonUrlTitle);

            if (videoType != ViberSendMessageType.OneWayTextOnly)
            {
                return videoType;
            }

            try
            {
                if (MediaHelper.GetMediaType(apiMessage.ViberMedia!) == CampaignMediaType.Image)
                {
                    // Comtrade 108 = text + image + button; 107 = image only
                    return hasButton
                        ? ViberSendMessageType.OneWayTextImageButton // 108
                        : ViberSendMessageType.OneWayImageOnly; // 107
                }
            }
            catch (Exception)
            {
                // Unknown media extension — keep button if present rather than stripping it.
            }

            // Unrecognized media URL: still send button message when URL/caption exist.
            if (hasButton)
            {
                return ViberSendMessageType.OneWayTextButton; // 109
            }

            return ViberSendMessageType.OneWayTextOnly; // 106
        }

        /// <summary>
        /// When the Viber sender is opened for two-way, send the matching Comtrade two-way type.
        /// Survey, file, carousel, template and video-only stay on their one-way types.
        /// </summary>
        public static ViberSendMessageType PromoteToTwoWay(ViberSendMessageType type) => type switch
        {
            ViberSendMessageType.OneWayTextOnly => ViberSendMessageType.TwoWayTextOnly,
            ViberSendMessageType.OneWayImageOnly => ViberSendMessageType.TwoWayImageOnly,
            ViberSendMessageType.OneWayTextImageButton => ViberSendMessageType.TwoWayTextImageButton,
            ViberSendMessageType.OneWayTextButton => ViberSendMessageType.TwoWayTextButton,
            ViberSendMessageType.OneWayVideoTextButton => ViberSendMessageType.TwoWayTextVideoButton,
            _ => type
        };
    }
}