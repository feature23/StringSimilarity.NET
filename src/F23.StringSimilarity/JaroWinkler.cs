/*
 * The MIT License
 *
 * Copyright 2016 feature[23]
 *
 * Permission is hereby granted, free of charge, to any person obtaining a copy
 * of this software and associated documentation files (the "Software"), to deal
 * in the Software without restriction, including without limitation the rights
 * to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
 * copies of the Software, and to permit persons to whom the Software is
 * furnished to do so, subject to the following conditions:
 *
 * The above copyright notice and this permission notice shall be included in
 * all copies or substantial portions of the Software.
 *
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
 * IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
 * FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
 * AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
 * LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
 * OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
 * THE SOFTWARE.
 */

using System;
using System.Buffers;
using System.Data.SqlTypes;
using F23.StringSimilarity.Interfaces;
using F23.StringSimilarity.Support;
// ReSharper disable SuggestVarOrType_Elsewhere
// ReSharper disable LoopCanBeConvertedToQuery

namespace F23.StringSimilarity
{
    /// <summary>
    /// The Jaro–Winkler distance metric is designed and best suited for short
    /// strings such as person names, and to detect typos; it is (roughly) a
    /// variation of Damerau-Levenshtein, where the substitution of 2 close
    /// characters is considered less important then the substitution of 2 characters
    /// that a far from each other.
    /// Jaro-Winkler was developed in the area of record linkage (duplicate
    /// detection) (Winkler, 1990). It returns a value in the interval [0.0, 1.0].
    /// The distance is computed as 1 - Jaro-Winkler similarity.
    /// </summary>
    public class JaroWinkler : INormalizedStringSimilarity, INormalizedStringDistance, INormalizedSpanSimilarity, INormalizedSpanDistance
    {
        private const double DEFAULT_THRESHOLD = 0.7;
        private const int THREE = 3;
        private const double JW_COEF = 0.1;

        /// <summary>
        /// The current value of the threshold used for adding the Winkler bonus. The default value is 0.7.
        /// </summary>
        private double Threshold { get; }

        /// <summary>
        /// Creates a new instance with default threshold (0.7)
        /// </summary>
        public JaroWinkler()
        {
            Threshold = DEFAULT_THRESHOLD;
        }

        /// <summary>
        /// Creates a new instance with given threshold to determine when Winkler bonus should
        /// be used. Set threshold to a negative value to get the Jaro distance.
        /// </summary>
        /// <param name="threshold"></param>
        public JaroWinkler(double threshold)
        {
            Threshold = threshold;
        }

        /// <summary>
        /// Compute Jaro-Winkler similarity.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <returns>The Jaro-Winkler similarity in the range [0, 1]</returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public double Similarity(string s1, string s2)
            => GetSimilarity(s1, s2, Threshold);

        /// <summary>
        /// Compute Jaro-Winkler similarity.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <param name="threshold">The threshold used for adding the Winkler bonus. Set to a
        /// negative value to get the Jaro similarity.</param>
        /// <returns>The Jaro-Winkler similarity in the range [0, 1]</returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public static double GetSimilarity(string s1, string s2, double threshold = DEFAULT_THRESHOLD)
            => GetSimilarity(s1.AsSpan(), s2.AsSpan(), threshold);

        /// <summary>
        /// Calculates the similarity between two sequences using the Jaro-Winkler distance metric.
        /// </summary>
        /// <remarks>The similarity is calculated using the Jaro-Winkler distance, which is a measure of
        /// similarity between two sequences. The result is adjusted based on common prefixes to give higher scores to
        /// sequences that share a common prefix.</remarks>
        /// <typeparam name="T">The type of elements in the sequences. Must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare. Cannot be null.</param>
        /// <param name="s2">The second sequence to compare. Cannot be null.</param>
        /// <returns>A value between 0 and 1 representing the similarity between the two sequences, where 1 indicates identical
        /// sequences and 0 indicates no similarity.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="s1"/> or <paramref name="s2"/> is null.</exception>
        public double Similarity<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2)
            where T : IEquatable<T>
            => GetSimilarity(s1, s2, Threshold);

