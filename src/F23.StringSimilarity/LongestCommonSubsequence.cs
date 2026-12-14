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

namespace F23.StringSimilarity
{
    /// <summary>
    /// The longest common subsequence (LCS) problem consists in finding the longest
    /// subsequence common to two (or more) sequences. It differs from problems of
    /// finding common substrings: unlike substrings, subsequences are not required
    /// to occupy consecutive positions within the original sequences.
    ///
    /// It is used by the diff utility, by Git for reconciling multiple changes, etc.
    ///
    /// The LCS distance between Strings X (length n) and Y (length m) is n + m - 2
    /// |LCS(X, Y)| min = 0 max = n + m
    ///
    /// LCS distance is equivalent to Levenshtein distance, when only insertion and
    /// deletion is allowed (no substitution), or when the cost of the substitution
    /// is the double of the cost of an insertion or deletion.
    ///
    /// This class implements the dynamic programming approach, which runs in
    /// O(m * n). Only 2 rows of the matrix are kept, so the space requirement is
    /// O(m).
    /// </summary>
    public class LongestCommonSubsequence : IStringDistance, ISpanDistance
    {
        /// <summary>
        /// Return the LCS distance between strings s1 and s2, computed as |s1| +
        /// |s2| - 2 * |LCS(s1, s2)|.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <returns>
        /// The LCS distance between strings s1 and s2, computed as |s1| +
        /// |s2| - 2 * |LCS(s1, s2)|
        /// </returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public double Distance(string s1, string s2)
            => GetDistance(s1, s2);

        /// <inheritdoc cref="Distance(string, string)"/>
        public static double GetDistance(string s1, string s2)
        {
            if (s1 == null)
            {
                throw new ArgumentNullException(nameof(s1));
            }

            if (s2 == null)
            {
                throw new ArgumentNullException(nameof(s2));
            }

            return GetDistance(s1.AsSpan(), s2.AsSpan());
        }

        /// <summary>
        /// Calculates the distance between two sequences based on their similarity.
        /// </summary>
        /// <remarks>The distance is calculated as the sum of the lengths of the two sequences minus twice
        /// the length of their longest common subsequence.</remarks>
        /// <typeparam name="T">The type of elements in the sequences. Must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare.</param>
        /// <param name="s2">The second sequence to compare.</param>
        /// <returns>A non-negative <see cref="double"/> representing the distance between the two sequences.  Returns 0 if the
        /// sequences are identical.</returns>
        public double Distance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2)
            where T : IEquatable<T>
            => GetDistance(s1, s2);

        /// <inheritdoc cref="Distance{T}(ReadOnlySpan{T}, ReadOnlySpan{T})"/>
        public static double GetDistance<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2)
            where T : IEquatable<T>
        {
            if (s1.SequenceEqual(s2))
            {
                return 0;
            }

            return s1.Length + s2.Length - 2 * GetLength(s1, s2);
        }

        /// <summary>
        ///  Return the length of Longest Common Subsequence (LCS) between strings s1
        ///  and s2.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <returns>The length of LCS(s2, s2)</returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public int Length(string s1, string s2)
            => GetLength(s1, s2);

        /// <inheritdoc cref="Length(string, string)"/>
        public static int GetLength(string s1, string s2)
        {
            if (s1 == null)
            {
                throw new ArgumentNullException(nameof(s1));
            }

            if (s2 == null)
            {
                throw new ArgumentNullException(nameof(s2));
            }

            return GetLength(s1.AsSpan(), s2.AsSpan());
        }

        /// <summary>
        ///  Return the length of Longest Common Subsequence (LCS) between sequences s1
        ///  and s2.
        /// </summary>
        /// <typeparam name="T">The type of elements in the sequences. Must implement <see cref="IEquatable{T}"/>.</typeparam>
        /// <param name="s1">The first sequence to compare.</param>
        /// <param name="s2">The second sequence to compare.</param>
        /// <returns>The length of LCS(s1, s2)</returns>
        public static int GetLength<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2)
            where T : IEquatable<T>
        {
            /* function LCSLength(X[1..m], Y[1..n])
             C = array(0..m, 0..n)
             for i := 0..m
             C[i,0] = 0
             for j := 0..n
             C[0,j] = 0
             for i := 1..m
             for j := 1..n
             if X[i] = Y[j]
             C[i,j] := C[i-1,j-1] + 1
             else
             C[i,j] := max(C[i,j-1], C[i-1,j])
             return C[m,n]
             */
            // SSNET specific: row i of C only depends on row i - 1, so keep just those
            // two rows instead of the whole matrix. The rows are stack-allocated for
            // short inputs and rented otherwise.
            int length = s2.Length + 1;

            if (length <= StackBuffer.MaxLength)
            {
                Span<int> previous = stackalloc int[length];
                Span<int> current = stackalloc int[length];
                return GetLengthCore(s1, s2, previous, current);
            }

            int[] rented = ArrayPool<int>.Shared.Rent(length * 2);
            try
            {
                return GetLengthCore(s1, s2, rented.AsSpan(0, length), rented.AsSpan(length, length));
            }
            finally
            {
                ArrayPool<int>.Shared.Return(rented);
            }
        }

        private static int GetLengthCore<T>(ReadOnlySpan<T> s1, ReadOnlySpan<T> s2, Span<int> previous, Span<int> current)
            where T : IEquatable<T>
        {
            int s1_length = s1.Length;
            int s2_length = s2.Length;

            // previous is row 0: C[0,j] = 0
            // (a rented buffer may hold values from a previous use, so always clear it)
            previous.Clear();

            for (int i = 1; i <= s1_length; i++)
            {
                // C[i,0] = 0
                current[0] = 0;

                for (int j = 1; j <= s2_length; j++)
                {
                    if (s1[i - 1].Equals(s2[j - 1]))
                    {
                        current[j] = previous[j - 1] + 1;
                    }
                    else
                    {
                        current[j] = Math.Max(current[j - 1], previous[j]);
                    }
                }

                // The row just computed becomes the previous row
                Span<int> temp = previous;
                previous = current;
                current = temp;
            }

            // After the last swap, previous holds row s1_length
            return previous[s2_length];
        }
    }
}
