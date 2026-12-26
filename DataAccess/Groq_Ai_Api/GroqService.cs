using DataAccess.Ai_Service;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataAccess.Groq_Ai_Api
{
    public class GroqService : BaseAiService
    {
        private const string GroqUrl = "https://api.groq.com/openai/v1/chat/completions";
        private readonly Groq_Ai_Api.GroqOptions _options;
        private readonly AuthenticationHeaderValue? _authHeader;

        public GroqService(IOptions<Groq_Ai_Api.GroqOptions> option, HttpClient httpClient)
            : base(httpClient)
        {
            _options = option.Value;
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
            if (_authHeader is null)
                throw new InvalidOperationException("Groq API key is not configured.");

            if (string.IsNullOrWhiteSpace(_options.Model))
                throw new InvalidOperationException("Groq model is not configured.");

            // تجهيز قائمة الرسائل
            var messages = new List<object>(2);

            // إذا كان هناك Schema، نمررها كتعليمة صارمة للنظام ليعيد JSON مطابق
            if (schema.ValueKind != JsonValueKind.Undefined && schema.ValueKind != JsonValueKind.Null)
            {
                messages.Add(new
                {
                    role = "system",
                    content = $"You are a helpful assistant. You must output your response exactly in JSON format that strictly matches the following schema: {schema.GetRawText()}"
                });
            }

            // إضافة رسالة المستخدم
            messages.Add(new
            {
                role = "user",
                content = prompt
            });

            // بناء هيكل الطلب لـ Groq
            var requestBody = new
            {
                model = _options.Model,
                messages = messages,
                temperature = temperature ?? 0.1,
                max_tokens = tokens ?? 4000,
                // إجبار الموديل على إرجاع كائن JSON
                response_format = new { type = "json_object" }
            };

            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, GroqUrl);
            // لاحظ أن Groq يستخدم Bearer Token بدلاً من x-goog-api-key
            requestMessage.Headers.Authorization = _authHeader;
            requestMessage.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(
                requestMessage,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorDetails = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new Exception($"Groq API Error ({(int)response.StatusCode}): {errorDetails}");
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);

            // القراءة الآمنة للنتيجة بناءً على هيكل استجابة Groq / OpenAI
            if (document.RootElement.TryGetProperty("choices", out var choices) &&
                choices.GetArrayLength() > 0 &&
                choices[0].TryGetProperty("message", out var message) &&
                message.TryGetProperty("content", out var content))
            {
                return content.GetString() ?? string.Empty;
            }

            throw new Exception("Groq API returned a response, but no text content was found.");
        }
    }
}
