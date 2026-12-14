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
using System.Threading;
using F23.StringSimilarity.Interfaces;
// ReSharper disable SuggestVarOrType_Elsewhere
// ReSharper disable TooWideLocalVariableScope
// ReSharper disable IntroduceOptionalParameters.Global

namespace F23.StringSimilarity
{
    /// <summary>
    /// Implementation of Levenshtein that allows to define different weights for
    /// different character substitutions.
    /// </summary>
    public class WeightedLevenshtein : IStringDistance
    {
        private readonly ICharacterSubstitution _characterSubstitution;
        private readonly ICharacterInsDel _characterInsDel;

        /// <summary>
        /// Instantiate with provided character substitution.
        /// </summary>
        /// <param name="characterSubstitution">The strategy to determine character substitution weights.</param>
        public WeightedLevenshtein(ICharacterSubstitution characterSubstitution)
            : this(characterSubstitution, null)
        {
        }

        /// <summary>
        /// Instantiate with provided character substitution, insertion, and
        /// deletion weights.
        /// </summary>
        /// <param name="characterSubstitution">The strategy to determine character substitution weights.</param>
        /// <param name="characterInsDel">The strategy to determine character insertion/deletion weights.</param>
        public WeightedLevenshtein(ICharacterSubstitution characterSubstitution,
            ICharacterInsDel characterInsDel)
        {
            _characterSubstitution = characterSubstitution;
            _characterInsDel = characterInsDel;
        }

        /// <summary>
        /// Equivalent to Distance(s1, s2, Double.MaxValue).
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <returns>The computed weighted Levenshtein distance.</returns>
        public double Distance(string s1, string s2)
            => GetDistance(s1, s2, _characterSubstitution, _characterInsDel);

        /// <summary>
        /// Compute Levenshtein distance using provided weights for substitution.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <param name="limit">The maximum result to compute before stopping. This
        /// means that the calculation can terminate early if you
        /// only care about strings with a certain similarity.
        /// Set this to Double.MaxValue if you want to run the
        /// calculation to completion in every case.</param>
        /// <returns>The computed weighted Levenshtein distance.</returns>
        /// <exception cref="ArgumentNullException">If s1 or s2 is null.</exception>
        public double Distance(string s1, string s2, double limit)
            => GetDistance(s1, s2, _characterSubstitution, _characterInsDel, limit);

        /// <summary>
        /// Compute Levenshtein distance using provided weights for substitution.
        /// </summary>
        /// <param name="s1">The first string to compare.</param>
        /// <param name="s2">The second string to compare.</param>
        /// <param name="characterSubstitution">The strategy to determine character substitution weights.</param>
        /// <param name="characterInsDel">The strategy to determine character insertion/deletion weights,
        /// or null to use a weight of 1.0 for every insertion and deletion.</param>
        /// <param name="limit">The maximum result to compute before stopping. This
        /// means that the calculation can terminate early if you
        /// only care about strings with a certain similarity.
        /// Set this to Double.MaxValue if you want to run the
        /// calculation to completion in every case.</param>
        /// <returns>The computed weighted Levenshtein distance.</returns>
        /// <exception cref="ArgumentNullException">If s1, s2 or characterSubstitution is null.</exception>
        public static double GetDistance(string s1, string s2,
            ICharacterSubstitution characterSubstitution,
            ICharacterInsDel characterInsDel = null,
            double limit = double.MaxValue)
        {
            if (s1 == null)
            {
                throw new ArgumentNullException(nameof(s1));
            }

            if (s2 == null)
            {
                throw new ArgumentNullException(nameof(s2));
            }

            if (characterSubstitution == null)
            {
                throw new ArgumentNullException(nameof(characterSubstitution));
            }

            if (s1.Equals(s2))
            {
                return 0;
            }

            if (s1.Length == 0)
            {
                double cost = 0;
                foreach (char c in s2)
                {
                    cost += InsertionCost(characterInsDel, c);
                }
                return cost;
            }

            if (s2.Length == 0)
            {
                double cost = 0;
                foreach (char c in s1)
                {
                    cost += DeletionCost(characterInsDel, c);
                }
                return cost;
            }

            // create two work vectors of floating point (i.e. weighted) distances
            // SSNET specific: both vectors live in one buffer rented from the shared pool.
            // Benchmarks showed this to be faster than separate vectors (fewer values
            // live across the cost callbacks in the inner loop), and, unlike the other
            // algorithms, faster than stack-allocating the buffer for short inputs.
            int length = s2.Length + 1;

            double[] rented = ArrayPool<double>.Shared.Rent(length * 2);
            try
            {
                return DistanceCore(s1, s2, characterSubstitution, characterInsDel, limit,
                    rented.AsSpan(0, length * 2));
            }
            finally
            {
                ArrayPool<double>.Shared.Return(rented);
            }
        }

        private static double DistanceCore(string s1, string s2,
            ICharacterSubstitution characterSubstitution,
            ICharacterInsDel characterInsDel,
            double limit,
            Span<double> rows)
        {
            // Offsets into rows of v0 (the previous row) and v1 (the current row)
            int v0 = 0;
            int v1 = s2.Length + 1;

            // initialize v0 (the previous row of distances)
            // this row is A[0][i]: edit distance for an empty s1
            // the distance is the cost of inserting each character of s2
            rows[v0] = 0;
            for (int i = 1; i <= s2.Length; i++)
            {
                rows[v0 + i] = rows[v0 + i - 1] + InsertionCost(characterInsDel, s2[i - 1]);
            }

            for (int i = 0; i < s1.Length; i++)
            {
                char s1i = s1[i];
                double deletionCost = DeletionCost(characterInsDel, s1i);

                // calculate v1 (current row distances) from the previous row v0
                // first element of v1 is A[i+1][0]
                // Edit distance is the cost of deleting characters from s1
                // to match empty t.
                rows[v1] = rows[v0] + deletionCost;

                double minv1 = rows[v1];

                // use formula to fill in the rest of the row
                for (int j = 0; j < s2.Length; j++)
                {
                    char s2j = s2[j];
                    double cost = 0;
                    
                    if (s1i != s2j)
                    {
                        cost = characterSubstitution.Cost(s1i, s2j);
                    }

                    double insertionCost = InsertionCost(characterInsDel, s2j);

                    double distance = Math.Min(
                            rows[v1 + j] + insertionCost, // Cost of insertion
                            Math.Min(
                                    rows[v0 + j + 1] + deletionCost, // Cost of deletion
                                    rows[v0 + j] + cost)); // Cost of substitution

                    rows[v1 + j + 1] = distance;
                    minv1 = Math.Min(minv1, distance);
                }

                if (minv1 >= limit)
                {
                    return limit;
                }

                // copy v1 (current row) to v0 (previous row) for next iteration
                // System.arraycopy(v1, 0, v0, 0, v0.length);
                // Flip references to current and previous row
                // SSNET specific: swap the row offsets
                (v0, v1) = (v1, v0);
            }

            return rows[v0 + s2.Length];
        }

        private static double InsertionCost(ICharacterInsDel characterInsDel, char c)
        {
            return characterInsDel?.InsertionCost(c) ?? 1.0;
        }

        private static double DeletionCost(ICharacterInsDel characterInsDel, char c)
        {
            return characterInsDel?.DeletionCost(c) ?? 1.0;
        }
    }
}
