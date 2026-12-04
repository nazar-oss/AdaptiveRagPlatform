using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace AdaptiveRag.Api.Rag;

public class IndexingService
{
    private readonly RagDbContext _db;
    private readonly EmbeddingService _embeddings;
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;

    public IndexingService(RagDbContext db, EmbeddingService embeddings,
        IConfiguration config, IHostEnvironment env)
    {
        _db = db; _embeddings = embeddings; _config = config; _env = env;
    }

    public async Task<string> IndexAsync()
    {
        int size = _config.GetValue<int>("Rag:ChunkWords");
        int overlap = _config.GetValue<int>("Rag:OverlapWords");
        var root = Path.Combine(_env.ContentRootPath, "knowledge");
        int indexed = 0, skipped = 0;
        var seen = new List<string>();

        foreach (var file in Directory.GetFiles(root, "*.*", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(root, file).Replace('\\', '/');
            seen.Add(path);
            var text = await File.ReadAllTextAsync(file, Encoding.UTF8);
            var hash = Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes($"{size}|{overlap}|{text}")));

            var old = await _db.Documents.FirstOrDefaultAsync(d => d.SourcePath == path);
            if (old != null && old.ContentHash == hash) { skipped++; continue; }
            if (old != null) _db.Documents.Remove(old);

            var pieces = TextChunker.Split(text, size, overlap);
            var vectors = await _embeddings.EmbedAsync(pieces, "search_document");
            var doc = new KnowledgeDocument
            {
                SourcePath = path,
                Category = path.Contains('/') ? path.Split('/')[0] : "",
                ContentHash = hash
            };
            for (int i = 0; i < pieces.Count; i++)
                doc.Chunks.Add(new DocumentChunk
                    { Content = pieces[i], Embedding = new Vector(vectors[i]) });
            _db.Documents.Add(doc);
            await _db.SaveChangesAsync();
            indexed++;
        }

        var stale = _db.Documents.Where(d => !seen.Contains(d.SourcePath));
        int removed = await stale.CountAsync();
        _db.Documents.RemoveRange(stale);
        await _db.SaveChangesAsync();
        return $"indexed={indexed}, skipped={skipped}, removed={removed}";
    }
}