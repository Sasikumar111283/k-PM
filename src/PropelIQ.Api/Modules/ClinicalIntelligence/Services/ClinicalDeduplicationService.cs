using PropelIQ.Api.Modules.ClinicalIntelligence.Models;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public interface IClinicalDeduplicationService
{
    ClinicalDedupResultDto Enforce(
        IReadOnlyDictionary<Guid, Guid> existingPointers,
        IReadOnlyList<PatientClinicalDataPointSnapshot> candidates,
        ClinicalSimilarityScoreBatchResult similarityResult);
}

public sealed class ClinicalDeduplicationService : IClinicalDeduplicationService
{
    public ClinicalDedupResultDto Enforce(
        IReadOnlyDictionary<Guid, Guid> existingPointers,
        IReadOnlyList<PatientClinicalDataPointSnapshot> candidates,
        ClinicalSimilarityScoreBatchResult similarityResult)
    {
        ArgumentNullException.ThrowIfNull(existingPointers);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(similarityResult);

        var candidateById = candidates.ToDictionary(item => item.DataPointId);
        var duplicateToCanonical = new Dictionary<Guid, Guid>(existingPointers);

        var pendingItems = candidates
            .Where(item => !item.HasEmbedding)
            .Select(item => new ClinicalDedupPendingItemDto(
                item.DataPointId,
                item.Category,
                item.FieldName,
                "Deduplication pending - embedding unavailable"))
            .ToList();

        foreach (var link in similarityResult.DuplicateLinks)
        {
            if (!candidateById.ContainsKey(link.DuplicateDataPointId)
                || !candidateById.ContainsKey(link.CanonicalDataPointId))
            {
                continue;
            }

            if (!candidateById[link.DuplicateDataPointId].HasEmbedding
                || !candidateById[link.CanonicalDataPointId].HasEmbedding)
            {
                continue;
            }

            var duplicateId = link.DuplicateDataPointId;
            var canonicalId = ResolveCanonical(link.CanonicalDataPointId, duplicateToCanonical);

            if (duplicateToCanonical.TryGetValue(duplicateId, out var existingCanonical))
            {
                // Preserve established canonical assignment on reruns/later document arrivals.
                duplicateToCanonical[duplicateId] = ResolveCanonical(existingCanonical, duplicateToCanonical);
                continue;
            }

            if (duplicateId == canonicalId)
            {
                continue;
            }

            // Enforce one-hop depth by always pointing to root canonical.
            duplicateToCanonical[duplicateId] = canonicalId;
        }

        var flattened = Flatten(duplicateToCanonical);

        return new ClinicalDedupResultDto(
            DuplicateToCanonical: flattened,
            PossibleDuplicates: similarityResult.PossibleDuplicates
                .Select(item => new ClinicalPossibleDuplicateItemDto(
                    item.Category,
                    item.LeftDataPointId,
                    item.RightDataPointId,
                    item.CosineSimilarity,
                    item.Label))
                .ToList(),
            PendingItems: pendingItems,
            MaxChainDepth: ComputeMaxDepth(flattened));
    }

    private static Guid ResolveCanonical(Guid value, IReadOnlyDictionary<Guid, Guid> map)
    {
        var current = value;
        var visited = new HashSet<Guid>();

        while (map.TryGetValue(current, out var next)
               && current != next
               && visited.Add(current))
        {
            current = next;
        }

        return current;
    }

    private static IReadOnlyDictionary<Guid, Guid> Flatten(IReadOnlyDictionary<Guid, Guid> map)
    {
        var flattened = new Dictionary<Guid, Guid>();
        foreach (var pair in map)
        {
            var root = ResolveCanonical(pair.Value, map);
            if (pair.Key != root)
            {
                flattened[pair.Key] = root;
            }
        }

        return flattened;
    }

    private static int ComputeMaxDepth(IReadOnlyDictionary<Guid, Guid> map)
    {
        var maxDepth = 0;
        foreach (var pair in map)
        {
            var depth = 1;
            var current = pair.Value;
            var visited = new HashSet<Guid> { pair.Key };
            while (map.TryGetValue(current, out var next) && visited.Add(current))
            {
                depth++;
                current = next;
            }

            if (depth > maxDepth)
            {
                maxDepth = depth;
            }
        }

        return maxDepth;
    }
}
