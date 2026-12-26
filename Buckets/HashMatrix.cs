using static Buckets.StringHashes;

namespace Buckets;

public sealed class HashMatrix
{
    public const int Side = 600;
    public const int Range = Side * Side;
    public static readonly Func<string, uint, uint>[] Algorithms =
    [
        Additive, ExclusiveOr, SAX, SDMB, Bernstein, BernsteinModified,
        JenkinsOneAtATime, FNV1, FNV1A, MurmurHash2, MurmurHash3
    ];

    public static readonly string[] Sources =
    [
        "Random alphanumeric", "Random with symbols", "Sequential numbers",
        "Sequential alphanumeric", "Sequential with symbols"
    ];

    public long[] Counts { get; } = new long[Range];
    public long Total { get; private init; }
    public long Minimum { get; private set; }
    public long Maximum { get; private set; }

    public static HashMatrix Compute(int algorithm, int source, int length, int multiplier,
        bool parallel, IProgress<int>? progress = null, CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(multiplier, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 1);
        var hash = Algorithms[algorithm];
        var result = new HashMatrix { Total = (long)Range * multiplier };
        long completed = 0;
        // Check for cancellation frequently, but only post whole percentages to the UI.
        void Batch(long batch)
        {
            long start = batch * 400;
            for (long i = start; i < start + 400; i++)
            {
                token.ThrowIfCancellationRequested();
                string key = source switch
                {
                    0 => Generator.RandomAlphaNumeric(length, parallel),
                    1 => Generator.RandomAlphaNumericSpecial(length, parallel),
                    2 => i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    3 => Generator.NumberToTextAlphaNumeric(i),
                    4 => Generator.NumberToTextAlphaNumericSpecial(i),
                    _ => throw new ArgumentOutOfRangeException(nameof(source))
                };
                ref long count = ref result.Counts[hash(key, Range)];
                if (parallel) Interlocked.Increment(ref count);
                else count++;
            }
            long done = Interlocked.Increment(ref completed);
            long step = result.Total / 400 / 100;
            if (done % step == 0) progress?.Report((int)(done / step));
        }

        long batches = result.Total / 400;
        if (parallel)
            Parallel.For(0L, batches, new ParallelOptions { CancellationToken = token }, Batch);
        else
            for (long b = 0; b < batches; b++) Batch(b);

        result.Minimum = result.Counts.Min();
        result.Maximum = result.Counts.Max();
        return result;
    }
}
