using System.Text.Json;
using OneClickEcho.Application.Common.Services.ViberService.Response.Common;

namespace OneClickEcho.Application.Common.Viber;

/// <summary>
/// A two-way reply can be text, a picture, or a document (PDF, Word, Excel).
/// Comtrade puts the file address on the answer; the property name is not stable across payloads.
/// </summary>
public static class ViberInboundMedia
{
    private static readonly string[] MediaNames =
    [
        "media", "mediaurl", "imageurl", "fileurl", "url", "attachment", "attachmenturl",
        "thumbnail", "file", "document", "documenturl", "picture", "pictureurl", "link"
    ];

    private static readonly string[] Extensions =
    [
        ".jpg", ".jpeg", ".png", ".gif", ".webp",
        ".pdf", ".doc", ".docx", ".rtf", ".odt", ".txt",
        ".xls", ".xlsx", ".xlsm", ".csv", ".ods"
    ];

    public static string? Extract(ViberAnswer answer)
    {
        foreach (string? candidate in new[]
                 {
                     answer.MediaUrl, answer.ImageUrl, answer.FileUrl, answer.Url, answer.Media, answer.Thumbnail
                 })
        {
            if (IsHttp(candidate))
            {
                return candidate!.Trim();
            }
        }

        if (IsMediaUrl(answer.MessageText))
        {
            return answer.MessageText!.Trim();
        }

        if (answer.Extra is null)
        {
            return null;
        }

        foreach ((string name, JsonElement value) in answer.Extra)
        {
            string? found = Find(value, MediaNames.Contains(name.Trim().ToLowerInvariant()));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static string? Find(JsonElement value, bool nameIsMedia)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                string? text = value.GetString();
                if (nameIsMedia && IsHttp(text))
                {
                    return text!.Trim();
                }

                return IsMediaUrl(text) ? text!.Trim() : null;
            case JsonValueKind.Object:
                foreach (JsonProperty property in value.EnumerateObject())
                {
                    bool childName = MediaNames.Contains(property.Name.Trim().ToLowerInvariant());
                    string? found = Find(property.Value, childName);
                    if (found is not null)
                    {
                        return found;
                    }
                }

                return null;
            case JsonValueKind.Array:
                foreach (JsonElement item in value.EnumerateArray())
                {
                    string? found = Find(item, nameIsMedia);
                    if (found is not null)
                    {
                        return found;
                    }
                }

                return null;
            default:
                return null;
        }
    }

    private static bool IsHttp(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        (value.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
         value.Trim().StartsWith("http://", StringComparison.OrdinalIgnoreCase));

    private static bool IsMediaUrl(string? value)
    {
        if (!IsHttp(value))
        {
            return false;
        }

        string path = value!.Trim();
        int query = path.IndexOf('?', StringComparison.Ordinal);
        if (query >= 0)
        {
            path = path[..query];
        }

        return Extensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }
}
