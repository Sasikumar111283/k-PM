using PropelIQ.Api.Modules.ClinicalIntelligence.Models;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public interface IClinicalSourceReferenceProjectionService
{
    IReadOnlyList<CanonicalSourceReferenceDto> Project(
        IReadOnlyDictionary<Guid, Guid> duplicateToCanonical,
        IReadOnlyDictionary<Guid, Guid> sourceDocumentByDataPoint);
}

public sealed class ClinicalSourceReferenceProjectionService : IClinicalSourceReferenceProjectionService
{
    public IReadOnlyList<CanonicalSourceReferenceDto> Project(
        IReadOnlyDictionary<Guid, Guid> duplicateToCanonical,
        IReadOnlyDictionary<Guid, Guid> sourceDocumentByDataPoint)
    {
        ArgumentNullException.ThrowIfNull(duplicateToCanonical);
        ArgumentNullException.ThrowIfNull(sourceDocumentByDataPoint);

        var sourceByCanonical = new Dictionary<Guid, HashSet<Guid>>();

        foreach (var pair in sourceDocumentByDataPoint)
        {
            var dataPointId = pair.Key;
            var sourceDocumentId = pair.Value;
            var canonicalId = ResolveCanonical(dataPointId, duplicateToCanonical);

            if (!sourceByCanonical.TryGetValue(canonicalId, out var sources))
            {
                sources = new HashSet<Guid>();
                sourceByCanonical[canonicalId] = sources;
            }

            sources.Add(sourceDocumentId);
        }

        return sourceByCanonical
            .OrderBy(entry => entry.Key)
            .Select(entry => new CanonicalSourceReferenceDto(
                entry.Key,
                entry.Value.OrderBy(value => value).ToList()))
            .ToList();
    }

    private static Guid ResolveCanonical(Guid dataPointId, IReadOnlyDictionary<Guid, Guid> pointers)
    {
        var current = dataPointId;
        var visited = new HashSet<Guid>();

        while (pointers.TryGetValue(current, out var next)
               && current != next
               && visited.Add(current))
        {
            current = next;
        }

        return current;
    }
}
