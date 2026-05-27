using System.Text.Json;

namespace ewsip.web.Services;

public class MessageCentralOtpService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public MessageCentralOtpService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<(bool Succeeded, string VerificationId, string Message)> SendOtpAsync(string mobileNumber, CancellationToken cancellationToken)
    {
        var settings = GetSettings();
        if (!settings.IsConfigured) return (false, string.Empty, "OTP service is not configured.");

        var url = $"{settings.BaseUrl}/verification/v3/send" +
                  $"?customerId={Uri.EscapeDataString(settings.CustomerId)}" +
                  $"&countryCode={Uri.EscapeDataString(settings.CountryCode)}" +
                  $"&flowType=SMS" +
                  $"&mobileNumber={Uri.EscapeDataString(mobileNumber)}" +
                  "&otpLength=4";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("authToken", settings.AuthToken);
        var response = await _httpClient.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var verificationId = FindJsonValue(content, "verificationId");

        if (content.Contains("REQUEST_ALREADY_EXISTS", StringComparison.OrdinalIgnoreCase))
        {
            return (true, verificationId ?? string.Empty, "OTP was already sent. Use the latest OTP or try again shortly.");
        }

        return response.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(verificationId)
            ? (true, verificationId, "OTP sent.")
            : (false, string.Empty, ExtractMessage(content, "Unable to send OTP."));
    }

    public async Task<(bool Succeeded, string Message)> ValidateOtpAsync(string verificationId, string mobileNumber, string code, CancellationToken cancellationToken)
    {
        var settings = GetSettings();
        if (!settings.IsConfigured) return (false, "OTP service is not configured.");

        var url = $"{settings.BaseUrl}/verification/v3/validateOtp" +
                  $"?countryCode={Uri.EscapeDataString(settings.CountryCode)}" +
                  $"&mobileNumber={Uri.EscapeDataString(mobileNumber)}" +
                  $"&verificationId={Uri.EscapeDataString(verificationId)}" +
                  $"&customerId={Uri.EscapeDataString(settings.CustomerId)}" +
                  $"&code={Uri.EscapeDataString(code)}" +
                  "&flowType=SMS" +
                  "&langid=en";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("authToken", settings.AuthToken);
        var response = await _httpClient.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        return response.IsSuccessStatusCode && LooksSuccessful(content)
            ? (true, "OTP validated.")
            : (false, ExtractMessage(content, "Invalid OTP."));
    }

    private OtpSettings GetSettings() => new(
        _configuration["MessageCentral:BaseUrl"] ?? "https://cpaas.messagecentral.com",
        _configuration["MessageCentral:CustomerId"] ?? string.Empty,
        _configuration["MessageCentral:AuthToken"] ?? string.Empty,
        _configuration["MessageCentral:CountryCode"] ?? "91");

    private static bool LooksSuccessful(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        if (json.Contains("SUCCESS", StringComparison.OrdinalIgnoreCase)) return true;
        if (json.Contains("VERIFICATION_COMPLETED", StringComparison.OrdinalIgnoreCase)) return true;
        if (json.Contains("\"status\"") && json.Contains("200")) return true;
        return false;
    }

    private static string ExtractMessage(string json, string fallback) =>
        FindJsonValue(json, "message") ??
        FindJsonValue(json, "errorMessage") ??
        fallback;

    private static string? FindJsonValue(string json, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            return FindJsonValue(document.RootElement, propertyName);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FindJsonValue(JsonElement element, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    return property.Value.ValueKind == JsonValueKind.String
                        ? property.Value.GetString()
                        : property.Value.ToString();
                }

                var nested = FindJsonValue(property.Value, propertyName);
                if (!string.IsNullOrWhiteSpace(nested)) return nested;
            }
        }

        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = FindJsonValue(item, propertyName);
                if (!string.IsNullOrWhiteSpace(nested)) return nested;
            }
        }

        return null;
    }

    private sealed record OtpSettings(string BaseUrl, string CustomerId, string AuthToken, string CountryCode)
    {
        public bool IsConfigured => !string.IsNullOrWhiteSpace(CustomerId) && !string.IsNullOrWhiteSpace(AuthToken);
    }
}
