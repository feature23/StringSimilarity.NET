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
using System.Diagnostics.CodeAnalysis;
using F23.StringSimilarity.Tests.TestUtil;
using Xunit;

namespace F23.StringSimilarity.Tests
{
    [SuppressMessage("ReSharper", "ArgumentsStyleLiteral")]
    [SuppressMessage("ReSharper", "ArgumentsStyleNamedExpression")]
    public class JaccardTest
    {
        [Fact]
        public void TestSimilarity()
        {
            var instance = new Jaccard(k: 2);

            // AB BC CD DE DF
            // 1  1  1  1  0
            // 1  1  1  0  1
            // => 3 / 5 = 0.6
            var result = instance.Similarity("ABCDE", "ABCDF");

            Assert.Equal(expected: 0.6, actual: result);

            NullEmptyTests.TestSimilarity(instance);
        }

        [Fact]
        public void TestDistance()
        {
            var instance = new Jaccard(k: 2);

            var result = instance.Distance("ABCDE", "ABCDF");

            Assert.Equal(expected: 0.4, actual: result);

            NullEmptyTests.TestDistance(instance);
        }

        /// <summary>
        /// If both strings are smaller than k, there are no shingles.
        /// </summary>
        [Fact]
        public void TestSmallStrings()
        {
            var instance = new Jaccard(k: 3);

            Assert.Equal(expected: 0.0, actual: instance.Similarity("AB", "CD"));
            Assert.Equal(expected: 1.0, actual: instance.Distance("AB", "CD"));
            Assert.Equal(expected: 0.0, actual: instance.Similarity("", "AB"));
            Assert.Equal(expected: 0.0, actual: instance.Similarity("AB", "ABCE"));
            Assert.Equal(expected: 1.0, actual: instance.Similarity("AB", "AB"));
        }

        /// <summary>
        /// Default constructor (shingle size 3).
        /// </summary>
        [Fact]
        public void TestDefaultK()
        {
            var instance = new Jaccard();
            // ABCD: {ABC, BCD}; ABCE: {ABC, BCE}
            // => |intersection| / |union| = 1 / 3
            Assert.Equal(expected: 1.0 / 3.0, actual: instance.Similarity("ABCD", "ABCE"), precision: 5);
        }

        /// <summary>
        /// The shingle size must be positive.
        /// </summary>
        [Fact]
        public void TestInvalidK()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Jaccard(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Jaccard(-1));
        }

        /// <summary>
        /// StringSimilarity.NET specific. Ensures that GetProfile is public.
        /// </summary>
        /// <remarks>
        /// https://github.com/feature23/StringSimilarity.NET/issues/21
        /// </remarks>
        [Fact]
        public void GetProfile_IsPublic()
        {
            var jaccard = new Jaccard(k: 2);
            var profile = jaccard.GetProfile("test string");

            Assert.NotNull(profile);
        }
    }
}
