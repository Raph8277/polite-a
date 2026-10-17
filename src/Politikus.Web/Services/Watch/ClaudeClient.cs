using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Politikus.Web.Services.Watch;

/// <summary>Appel minimal de l'API Messages d'Anthropic (https://docs.anthropic.com/en/api/messages).</summary>
public sealed class ClaudeClient(HttpClient http, IOptions<AnthropicOptions> options)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.ApiKey);
    public string Model => options.Value.Model;

    public async Task<string> CompleteAsync(string system, string user, int maxTokens, CancellationToken ct)
    {
        if (!IsConfigured) throw new InvalidOperationException("Clé d'API Claude absente (Anthropic:ApiKey).");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages")
        {
            Content = JsonContent.Create(new
            {
                model = Model,
                max_tokens = maxTokens,
                system,
                messages = new[] { new { role = "user", content = user } }
            })
        };
        request.Headers.Add("x-api-key", options.Value.ApiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");

        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            // Le message d'erreur de l'API, jamais la requête (qui contient la clé dans ses en-têtes).
            var message = TryGet(body, "error", "message") ?? body[..Math.Min(body.Length, 200)];
            throw new HttpRequestException($"API Claude : {(int)response.StatusCode} {message}");
        }

        var content = JsonNode.Parse(body)?["content"]?.AsArray() ?? [];
        return string.Concat(content.Where(c => (string?)c?["type"] == "text").Select(c => (string?)c?["text"]));
    }

    /// <summary>Extrait l'objet JSON d'une réponse (tolère un bloc ```json ou du texte autour).</summary>
    public static T? ParseJson<T>(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start) return default;
        try
        {
            return JsonSerializer.Deserialize<T>(text[start..(end + 1)], new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string? TryGet(string json, params string[] path)
    {
        try
        {
            var node = JsonNode.Parse(json);
            foreach (var p in path) node = node?[p];
            return (string?)node;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}
