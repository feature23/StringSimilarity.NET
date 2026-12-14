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
using System.Linq;
using System.Diagnostics.CodeAnalysis;
using F23.StringSimilarity.Tests.TestUtil;
using Xunit;

namespace F23.StringSimilarity.Tests
{
    [SuppressMessage("ReSharper", "ArgumentsStyleLiteral")]
    [SuppressMessage("ReSharper", "ArgumentsStyleNamedExpression")]
    [SuppressMessage("ReSharper", "ArgumentsStyleOther")]
    public class LevenshteinTest
    {
        [InlineData("My string", "My tring", 1.0)]
        [InlineData("My string", "M string2", 2.0)]
        [InlineData("My string", "My $tring", 1.0)]
        [Theory]
        public void TestDistance(string s1, string s2, double expected)
        {
            var instance = new Levenshtein();

            // test string version
            Assert.Equal(expected, actual: instance.Distance(s1, s2));
            
            // test char span version
            Assert.Equal(expected, actual: instance.Distance(s1.AsSpan(), s2.AsSpan()));
            
            // test byte span version
            Assert.Equal(expected, actual: instance.Distance<byte>(
                EncodingUtil.Latin1.GetBytes(s1).AsSpan(), 
                EncodingUtil.Latin1.GetBytes(s2).AsSpan()));
        }

        [InlineData("My string", "M string2", 4, 2.0)]
        [InlineData("My string", "M string2", 2, 2.0)]
        [InlineData("My string", "M string2", 1, 1.0)]
        [Theory]
        public void TestDistanceWithLimits(string s1, string s2, int limit, double expected)
        {
            var instance = new Levenshtein();
            
            // test string version
            Assert.Equal(expected, actual: instance.Distance(s1, s2, limit));
            
            // test char span version
            Assert.Equal(expected, actual: instance.Distance(s1.AsSpan(), s2.AsSpan(), limit));
            
            // test byte span version
            Assert.Equal(expected, actual: instance.Distance<byte>(
                EncodingUtil.Latin1.GetBytes(s1).AsSpan(), 
                EncodingUtil.Latin1.GetBytes(s2).AsSpan(), 
                limit));
        }
        
        [InlineData(254)]
        [InlineData(255)]
        [InlineData(256)]
        [InlineData(300)]
        [InlineData(1000)]
        [Theory]
        public void TestDistanceLongInputs(int length)
        {
            // Lengths around and past the stack-allocation threshold, so both
            // stack-allocated and pooled work buffers are exercised.
            var instance = new Levenshtein();
            string a = new string('a', length);
            string b = new string('b', length);

            Assert.Equal(1.0, actual: instance.Distance(a, a + "b"));
            Assert.Equal(length, actual: instance.Distance(a, b));
            Assert.Equal(10.0, actual: instance.Distance(a, b, 10));

            // Again, to check that reused pooled buffers give the same result.
            Assert.Equal(1.0, actual: instance.Distance(a, a + "b"));
        }

        [Fact]
        public void NullEmptyDistanceTest()
        {
            var instance = new Levenshtein();
            NullEmptyTests.TestDistance(instance);
        }

#if NET
        /// <summary>
        /// StringSimilarity.NET specific. Strings are compared by UTF-16 code unit,
        /// so a character outside the BMP (a surrogate pair) counts as two edits.
        /// Comparing sequences of <see cref="System.Text.Rune"/> counts it as one.
        /// Mirrors the "Unicode representation" section of the README.
        /// </summary>
        [Fact]
        public void TestSurrogatePairsAndRunes()
        {
            var l = new Levenshtein();

            string s1 = "I \u2764 cats";       // ❤ (U+2764) is a single UTF-16 code unit
            string s2 = "I \U0001F600 cats";   // 😀 (U+1F600) is a surrogate pair

            Assert.Equal(2.0, l.Distance(s1, s2));

            var r1 = s1.EnumerateRunes().ToArray();
            var r2 = s2.EnumerateRunes().ToArray();

            Assert.Equal(1.0, l.Distance<System.Text.Rune>(r1, r2));
        }
#endif
    }
}
