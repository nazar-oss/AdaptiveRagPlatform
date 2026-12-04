using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace AdaptiveRag.Api.Rag;

public record SearchRequest(string Query, int TopK = 5, string? Category = null);
public record SearchHit(string Source, string Content, double Score);

public class RetrievalService
{
    private readonly RagDbContext _db;
    private readonly EmbeddingService _embeddings;
    private readonly IConfiguration _config;

    public RetrievalService(RagDbContext db, EmbeddingService embeddings,
        IConfiguration config)
    {
        _db = db; _embeddings = embeddings; _config = config;
    }

    public async Task<List<SearchHit>> SearchAsync(
        string query, int topK, string? category)
    {
        var vectors = await _embeddings.EmbedAsync(
            new List<string> { query }, "search_query");
        var qv = new Vector(vectors[0]);
        double minScore = _config.GetValue<double>("Rag:MinScore");

        var chunks = _db.Chunks.AsQueryable();
        if (!string.IsNullOrEmpty(category))
            chunks = chunks.Where(c => c.Document.Category == category);

        var rows = await chunks
            .OrderBy(c => c.Embedding.CosineDistance(qv))
            .Take(topK)
            .Select(c => new { c.Document.SourcePath, c.Content,
                Distance = c.Embedding.CosineDistance(qv) })
            .ToListAsync();

        return rows
            .Select(r => new SearchHit(r.SourcePath, r.Content, 1 - r.Distance))
            .Where(h => h.Score >= minScore).ToList();
    }
}