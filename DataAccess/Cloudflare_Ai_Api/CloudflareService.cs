using DataAccess.Ai_Service;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace DataAccess.Cloudflare_Ai_Api
{
    public class CloudflareService : BaseAiService
    {
        private readonly cloudflareOptions _options;
        private readonly string _url;
        private readonly AuthenticationHeaderValue? _authHeader;

        public CloudflareService(
            IOptions<cloudflareOptions> options,
            HttpClient httpClient)
            : base(httpClient)
        {
            _options = options.Value;
            _url = $"https://api.cloudflare.com/client/v4/accounts/{_options.AccountId}/ai/run/{_options.Model}";
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                _authHeader = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            }
        }

        public override async Task<string> GenerateAsync(
            string prompt,
            JsonElement schema,
            int? tokens = null,
            double? temperature = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                throw new ArgumentException(
                    "Prompt cannot be empty.", nameof(prompt));

            if (string.IsNullOrWhiteSpace(_options.AccountId))
                throw new InvalidOperationException(
                    "Cloudflare AccountId is not configured.");

            if (_authHeader is null)
                throw new InvalidOperationException(
                    "Cloudflare API token is not configured.");

            if (string.IsNullOrWhiteSpace(_options.Model))
                throw new InvalidOperationException(
                    "Cloudflare model is not configured.");

            // Use JSON Schema when provided; otherwise request valid JSON.
            object responseFormat =
                schema.ValueKind != JsonValueKind.Undefined &&
                schema.ValueKind != JsonValueKind.Null
                    ? new
                    {
                        type = "json_schema",
                        json_schema = schema
                    }
                    : new
                    {
                        type = "json_object"
                    };

            var requestBody = new
            {
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = prompt
                    }
                },
                response_format = responseFormat,
                max_tokens = tokens ?? 4000,
                temperature = temperature ?? 0.1
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, _url);
            request.Headers.Authorization = _authHeader;
            request.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException(
                    $"Cloudflare AI Error ({(int)response.StatusCode}): {errorBody}",
                    null,
                    response.StatusCode);
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
            var root = document.RootElement;

            // Cloudflare may return a successful HTTP status
            // while reporting an unsuccessful API operation.
            if (root.TryGetProperty("success", out var success) &&
                success.ValueKind == JsonValueKind.False)
            {
                throw new InvalidOperationException(
                    $"Cloudflare AI request failed: {root.GetRawText()}");
            }

            if (root.TryGetProperty("result", out var result) &&
                result.ValueKind == JsonValueKind.Object &&
                result.TryGetProperty("response", out var generatedText) &&
                generatedText.ValueKind == JsonValueKind.String)
            {
                var content = generatedText.GetString();

                if (!string.IsNullOrWhiteSpace(content))
                    return content;
            }

            throw new InvalidOperationException(
                $"Cloudflare AI returned no generated text. Response: {root.GetRawText()}");
        }
    }
}
