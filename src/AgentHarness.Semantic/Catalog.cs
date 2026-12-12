using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentHarness.Semantic;

public sealed record SourceColumn(string Name, int Position, string Type, short Length, byte Precision,
    byte Scale, bool Nullable, bool Computed, bool Identity, string? ExpressionHash, string? Collation, bool Masked = false);
public sealed record KeyPart(string Column, string? TargetColumn);
public sealed record SourceKey(string Name, string Kind, string? Target, KeyPart[] Parts, string? Rules);
public sealed record SourceEntity(string Name, string Label, string Kind, SourceColumn[] Columns,
    SourceKey[] Keys, string? DefinitionHash);
public sealed record BusinessDefinition(string Description, string[] Synonyms, string? Metric,
    string Status, string Provenance);
public sealed record CatalogEntity(SourceEntity Schema, BusinessDefinition Definition);
public sealed record CatalogChange(string Entity, string Kind, string Member);
public sealed record CatalogRevision(int Version, DateTimeOffset Created, CatalogChange[] Changes);
public sealed record CatalogVersion(int Version, DateTimeOffset Created, CatalogEntity[] Entities, CatalogChange[] Changes);

public static partial class CatalogBuilder
{
    public static CatalogVersion Synchronize(CatalogVersion? previous, SourceEntity[] discovered)
    {
        var prior = previous?.Entities.ToDictionary(x => x.Schema.Name) ?? [];
        var changes = new List<CatalogChange>();
        var entities = new List<CatalogEntity>();
        foreach (var schema in discovered.OrderBy(x => x.Name, StringComparer.Ordinal))
        {
            if (!prior.Remove(schema.Name, out var old))
            {
                changes.Add(new(schema.Name, "entity-added", schema.Name));
                entities.Add(new(schema, Infer(schema)));
                continue;
            }

            int before = changes.Count;
            if (schema.Kind != old.Schema.Kind || schema.DefinitionHash != old.Schema.DefinitionHash)
                changes.Add(new(schema.Name, "entity-changed", schema.Name));
            Compare(schema.Name, "column", old.Schema.Columns, schema.Columns, c => c.Name, changes);
            Compare(schema.Name, "key", old.Schema.Keys, schema.Keys, k => k.Name, changes);
            var definition = old.Definition;
            if (changes.Count != before && definition.Status == "approved")
                definition = definition with { Status = "needs-review" };
            entities.Add(new(schema, definition));
        }

        changes.AddRange(prior.Keys.Order(StringComparer.Ordinal).Select(name => new CatalogChange(name, "entity-removed", name)));
        if (previous != null && changes.Count == 0) return previous;

        // A metric view may depend on another changed object even when its own signature is stable.
        var published = entities.Select(e => e.Definition is { Metric: not null, Status: "approved" }
            ? e with { Definition = e.Definition with { Status = "needs-review" } } : e).ToArray();
        return new((previous?.Version ?? 0) + 1, DateTimeOffset.UtcNow, published, changes.ToArray());
    }

    public static CatalogVersion Review(CatalogVersion current, int expectedVersion, string entity,
        string description, string[] synonyms, string? metric, string reviewer)
    {
        if (current.Version != expectedVersion) throw new InvalidOperationException("Catalog changed. Reload before review.");
        if (string.IsNullOrWhiteSpace(description) || description.Length > 2048 ||
            string.IsNullOrWhiteSpace(reviewer) || reviewer.Length > 100 || metric?.Length > 2048 ||
            synonyms.Length > 32 || synonyms.Any(s => string.IsNullOrWhiteSpace(s) || s.Length > 128))
            throw new ArgumentException("Invalid review fields.");
        if (!current.Entities.Any(e => e.Schema.Name == entity)) throw new ArgumentException("Unknown entity.");
        var definition = new BusinessDefinition(description.Trim(), synonyms.Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), metric?.Trim(), "approved", reviewer);
        var entities = current.Entities.Select(e => e.Schema.Name == entity ? e with { Definition = definition } : e).ToArray();
        return new(current.Version + 1, DateTimeOffset.UtcNow, entities, [new(entity, "definition-approved", entity)]);
    }

    private static void Compare<T>(string entity, string kind, T[] prior, T[] current, Func<T, string> name,
        List<CatalogChange> changes)
    {
        var old = prior.ToDictionary(name);
        foreach (var member in current)
        {
            string key = name(member);
            if (!old.Remove(key, out var previous)) changes.Add(new(entity, kind + "-added", key));
            else if (JsonSerializer.Serialize(previous) != JsonSerializer.Serialize(member))
                changes.Add(new(entity, kind + "-changed", key));
        }
        changes.AddRange(old.Keys.Select(key => new CatalogChange(entity, kind + "-removed", key)));
    }

    private static BusinessDefinition Infer(SourceEntity entity)
    {
        string label = WordBoundary().Replace(entity.Label, " ").ToLowerInvariant();
        var (description, synonyms, metric) = entity.Name switch
        {
            "[dbo].[MonthlyCashflow]" => ("Monthly payment captures and refunds by tenant.", new[] { "cash flow", "refund rate" },
                "100 × refunded amount / captured amount by posting month. A zero denominator yields NULL."),
            "[dbo].[CategorySales]" => ("Fulfilled sales by order month and assigned category.", new[] { "category revenue", "sales" },
                "Sum of quantity × unit price less recorded line discounts on fulfilled orders."),
            "[dbo].[LowStock]" => ("Stock positions at or below their reorder points.", new[] { "replenishment", "low inventory" },
                "Count warehouse and SKU positions where on-hand quantity is at or below the reorder point."),
            _ => ($"{entity.Kind} describing {label}.", new[] { label }, (string?)null)
        };
        return new(description, synonyms, metric, "inferred", "catalog-rules/v1");
    }

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex WordBoundary();
}
