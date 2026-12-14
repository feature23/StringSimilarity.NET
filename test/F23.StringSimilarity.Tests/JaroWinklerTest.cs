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
using System.Linq;
using F23.StringSimilarity.Tests.TestUtil;
using Xunit;

namespace F23.StringSimilarity.Tests
{
    [SuppressMessage("ReSharper", "ArgumentsStyleLiteral")]
    [SuppressMessage("ReSharper", "ArgumentsStyleNamedExpression")]
    [SuppressMessage("ReSharper", "ArgumentsStyleOther")]
    public class JaroWinklerTest
    {
        [InlineData("My string", "My tsring", 0.974074)]
        [InlineData("My string", "My ntrisg", 0.896296)]
        [Theory]
        public void TestSimilarity(string s1, string s2, double expected)
        {
            var instance = new JaroWinkler();

            // test string version
            Assert.Equal(
                expected,
                actual: instance.Similarity(s1, s2),
                precision: 6 // 0.000001
            );
            
            // test char span version
            Assert.Equal(
                expected,
                actual: instance.Similarity(s1.AsSpan(), s2.AsSpan()),
                precision: 6 // 0.000001
            );
            
            // test byte span version
            Assert.Equal(
                expected,
                actual: instance.Similarity<byte>(
                    EncodingUtil.Latin1.GetBytes(s1).AsSpan(),
                    EncodingUtil.Latin1.GetBytes(s2).AsSpan()),
                precision: 6 // 0.000001
            );
        }

        [InlineData(100)]
        [InlineData(120)]
        [InlineData(130)]
        [InlineData(300)]
        [InlineData(1000)]
        [Theory]
        public void TestSimilarityLongInputs(int length)
        {
            // Combined lengths around and past the stack-allocation threshold, so
            // both stack-allocated and pooled match flags are exercised.
            var instance = new JaroWinkler();

            // s2 is s1 with the adjacent pair at the midpoint swapped: every element
            // matches, there is one transposition, and the common prefix is length / 2.
            string s1 = string.Concat(Enumerable.Repeat("abcdefghij", length / 10));
            char[] chars = s1.ToCharArray();
            int mid = length / 2;
            (chars[mid], chars[mid + 1]) = (chars[mid + 1], chars[mid]);
            string s2 = new string(chars);

            double jaro = (1.0 + 1.0 + (length - 1.0) / length) / 3;
            // The prefix bonus is min(0.1, 1 / length) * prefix * (1 - jaro) = (1 - jaro) / 2.
            double expected = jaro + (1 - jaro) / 2;

            Assert.Equal(expected, actual: instance.Similarity(s1, s2), precision: 6);
            Assert.Equal(expected, actual: instance.Similarity(s2, s1), precision: 6);

            // Again, to check that reused pooled match flags are cleared.
            Assert.Equal(expected, actual: instance.Similarity(s1, s2), precision: 6);
        }

        [Fact]
        public void NullEmptyDistanceTest()
        {
            var instance = new JaroWinkler();
            NullEmptyTests.TestDistance(instance);

            // TODO: regular (non-null/empty) distance tests
        }
        
        [Fact]
        public void NullEmptySimilarityTest()
        {
            var instance = new JaroWinkler();
            NullEmptyTests.TestSimilarity(instance);
        }
    }
}
