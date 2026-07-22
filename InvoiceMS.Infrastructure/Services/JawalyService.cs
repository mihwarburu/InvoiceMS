using System.Text;
using System.Text.Json;
using InvoiceMS.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Infrastructure.Services;

public class JawalyService : ISmsService
{
    // Static HttpClient — safe to share across requests; 12 s timeout so a slow SMS API never freezes login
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
        var request = new HttpRequestMessage(HttpMethod.Post, _baseUrl + "account/area/sms/send");
        request.Headers.Add("Authorization", _authHeader);
        request.Headers.Add("Accept", "application/json");

        var payload = JsonSerializer.Serialize(new
        {
            messages = new[]
            {
                new { text = message, numbers = new[] { phone }, sender = _senderName }
            }
        });

        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Jawaly SMS failed: {Status} {Body}", response.StatusCode, body);
        }
    }
}
