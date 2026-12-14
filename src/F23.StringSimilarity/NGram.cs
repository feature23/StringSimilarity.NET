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
// ReSharper disable ConvertIfStatementToReturnStatement
// ReSharper disable SuggestVarOrType_Elsewhere
// ReSharper disable JoinDeclarationAndInitializer
// ReSharper disable TooWideLocalVariableScope

namespace F23.StringSimilarity
{
    /// <summary>
    /// N-Gram Similarity as defined by Kondrak, "N-Gram Similarity and Distance",
    /// String Processing and Information Retrieval, Lecture Notes in Computer
    /// Science Volume 3772, 2005, pp 115-126.
    /// 
    /// The algorithm uses affixing with special character '\n' to increase the
    /// weight of first characters. The normalization is achieved by dividing the
    /// total similarity score the original length of the longest word.
    /// 
    /// total similarity score the original length of the longest word.
    /// </summary>
    public class NGram : INormalizedStringDistance
    {
        /// <summary>
        /// The default size of the n-grams, used when no value of n is given.
        /// </summary>
        public const int DEFAULT_N = 2;

        private readonly int n;

        /// <summary>
        /// Initializes a new instance of the <see cref="NGram"/> class with the default value for N.
        /// </summary>
        /// <remarks>This constructor sets the N-gram size to the default value defined by <see
        /// cref="DEFAULT_N"/>. Use this constructor when you want to create an NGram instance with the default
        /// configuration.</remarks>
        public NGram() : this(DEFAULT_N) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="NGram"/> class with the specified size.
        /// </summary>
        /// <param name="n">The size of the n-gram. Must be a positive integer.</param>
        public NGram(int n)
        {
            this.n = n;
        }

        /// <summary>
        /// Compute n-gram distance.
        /// </summary>
        /// <param name="s0">The first string to compare.</param>
        /// <param name="s1">The second string to compare.</param>
        /// <returns>The computed n-gram distance in the range [0, 1]</returns>
        /// <exception cref="ArgumentNullException">If s0 or s1 is null.</exception>
        public double Distance(string s0, string s1)
            => GetDistance(s0, s1, n);

        /// <summary>
        /// Compute n-gram distance.
        /// </summary>
        /// <param name="s0">The first string to compare.</param>
        /// <param name="s1">The second string to compare.</param>
        /// <param name="n">The size of the n-grams to compare.</param>
        /// <returns>The computed n-gram distance in the range [0, 1]</returns>
        /// <exception cref="ArgumentNullException">If s0 or s1 is null.</exception>
        public static double GetDistance(string s0, string s1, int n = DEFAULT_N)
        {
            if (s0 == null)
            {
                throw new ArgumentNullException(nameof(s0));
            }

            if (s1 == null)
            {
                throw new ArgumentNullException(nameof(s1));
            }

            int sl = s0.Length;
            int tl = s1.Length;

            if (s0.Equals(s1))
            {
                return 0;
            }

            if (sl == 0 || tl == 0)
            {
                return 1;
            }

            int cost = 0;
            if (sl < n || tl < n)
            {
                for (int i1 = 0, ni = Math.Min(sl, tl); i1 < ni; i1++)
                {
                    if (s0[i1] != s1[i1])
                    {
                        cost++;
                    }
                }
                return (float)cost / Math.Max(sl, tl);
            }

            // SSNET specific: stack-allocate the work buffers for short inputs, rent them otherwise
            int saLength = sl + n - 1;

            if (sl + n <= StackBuffer.MaxLength)
            {
                Span<char> sa = stackalloc char[saLength];
                Span<char> prefixedNGram = stackalloc char[n];
                Span<float> p = stackalloc float[sl + 1];
                Span<float> d = stackalloc float[sl + 1];
                return DistanceCore(s0, s1, n, sa, prefixedNGram, p, d);
            }

            char[] rentedChars = ArrayPool<char>.Shared.Rent(saLength + n);
            float[] rentedFloats = ArrayPool<float>.Shared.Rent((sl + 1) * 2);
            try
            {
                return DistanceCore(s0, s1, n,
                    rentedChars.AsSpan(0, saLength),
                    rentedChars.AsSpan(saLength, n),
                    rentedFloats.AsSpan(0, sl + 1),
                    rentedFloats.AsSpan(sl + 1, sl + 1));
            }
            finally
            {
                ArrayPool<char>.Shared.Return(rentedChars);
                ArrayPool<float>.Shared.Return(rentedFloats);
            }
        }

        private static double DistanceCore(string s0, string s1, int n,
            Span<char> sa,
            Span<char> prefixedNGram,
            Span<float> p, // 'previous' cost array, horizontally
            Span<float> d) // Cost array, horizontally
        {
            const char special = '\n';
            int sl = s0.Length;
            int tl = s1.Length;
            int cost;

            // Construct sa with prefix
            for (int i1 = 0; i1 < sa.Length; i1++)
            {
                if (i1 < n - 1)
                {
                    sa[i1] = special; // Add prefix
                }
                else
                {
                    sa[i1] = s0[i1 - n + 1];
                }
            }
            // Indexes into strings s and t
            int i; // Iterates through source
            int j; // Iterates through target

            ReadOnlySpan<char> t_j; // jth n-gram of t

            for (i = 0; i <= sl; i++)
            {
                p[i] = i;
            }

            for (j = 1; j <= tl; j++)
            {
                // Construct t_j n-gram 
                if (j < n)
                {
                    for (int ti = 0; ti < n - j; ti++)
                    {
                        prefixedNGram[ti] = special; // Add prefix
                    }
                    for (int ti = n - j; ti < n; ti++)
                    {
                        prefixedNGram[ti] = s1[ti - (n - j)];
                    }
                    t_j = prefixedNGram;
                }
                else
                {
                    // SSNET specific: slice the n-gram instead of copying it to a new array
                    t_j = s1.AsSpan(j - n, n);
                }
                d[0] = j;
                for (i = 1; i <= sl; i++)
                {
                    cost = 0;
                    int tn = n;
                    // Compare sa to t_j
                    for (int ni = 0; ni < n; ni++)
                    {
                        if (sa[i - 1 + ni] != t_j[ni])
                        {
                            cost++;
                        }
                        else if (sa[i - 1 + ni] == special)
                        { 
                            // Discount matches on prefix
                            tn--;
                        }
                    }
                    float ec = (float)cost / tn;
                    // Minimum of cell to the left+1, to the top+1, diagonally left and up +cost
                    d[i] = Math.Min(Math.Min(d[i - 1] + 1, p[i] + 1), p[i - 1] + ec);
                }
                // Copy current distance counts to 'previous row' distance counts
                // SSNET specific: swap the spans (a tuple swap cannot hold spans)
                Span<float> temp = p;
                p = d;
                d = temp;
            }

            // Our last action in the above loop was to switch d and p, so p now
            // actually has the most recent cost counts
            return p[sl] / Math.Max(tl, sl);
        }
    }
}
