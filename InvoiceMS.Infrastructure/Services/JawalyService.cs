using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using InvoiceMS.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Infrastructure.Services;

public class JawalyService : ISmsService
{
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(12) };

    private readonly ILogger<JawalyService> _logger;
    private readonly string _baseUrl;
    private readonly string _authHeader;
    private readonly string _senderName;

    public JawalyService(IConfiguration config, ILogger<JawalyService> logger)
    {
        _logger     = logger;
        _baseUrl    = config["Jawaly:BaseUrl"]    ?? "https://api-sms.4jawaly.com/api/v1/";
        _senderName = config["Jawaly:SenderName"] ?? "InvoiceMS";
        _authHeader = "Basic " + Convert.ToBase64String(
            Encoding.UTF8.GetBytes(
                (config["Jawaly:ApiKey"] ?? "") + ":" + (config["Jawaly:ApiSecret"] ?? "")));
    }

    public async Task SendAsync(string phone, string message)
    {
        var payload = JsonSerializer.Serialize(new
        {
            messages = new[]
            {
                new { text = message, numbers = new[] { phone }, sender = _senderName }
            }
        });

        var request = new HttpRequestMessage(HttpMethod.Post, _baseUrl + "account/area/sms/send");
        request.Headers.Add("Authorization", _authHeader);
        request.Headers.Add("Accept", "application/json");
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(request);
        var body     = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Jawaly HTTP {Status}: {Body}", response.StatusCode, body);
            throw new InvalidOperationException($"Jawaly API error {response.StatusCode}: {body}");
        }

        // Jawaly always returns HTTP 200 — check the actual success/error counts in the body
        try
        {
            var result = JsonSerializer.Deserialize<JawalyResponse>(body);
            if (result?.Messages is { Length: > 0 } msgs)
            {
                var m = msgs[0];
                _logger.LogInformation(
                    "Jawaly SMS to {Phone}: success={S} error={E} cost={C}",
                    phone, m.SuccessCount, m.ErrorCount, m.TotalCost);

                if (m.ErrorCount > 0 || m.SuccessCount == 0)
                {
                    _logger.LogError("Jawaly rejected SMS to {Phone}. Full response: {Body}", phone, body);
                    throw new InvalidOperationException($"Jawaly rejected the SMS (error_count={m.ErrorCount}). Check sender name and account balance.");
                }
            }
        }
        catch (JsonException)
        {
            // Response not parseable — log it and continue rather than blocking login
            _logger.LogWarning("Jawaly response could not be parsed: {Body}", body);
        }
    }

    private sealed class JawalyResponse
    {
        [JsonPropertyName("code")]    public int Code { get; init; }
        [JsonPropertyName("message")] public string? Message { get; init; }
        [JsonPropertyName("messages")] public JawalyMessage[]? Messages { get; init; }
    }

    private sealed class JawalyMessage
    {
        [JsonPropertyName("success_count")]    public int SuccessCount { get; init; }
        [JsonPropertyName("error_count")]      public int ErrorCount   { get; init; }
        [JsonPropertyName("duplicated_count")] public int DupCount     { get; init; }
        [JsonPropertyName("total_cost")]       public int TotalCost    { get; init; }
    }
}
