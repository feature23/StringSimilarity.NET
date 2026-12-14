using BenchmarkDotNet.Attributes;

namespace F23.StringSimilarity.Benchmarks;

/// <summary>
/// Benchmarks the algorithms that allocate per-call work buffers sized by the input,
/// across a range of input lengths. Used to measure the effect of stack-allocating
/// or pooling those buffers (#52): short inputs should fit under a stackalloc threshold,
/// long inputs should not.
/// </summary>
/// <remarks>
/// Instances and inputs are created once in <see cref="Setup"/> so that only the
/// distance computation itself is measured.
/// </remarks>
[MemoryDiagnoser]
public class LengthBenchmarks
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz";

    private readonly Damerau _damerau = new();
    private readonly JaroWinkler _jaroWinkler = new();
    private readonly Levenshtein _levenshtein = new();
    private readonly LongestCommonSubsequence _lcs = new();
    private readonly MetricLCS _metricLcs = new();
    private readonly NGram _ngram = new();
    private readonly NormalizedLevenshtein _normalizedLevenshtein = new();
    private readonly OptimalStringAlignment _osa = new();
    private readonly WeightedLevenshtein _weightedLevenshtein = new(new ExampleCharSub());

    private string _s1 = "";
    private string _s2 = "";

    [Params(5, 50, 500)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        // Fixed seed so every run, and every library version, compares the same strings.
        var random = new Random(52);

        var s1 = new char[Length];
        for (int i = 0; i < s1.Length; i++)
        {
            s1[i] = Alphabet[random.Next(Alphabet.Length)];
        }

        // s2 is a mutated copy of s1 (about 20% of positions substituted or transposed)
        // so the strings are similar but not equal. Equal strings would short-circuit
        // most algorithms, and unrelated strings would leave Jaro-Winkler without matches.
        var s2 = (char[])s1.Clone();
        for (int i = 0; i < s2.Length; i++)
        {
            if (random.NextDouble() >= 0.2)
            {
                continue;
            }

            if (i + 1 < s2.Length && random.Next(2) == 0)
            {
                (s2[i], s2[i + 1]) = (s2[i + 1], s2[i]);
                i++;
            }
            else
            {
                s2[i] = Alphabet[random.Next(Alphabet.Length)];
            }
        }

        _s1 = new string(s1);
        _s2 = new string(s2);
    }

    [Benchmark]
    public double Damerau() => _damerau.Distance(_s1, _s2);

    [Benchmark]
    public double JaroWinkler() => _jaroWinkler.Distance(_s1, _s2);

    [Benchmark]
    public double Levenshtein() => _levenshtein.Distance(_s1, _s2);

    [Benchmark]
    public double LongestCommonSubsequence() => _lcs.Distance(_s1, _s2);

    [Benchmark]
    public double MetricLCS() => _metricLcs.Distance(_s1, _s2);

    [Benchmark]
    public double NGram() => _ngram.Distance(_s1, _s2);

    [Benchmark]
    public double NormalizedLevenshtein() => _normalizedLevenshtein.Distance(_s1, _s2);

    [Benchmark]
    public double OptimalStringAlignment() => _osa.Distance(_s1, _s2);

    [Benchmark]
    public double WeightedLevenshtein() => _weightedLevenshtein.Distance(_s1, _s2);

    private class ExampleCharSub : ICharacterSubstitution
    {
        public double Cost(char c1, char c2) => c1 == 't' && c2 == 'r' ? 0.5 : 1.0;
    }
}
