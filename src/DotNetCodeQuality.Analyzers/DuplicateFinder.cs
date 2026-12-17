using System.Collections.Generic;

namespace DotNetCodeQuality.Analyzers;

internal static class DuplicateFinder
{
    private const ulong HashBase = 1099511628211;

    public static IEnumerable<Duplicate> Find(IReadOnlyList<int[]> sequences, int minimumLength)
    {
        var firstOccurrences = new Dictionary<ulong, Position>();
        var leadingFactor = LeadingFactor(minimumLength);
        for (var sequence = 0; sequence < sequences.Count; sequence++)
        {
            var codes = sequences[sequence];
            var hash = 0UL;
            var nextStart = 0;
            for (var end = 0; end < codes.Length; end++)
            {
                if (end >= minimumLength)
                {
                    hash = unchecked(hash - ((ulong)codes[end - minimumLength] * leadingFactor));
                }

                hash = unchecked((hash * HashBase) + (ulong)codes[end]);
                var current = new Position(sequence, end - minimumLength + 1);
                if (current.Start < nextStart)
                {
                    continue;
                }

                if (!firstOccurrences.TryGetValue(hash, out var original))
                {
                    firstOccurrences.Add(hash, current);
                    continue;
                }

                var length = MatchLength(sequences, original, current);
                if (length >= minimumLength)
                {
                    yield return new Duplicate(current, original, length);
                    nextStart = current.Start + length;
                }
            }
        }
    }

    private static ulong LeadingFactor(int length)
    {
        var factor = 1UL;
        for (var i = 1; i < length; i++)
        {
            factor = unchecked(factor * HashBase);
        }

        return factor;
    }

    private static int MatchLength(IReadOnlyList<int[]> sequences, Position original, Position copy)
    {
        var originalCodes = sequences[original.Sequence];
        var copyCodes = sequences[copy.Sequence];
        var originalEnd = original.Sequence == copy.Sequence ? copy.Start : originalCodes.Length;
        var length = 0;
        while (original.Start + length < originalEnd
            && copy.Start + length < copyCodes.Length
            && originalCodes[original.Start + length] == copyCodes[copy.Start + length])
        {
            length++;
        }

        return length;
    }

    internal readonly struct Position(int sequence, int start)
    {
        public int Sequence { get; } = sequence;

        public int Start { get; } = start;
    }

    internal readonly struct Duplicate(Position copy, Position original, int length)
    {
        public Position Copy { get; } = copy;

        public Position Original { get; } = original;

        public int Length { get; } = length;
    }
}
