using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace zogo.Infrastructure.Push;

public enum PushSendResult { Sent, InvalidToken, Failed, NotConfigured }

/// <summary>
/// Sends one push through Firebase Cloud Messaging (HTTP v1).
/// Needs the Firebase service-account JSON in FIREBASE_SERVICE_ACCOUNT_JSON
/// (or config "Firebase:ServiceAccountJson"). Without it, pushes are skipped.
/// </summary>
public sealed class FcmPushSender
{
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly ILogger<FcmPushSender> _logger;
    private readonly GoogleCredential? _credential;
    private readonly string? _projectId;

    public FcmPushSender(IConfiguration configuration, ILogger<FcmPushSender> logger)
    {
        _logger = logger;

        var json = configuration["FIREBASE_SERVICE_ACCOUNT_JSON"] ?? configuration["Firebase:ServiceAccountJson"];
        if (string.IsNullOrWhiteSpace(json))
        {
            _logger.LogInformation("Push notifications are off: FIREBASE_SERVICE_ACCOUNT_JSON is not set.");
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            _projectId = doc.RootElement.GetProperty("project_id").GetString();
#pragma warning disable CS0618 // FromJson is fine for our own trusted service-account secret
            _credential = GoogleCredential.FromJson(json).CreateScoped("https://www.googleapis.com/auth/firebase.messaging");
#pragma warning restore CS0618
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Push notifications are off: FIREBASE_SERVICE_ACCOUNT_JSON could not be read.");
            _credential = null;
        }
    }

    public bool IsConfigured => _credential is not null && !string.IsNullOrEmpty(_projectId);

    public async Task<PushSendResult> SendAsync(string token, string title, string body, IReadOnlyDictionary<string, string> data, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            return PushSendResult.NotConfigured;

        var accessToken = await _credential!.UnderlyingCredential.GetAccessTokenForRequestAsync(cancellationToken: cancellationToken);

        var payload = new
        {
            message = new
            {
                token,
                notification = new { title, body },
                data,
                android = new { priority = "high", notification = new { channel_id = "zogo_default", sound = "default" } }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return PushSendResult.Sent;

        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound || text.Contains("UNREGISTERED") || text.Contains("INVALID_ARGUMENT") && text.Contains("token"))
            return PushSendResult.InvalidToken;

        _logger.LogWarning("FCM push failed ({Status}): {Body}", (int)response.StatusCode, text.Length > 300 ? text[..300] : text);
        return PushSendResult.Failed;
    }
}
