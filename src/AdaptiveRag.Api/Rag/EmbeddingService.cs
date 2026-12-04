using System.Text.Json;

namespace AdaptiveRag.Api.Rag;

public class EmbeddingService
{
    private readonly HttpClient _http;

    public EmbeddingService(HttpClient http, IConfiguration config)
    {
        _http = http;
        _http.BaseAddress = new Uri("https://api.cohere.com/");
        var apiKey = config["Cohere:ApiKey"] ?? config["Ai:ApiKey"];
        _http.DefaultRequestHeaders.Authorization = new("Bearer", apiKey);
    }

    public async Task<List<float[]>> EmbedAsync(List<string> texts, string inputType)
    {
        var result = new List<float[]>();
        for (int i = 0; i < texts.Count; i += 96)
        {
            var body = new
            {
                model = "embed-multilingual-v3.0",
                texts = texts.Skip(i).Take(96).ToList(),
                input_type = inputType,
                embedding_types = new[] { "float" }
            };
            var response = await _http.PostAsJsonAsync("v2/embed", body);
            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode) throw new Exception("Cohere: " + json);

            using var doc = JsonDocument.Parse(json);
            foreach (var v in doc.RootElement.GetProperty("embeddings")
                         .GetProperty("float").EnumerateArray())
                result.Add(v.EnumerateArray().Select(x => x.GetSingle()).ToArray());
        }
        return result;
    }
}

public static class TextChunker
{
    public static List<string> Split(string text, int size, int overlap)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var chunks = new List<string>();
        for (int start = 0; start < words.Length; start += size - overlap)
        {
            int count = Math.Min(size, words.Length - start);
            chunks.Add(string.Join(' ', words, start, count));
            if (start + count >= words.Length) break;
        }
        return chunks;
    }
}