        /// <summary>
        /// Calculates the similarity between two sequences using the Jaro-Winkler distance metric.
        /// </summary>
        /// <typeparam name="T">The type of elements in the sequences. Must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare. Cannot be null.</param>
        /// <param name="s2">The second sequence to compare. Cannot be null.</param>
        /// <param name="threshold">The threshold used for adding the Winkler bonus. Set to a
        /// negative value to get the Jaro similarity.</param>
        /// <returns>A value between 0 and 1 representing the similarity between the two sequences, where 1 indicates identical
        /// sequences and 0 indicates no similarity.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="s1"/> or <paramref name="s2"/> is null.</exception>
        public static double GetSimilarity<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2, double threshold = DEFAULT_THRESHOLD)
            where T : IEquatable<T>
        {
            if (s1 == null)
            {
                throw new ArgumentNullException(nameof(s1));
            }

            if (s2 == null)
            {
                throw new ArgumentNullException(nameof(s2));
            }

            if (s1.SequenceEqual(s2))
            {
                return 1f;
            }

            // SSNET specific: Matches returns its results as out parameters instead of an int[4]
            Matches(s1, s2, out int matches, out int halfTranspositions, out int prefix, out int maxLength);
            float m = matches;
            if (m == 0)
            {
                return 0f;
            }
            double j = ((m / s1.Length + m / s2.Length + (m - halfTranspositions) / m))
                    / THREE;
            double jw = j;

            if (j > threshold)
            {
                jw = j + Math.Min(JW_COEF, 1.0 / maxLength) * prefix * (1 - j);
            }
            return jw;
        }

        /// <summary>
        /// Return 1 - similarity.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <returns>1 - similarity</returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public double Distance(string s1, string s2)
            => GetDistance(s1, s2, Threshold);

        /// <summary>
        /// Return 1 - similarity.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <param name="threshold">The threshold used for adding the Winkler bonus. Set to a
        /// negative value to get the Jaro distance.</param>
        /// <returns>1 - similarity</returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public static double GetDistance(string s1, string s2, double threshold = DEFAULT_THRESHOLD)
            => 1.0 - GetSimilarity(s1, s2, threshold);

        /// <summary>
        /// Calculates the distance between two sequences based on their similarity.
        /// </summary>
        /// <remarks>The distance is calculated as the complement of the similarity between the two
        /// sequences.</remarks>
        /// <typeparam name="T">The type of elements in the sequences. Must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare.</param>
        /// <param name="s2">The second sequence to compare.</param>
        /// <returns>A double value representing the distance between the two sequences. The value ranges from 0.0 to 1.0, where
        /// 0.0 indicates identical sequences and 1.0 indicates completely dissimilar sequences.</returns>
        public double Distance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2)
            where T : IEquatable<T>
            => GetDistance(s1, s2, Threshold);

        /// <summary>
        /// Calculates the distance between two sequences based on their similarity.
        /// </summary>
        /// <typeparam name="T">The type of elements in the sequences. Must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare.</param>
        /// <param name="s2">The second sequence to compare.</param>
        /// <param name="threshold">The threshold used for adding the Winkler bonus. Set to a
        /// negative value to get the Jaro distance.</param>
        /// <returns>A double value representing the distance between the two sequences. The value ranges from 0.0 to 1.0, where
        /// 0.0 indicates identical sequences and 1.0 indicates completely dissimilar sequences.</returns>
        public static double GetDistance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2, double threshold = DEFAULT_THRESHOLD)
            where T : IEquatable<T>
            => 1.0 - GetSimilarity(s1, s2, threshold);

        private static void Matches<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2,
            out int matches, out int halfTranspositions, out int prefix, out int maxLength)
            where T : IEquatable<T>
        {
            // SSNET specific: one match flag per element of each sequence,
            // stack-allocated for short inputs, rented otherwise
            int length = s1.Length + s2.Length;

            if (length <= StackBuffer.MaxLength)
            {
                Span<bool> flags = stackalloc bool[length];
                MatchesCore(s1, s2, flags, out matches, out halfTranspositions, out prefix, out maxLength);
                return;
            }

            bool[] rented = ArrayPool<bool>.Shared.Rent(length);
            try
            {
                Span<bool> flags = rented.AsSpan(0, length);
                flags.Clear(); // rented arrays may hold values from a previous use
                MatchesCore(s1, s2, flags, out matches, out halfTranspositions, out prefix, out maxLength);
            }
            finally
            {
                ArrayPool<bool>.Shared.Return(rented);
            }
        }

        private static void MatchesCore<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2, Span<bool> flags,
            out int matches, out int halfTranspositions, out int prefix, out int maxLength)
            where T : IEquatable<T>
        {
            ReadOnlySpan<T> max, min;
            if (s1.Length > s2.Length)
            {
                max = s1;
                min = s2;
            }
            else
            {
                max = s2;
                min = s1;
            }
            int range = Math.Max(max.Length / 2 - 1, 0);

            // SSNET specific: the original tracks the index each element of min matched,
            // but only whether it matched is ever used, so a flag is enough
            Span<bool> min_match_flags = flags.Slice(0, min.Length);
            Span<bool> match_flags = flags.Slice(min.Length, max.Length);
            matches = 0;
            for (int mi = 0; mi < min.Length; mi++)
            {
                var c1 = min[mi];
                for (int xi = Math.Max(mi - range, 0),
                        xn = Math.Min(mi + range + 1, max.Length); xi < xn; xi++)
                {
                    if (!match_flags[xi] && c1.Equals(max[xi]))
                    {
                        min_match_flags[mi] = true;
                        match_flags[xi] = true;
                        matches++;
                        break;
                    }
                }
            }

            // SSNET specific: rather than copying the matched elements of min and max
            // into two new arrays and comparing those, walk both sequences in step,
            // pairing the kth matched element of min with the kth matched element of max
            int transpositions = 0;
            for (int mi = 0, xi = 0; mi < min.Length; mi++)
            {
                if (!min_match_flags[mi])
                {
                    continue;
                }

                while (!match_flags[xi])
                {
                    xi++;
                }

                if (!min[mi].Equals(max[xi]))
                {
                    transpositions++;
                }

                xi++;
            }

            prefix = 0;
            for (int mi = 0; mi < min.Length; mi++)
            {
                if (s1[mi].Equals(s2[mi]))
                {
                    prefix++;
                }
                else
                {
                    break;
                }
            }
            halfTranspositions = transpositions / 2;
            maxLength = max.Length;
        }
    }
}
