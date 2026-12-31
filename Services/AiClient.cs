using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace OnlineShop.Services
{
    // Values come from appsettings.json. The ApiKey comes from "dotnet user-secrets".
    public class AiSettings
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;

        // Used once when the main model is still busy after the retries
        public string FallbackModel { get; set; } = string.Empty;

        public string ApiKey { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 25;
    }

    // Admin switch for the project defense: sends AI requests to an address that does not exist
    public class AiFailureSwitch
    {
        public bool IsOn { get; set; }
    }

    // Any problem while talking to the AI API
    public class AiUnavailableException : Exception
    {
        public AiUnavailableException(string message, Exception? inner = null) : base(message, inner) { }
    }

    // One message of the conversation: Role is "user" (the customer) or "assistant" (the AI)
    public record AiMessage(string Role, string Content);

    // Sends the conversation to the external AI API and returns the text of the answer
    public class AiClient
    {
        private const string UnavailableEndpoint = "http://localhost:9";
        private const int MaxAttempts = 3;

        private readonly HttpClient _http;
        private readonly AiSettings _settings;
        private readonly AiFailureSwitch _failure;

        public AiClient(HttpClient http, IOptionsSnapshot<AiSettings> settings, AiFailureSwitch failure)
        {
            _http = http;
            _settings = settings.Value;
            _failure = failure;
        }

        // The instructions are the "system" message. The messages are the chat, the last one is the question.
        public async Task<string> AskAsync(string instructions, IReadOnlyList<AiMessage> messages)
        {
            if (!_failure.IsOn && string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                throw new AiUnavailableException("The AI API key is missing. See README.md.");
            }

            // One time limit for all the attempts together
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.TimeoutSeconds));

            try
            {
                using var response = await SendWithFallbackAsync(instructions, messages, timeout.Token);

                if (!response.IsSuccessStatusCode)
                {
                    throw new AiUnavailableException($"The AI API returned status {(int)response.StatusCode}.");
                }

                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));

                return json.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? throw new AiUnavailableException("The AI API returned an empty answer.");
            }
            catch (OperationCanceledException ex)
            {
                throw new AiUnavailableException("The AI API did not answer in time.", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new AiUnavailableException("The AI API could not be reached.", ex);
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
            {
                throw new AiUnavailableException("The AI API returned an unexpected answer.", ex);
            }
        }

        // The main model first, with retries. If it is still busy, the fallback model is tried once.
        private async Task<HttpResponseMessage> SendWithFallbackAsync(string instructions, IReadOnlyList<AiMessage> messages, CancellationToken cancellation)
        {
            var response = await SendWithRetryAsync(_settings.Model, instructions, messages, cancellation);
            if (!IsBusy(response) || string.IsNullOrWhiteSpace(_settings.FallbackModel)) return response;

            response.Dispose();
            using var request = CreateRequest(_settings.FallbackModel, instructions, messages);
            return await _http.SendAsync(request, cancellation);
        }

        // Status 503 means that the AI service is busy for a moment, so we wait and try again
        private async Task<HttpResponseMessage> SendWithRetryAsync(string model, string instructions, IReadOnlyList<AiMessage> messages, CancellationToken cancellation)
        {
            for (var attempt = 1; ; attempt++)
            {
                using var request = CreateRequest(model, instructions, messages);
                var response = await _http.SendAsync(request, cancellation);

                if (!IsBusy(response) || attempt == MaxAttempts) return response;

                response.Dispose();
                await Task.Delay(TimeSpan.FromSeconds(attempt), cancellation);   // 1 second, then 2
            }
        }

        private static bool IsBusy(HttpResponseMessage response) =>
            response.StatusCode == HttpStatusCode.ServiceUnavailable;

        private HttpRequestMessage CreateRequest(string model, string instructions, IReadOnlyList<AiMessage> messages)
        {
            var baseUrl = _failure.IsOn ? UnavailableEndpoint : _settings.BaseUrl.TrimEnd('/');
            var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions");

            // The failure switch must not send the real key to another address
            if (!_failure.IsOn)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
            }

            // The instructions come first, then the chat messages in order
            var conversation = new List<object> { new { role = "system", content = instructions } };
            conversation.AddRange(messages.Select(m => new { role = m.Role, content = m.Content }));

            request.Content = JsonContent.Create(new
            {
                model,
                reasoning_effort = "low",
                messages = conversation,
                response_format = new { type = "json_object" }
            });

            return request;
        }
    }
}
