using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentHarness.Semantic;

namespace AgentHarness.Infrastructure;

public interface ITextEmbedding
{
    int Size { get; }
    string Version { get; }
    float[] Encode(string text);
}

// Fully local lexical baseline. Signed feature hashing keeps indexing deterministic across processes.
public sealed partial class HashEmbedding : ITextEmbedding
{
    public int Size => 384;
    public string Version => "signed-word-hash/v1";
    public float[] Encode(string text)
    {
        float[] vector = new float[Size];
        foreach (Match match in Words().Matches(text.ToLowerInvariant()))
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(match.Value));
            vector[(hash[0] * 256 + hash[1]) % Size] += (hash[2] & 1) == 0 ? 1 : -1;
        }
        return vector;
    }
    [GeneratedRegex(@"[\p{L}\p{Nd}]{2,}")]
    private static partial Regex Words();
}

public sealed record KnowledgeDocument(string Source, string Text);
public sealed record Evidence(string Source, int Chunk, string Text, double Score);
public sealed record IndexResult(int Documents, int Updated);

public sealed class KnowledgeIndex(HttpClient http, ITextEmbedding embedding)
{
    private const string Manifest = "00000000-0000-4000-8000-000000000001";

    public static KnowledgeDocument[] ReadDocuments(string root, int tenant, CatalogVersion catalog)
    {
        var docs = new List<KnowledgeDocument>();
        foreach (var folder in new[] { "shared", tenant.ToString(System.Globalization.CultureInfo.InvariantCulture) })
        {
            var directory = Path.Combine(root, folder);
            foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
            {
                if (new FileInfo(file).Length > 128_000) throw new InvalidDataException("Knowledge document exceeds size limit.");
                docs.Add(new($"{folder}/{Path.GetFileName(file)}", File.ReadAllText(file)));
            }
        }
        foreach (var e in catalog.Entities.Where(x => x.Schema.Name.StartsWith("[dbo].", StringComparison.Ordinal) &&
            x.Schema.Label != "SampleVersion"))
        {
            string fields = string.Join(", ", e.Schema.Columns.Select(c => $"{c.Name} {c.Type}"));
            string joins = string.Join(", ", e.Schema.Keys.Where(k => k.Kind == "Foreign").Select(k => k.Target));
            docs.Add(new($"catalog/{e.Schema.Name}", $"{e.Schema.Name}. {e.Definition.Description} {e.Definition.Metric} " +
                $"Review status: {e.Definition.Status} ({e.Definition.Provenance}). Aliases: {string.Join(", ", e.Definition.Synonyms)}. Columns: {fields}. Related entities: {joins}."));
        }
        return docs.ToArray();
    }

    private static string Collection(int tenant) => tenant > 0 ? $"collections/harness_tenant_{tenant}" : throw new ArgumentOutOfRangeException(nameof(tenant));

    private async Task<Dictionary<string, string>> ManifestAsync(string collection, CancellationToken token)
    {
        using var res = await http.PostAsJsonAsync(collection + "/points", new { ids = new[] { Manifest }, with_payload = true, with_vector = false }, token);
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadFromJsonAsync<JsonElement>(token);
        var points = json.GetProperty("result");
        return points.GetArrayLength() == 0 ? [] : points[0].GetProperty("payload").GetProperty("active").Deserialize<Dictionary<string, string>>()!;
    }

    private async Task Upsert(string collection, object points, CancellationToken token)
    {
        using var response = await http.PutAsJsonAsync(collection + "/points?wait=true", new { points }, token);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IndexResult> IndexAsync(int tenant, KnowledgeDocument[] documents, CancellationToken token)
    {
        string collection = Collection(tenant);
        using var exists = await http.GetAsync(collection, token);
        if (exists.StatusCode == HttpStatusCode.NotFound)
        {
            using var create = await http.PutAsJsonAsync(collection, new { vectors = new { size = embedding.Size, distance = "Cosine" } }, token);
            create.EnsureSuccessStatusCode();
        }
        else exists.EnsureSuccessStatusCode();
        var previous = await ManifestAsync(collection, token);
        var active = new Dictionary<string, string>();
        int updated = 0;
        foreach (var doc in documents)
        {
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{embedding.Version}\n{doc.Source}\n{doc.Text}")));
            active.Add(doc.Source, hash);
            if (previous.GetValueOrDefault(doc.Source) == hash) continue;
            var points = Split(doc.Text).Select((text, chunk) => new
            {
                id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{hash}/{chunk}")).AsSpan(0, 16)).ToString(),
                vector = embedding.Encode(text),
                payload = new { tenant, source = doc.Source, fingerprint = hash, chunk, text }
            }).ToArray();
            foreach (var batch in points.Chunk(64)) await Upsert(collection, batch, token);
            updated++;
        }
        if (updated > 0 || active.Count != previous.Count)
            await Upsert(collection, new[] { new { id = Manifest, vector = embedding.Encode("manifest"), payload = new { active } } }, token);
        return new(active.Count, updated);
    }

    public static IEnumerable<string> Split(string text)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < words.Length; i += 90)
        {
            yield return string.Join(' ', words, i, Math.Min(110, words.Length - i));
            if (i + 110 >= words.Length) yield break;
        }
    }

    public async Task<Evidence[]> SearchAsync(int tenant, string query, int limit, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length > 512 || limit is < 1 or > 10) throw new ArgumentException("Invalid knowledge search.");
        string collection = Collection(tenant);
        var active = await ManifestAsync(collection, token);
        if (active.Count == 0) return [];
        var filter = new
        {
            must = new object[] {
            new { key = "tenant", match = new { value = tenant } },
            new { key = "fingerprint", match = new { any = active.Values.ToArray() } }
        }
        };
        using var res = await http.PostAsJsonAsync(collection + "/points/query", new
        {
            query = embedding.Encode(query),
            limit,
            filter,
            score_threshold = 0.04,
            with_payload = true
        }, token);
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadFromJsonAsync<JsonElement>(token);
        return json.GetProperty("result").GetProperty("points").EnumerateArray().Select(p =>
        {
            var payload = p.GetProperty("payload");
            return new Evidence(payload.GetProperty("source").GetString()!, payload.GetProperty("chunk").GetInt32(),
                payload.GetProperty("text").GetString()!, p.GetProperty("score").GetDouble());
        }).ToArray();
    }
}
