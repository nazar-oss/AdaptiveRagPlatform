using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace AdaptiveRag.Api.Rag;

public class KnowledgeDocument
{
    public int Id { get; set; }
    public string SourcePath { get; set; } = "";
    public string Category { get; set; } = "";
    public string ContentHash { get; set; } = "";
    public List<DocumentChunk> Chunks { get; set; } = new();
}

public class DocumentChunk
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public KnowledgeDocument Document { get; set; } = null!;
    public string Content { get; set; } = "";

    [Column(TypeName = "vector(1024)")]
    public Vector Embedding { get; set; } = null!;
}

public class RagDbContext : DbContext
{
    public RagDbContext(DbContextOptions<RagDbContext> options) : base(options) { }
    public DbSet<KnowledgeDocument> Documents => Set<KnowledgeDocument>();
    public DbSet<DocumentChunk> Chunks => Set<DocumentChunk>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasPostgresExtension("vector");
        b.Entity<DocumentChunk>().HasIndex(c => c.Embedding)
            .HasMethod("hnsw").HasOperators("vector_cosine_ops");
    }
}