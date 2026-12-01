using System.ComponentModel;
using AdaptiveRag.Data;
using Microsoft.EntityFrameworkCore;

namespace AdaptiveRag.Api.Ai;

public record MaterialInfoResult(
    bool Found,
    int MaterialCode,
    string? Title,
    string? SubjectArea,
    string? IndexingStatus,
    int TestsCount);

public class PlatformTools(AdaptiveRagDbContext db)
{
    public List<string> Calls { get; } = new();

    [Description("Returns title, subject area, indexing status, and number of tests for a study material by its numeric ID.")]
    public async Task<MaterialInfoResult> GetMaterialInfo(
        [Description("Positive integer ID of the study material, e.g. 101")] int materialId)
    {
        Calls.Add($"get_material_info({materialId})");
        if (materialId <= 0)
            return new(false, materialId, null, null, null, 0);

        var materials = await db.CourseMaterials
            .AsNoTracking()
            .Include(m => m.Tests)
            .OrderBy(m => m.Title)
            .ToListAsync();

        int index = materialId - 101;
        if (index < 0 || index >= materials.Count)
            return new(false, materialId, null, null, null, 0);

        var item = materials[index];
        return new(true, materialId, item.Title, item.SubjectArea, item.IndexingStatus, item.Tests.Count);
    }

    [Description("Searches lecture notes and knowledge base documents for a specific topic or keyword to generate questions or grade answers.")]
    public string SearchLectureNotes(
        [Description("Topic, keyword, or question to search in the lecture materials")] string query)
    {
        Calls.Add($"search_lecture_notes('{query}')");

        string[] possiblePaths =
        [
            Path.Combine(Directory.GetCurrentDirectory(), "..", "KnowledgeBase.Indexer", "docs"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "docs"),
            Path.Combine(Directory.GetCurrentDirectory(), "docs")
        ];

        var docsDir = possiblePaths.FirstOrDefault(Directory.Exists);
        if (docsDir == null)
            return "База конспектів (папка docs) не знайдена. Використовуй загальні знання з інженерії ПЗ та RAG.";

        var files = Directory.GetFiles(docsDir, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (files.Count == 0)
            return "У базі знань поки немає текстових файлів лекцій.";

        var keywords = query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3)
            .ToArray();

        var matchedChunks = new List<string>();
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var paragraphs = text.Split(["\r\n\r\n", "\n\n"], StringSplitOptions.RemoveEmptyEntries);

            foreach (var p in paragraphs)
            {
                if (keywords.Length == 0 || keywords.Any(k => p.Contains(k, StringComparison.OrdinalIgnoreCase)))
                {
                    matchedChunks.Add($"[{Path.GetFileName(file)}]: {p.Trim()}");
                }
            }
        }

        if (matchedChunks.Count == 0)
        {
            var fallback = File.ReadAllText(files[0]);
            return fallback.Length > 2000 ? fallback[..2000] : fallback;
        }

        return string.Join("\n---\n", matchedChunks.Take(4));
    }
}