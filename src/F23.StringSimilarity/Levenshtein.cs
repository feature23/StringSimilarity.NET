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
using F23.StringSimilarity.Interfaces;
using F23.StringSimilarity.Support;
// ReSharper disable SuggestVarOrType_Elsewhere
// ReSharper disable TooWideLocalVariableScope

namespace F23.StringSimilarity
{
    /// <summary>
    /// The Levenshtein distance between two words is the Minimum number of
    /// single-character edits (insertions, deletions or substitutions) required to
    /// change one string into the other.
    /// </summary>
    public class Levenshtein : IMetricStringDistance, IMetricSpanDistance
    {
        /// <summary>
        /// Equivalent to Distance(s1, s2, Int32.MaxValue).
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <returns>The Levenshtein distance between strings</returns>
        public double Distance(string s1, string s2) => GetDistance(s1, s2);

        /// <inheritdoc cref="Distance(string, string)"/>
        public static double GetDistance(string s1, string s2) => GetDistance(s1, s2, int.MaxValue);

        /// <summary>
        /// The Levenshtein distance, or edit distance, between two words is the
        /// Minimum number of single-character edits (insertions, deletions or
        /// substitutions) required to change one word into the other.
        ///
        /// http://en.wikipedia.org/wiki/Levenshtein_distance
        ///
        /// It is always at least the difference of the sizes of the two strings.
        /// It is at most the length of the longer string.
        /// It is zero if and only if the strings are equal.
        /// If the strings are the same size, the HamMing distance is an upper bound
        /// on the Levenshtein distance.
        /// The Levenshtein distance verifies the triangle inequality (the distance
        /// between two strings is no greater than the sum Levenshtein distances from
        /// a third string).
        ///
        /// Implementation uses dynamic programMing (Wagner–Fischer algorithm), with
        /// only 2 rows of data. The space requirement is thus O(m) and the algorithm
        /// runs in O(mn).
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <param name="limit">The maximum result to compute before stopping. This
        /// means that the calculation can terminate early if you
        /// only care about strings with a certain similarity.
        /// Set this to Int32.MaxValue if you want to run the
        /// calculation to completion in every case.</param>
        /// <returns>The Levenshtein distance between strings</returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public double Distance(string s1, string s2, int limit)
            => GetDistance(s1, s2, limit);

        /// <inheritdoc cref="Distance(string, string, int)"/>
        public static double GetDistance(string s1, string s2, int limit)
            => GetDistance(s1.AsSpan(), s2.AsSpan(), limit);

        /// <summary>
        /// Calculates the distance between two sequences of elements.
        /// </summary>
        /// <remarks>This method uses a default maximum threshold for the distance calculation. For custom
        /// thresholds, use an overload that accepts a threshold parameter.</remarks>
        /// <typeparam name="T">The type of elements in the sequences. Must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare.</param>
        /// <param name="s2">The second sequence to compare.</param>
        /// <returns>A <see cref="double"/> representing the distance between the two sequences. The specific meaning of the
        /// distance depends on the implementation of the comparison logic.</returns>
        public double Distance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2)
            where T : IEquatable<T>
            => GetDistance(s1, s2);

        /// <inheritdoc cref="Distance{T}(ReadOnlySpan{T}, ReadOnlySpan{T})"/>
        public static double GetDistance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2)
            where T : IEquatable<T>
            => GetDistance(s1, s2, int.MaxValue);

        /// <summary>
        /// Calculates the edit distance (Levenshtein distance) between two sequences, with an optional upper limit.
        /// </summary>
        /// <remarks>The edit distance is a measure of the minimum number of single-element edits
        /// (insertions, deletions, or substitutions) required to transform one sequence into the other. This method is
        /// optimized to stop processing early if the distance exceeds the specified <paramref name="limit"/>.</remarks>
        /// <typeparam name="T">The type of elements in the sequences. The type must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare. Cannot be null.</param>
        /// <param name="s2">The second sequence to compare. Cannot be null.</param>
        /// <param name="limit">The maximum distance to calculate. If the edit distance exceeds this value, the method returns <paramref
        /// name="limit"/>.</param>
        /// <returns>The edit distance between <paramref name="s1"/> and <paramref name="s2"/>. If the sequences are identical,
        /// the result is 0. If the distance exceeds <paramref name="limit"/>, the method returns <paramref
        /// name="limit"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="s1"/> or <paramref name="s2"/> is null.</exception>
        public double Distance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2, int limit)
            where T : IEquatable<T>
            => GetDistance(s1, s2, limit);

        /// <inheritdoc cref="Distance{T}(ReadOnlySpan{T}, ReadOnlySpan{T}, int)"/>
        public static double GetDistance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2, int limit)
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
                return 0;
            }

            if (s1.Length == 0)
            {
                return s2.Length;
            }

            if (s2.Length == 0)
            {
                return s1.Length;
            }

            // create two work vectors of integer distances
            // SSNET specific: stack-allocate the work vectors for short inputs, rent them otherwise
            int length = s2.Length + 1;

            if (length <= StackBuffer.MaxLength)
            {
                Span<int> v0 = stackalloc int[length];
                Span<int> v1 = stackalloc int[length];
                return DistanceCore(s1, s2, limit, v0, v1);
            }

            int[] rented = ArrayPool<int>.Shared.Rent(length * 2);
            try
            {
                return DistanceCore(s1, s2, limit, rented.AsSpan(0, length), rented.AsSpan(length, length));
            }
            finally
            {
                ArrayPool<int>.Shared.Return(rented);
            }
        }

        private static int DistanceCore<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2, int limit, Span<int> v0, Span<int> v1)
            where T : IEquatable<T>
        {
            // initialize v0 (the previous row of distances)
            // this row is A[0][i]: edit distance for an empty s
            // the distance is just the number of characters to delete from t
            for (int i = 0; i < v0.Length; i++)
            {
                v0[i] = i;
            }

            for (int i = 0; i < s1.Length; i++)
            {
                // calculate v1 (current row distances) from the previous row v0
                // first element of v1 is A[i+1][0]
                //   edit distance is delete (i+1) chars from s to match empty t
                v1[0] = i + 1;

                int minv1 = v1[0];

                // use formula to fill in the rest of the row
                for (int j = 0; j < s2.Length; j++)
                {
                    int cost = 1;
                    if (s1[i].Equals(s2[j]))
                    {
                        cost = 0;
                    }

                    v1[j + 1] = Math.Min(
                        v1[j] + 1, // Cost of insertion
                        Math.Min(
                            v0[j + 1] + 1, // Cost of remove
                            v0[j] + cost)); // Cost of substitution

                    minv1 = Math.Min(minv1, v1[j + 1]);
                }

                if (minv1 >= limit)
                {
                    return limit;
                }

                // copy v1 (current row) to v0 (previous row) for next iteration
                // System.arraycopy(v1, 0, v0, 0, v0.length);

                // Flip references to current and previous row
                // SSNET specific: swap the spans (a tuple swap cannot hold spans)
                Span<int> vtemp = v0;
                v0 = v1;
                v1 = vtemp;
            }

            return v0[s2.Length];
        }
    }
}
