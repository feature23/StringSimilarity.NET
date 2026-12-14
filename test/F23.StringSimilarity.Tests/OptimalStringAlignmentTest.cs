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
    [SuppressMessage("ReSharper", "ArgumentsStyleOther")]
    public class OptimalStringAlignmentTest
    {
        [InlineData("", "ABCDEF", 6.0)]
        [InlineData("ABCDEF", "", 6.0)]
        [InlineData("", "", 0.0)]
        [InlineData("ABCDEF", "ABCDEF", 0.0)]
        [InlineData("ABDCFE", "ABDCEF", 1.0)]
        [InlineData("BBDCEF", "ABDCEF", 1.0)]
        [InlineData("BDCEF", "ABDCEF", 1.0)]
        [InlineData("ABDCEF", "ADCEF", 1.0)]
        [InlineData("CA", "ABC", 3.0)]
        [InlineData("BAC", "CAB", 2.0)]
        [InlineData("abcde", "awxyz", 4.0)]
        [InlineData("abcde", "vwxyz", 5.0)]
        [Theory]
        public void TestDistance(string s1, string s2, double expected)
        {
            var instance = new OptimalStringAlignment();

            // test string version
            Assert.Equal(
                expected: expected,
                actual: instance.Distance(s1, s2),
                precision: 0 // 0.0
            );
            
            // test char span version
            Assert.Equal(
                expected: expected,
                actual: instance.Distance(s1.AsSpan(), s2.AsSpan()),
                precision: 0 // 0.0
            );
            
            // test byte span version
            Assert.Equal(
                expected: expected,
                actual: instance.Distance<byte>(
                    EncodingUtil.Latin1.GetBytes(s1).AsSpan(),
                    EncodingUtil.Latin1.GetBytes(s2).AsSpan()),
                precision: 0 // 0.0
            );
        }
        
        [InlineData(252)]
        [InlineData(253)]
        [InlineData(254)]
        [InlineData(300)]
        [InlineData(1000)]
        [Theory]
        public void TestDistanceLongInputs(int length)
        {
            // Lengths around and past the stack-allocation threshold, so both
            // stack-allocated and pooled rows are exercised.
            var instance = new OptimalStringAlignment();
            string a = new string('a', length);

            // The same edits as the short cases above, after a long common prefix,
            // so the transposition check reads two rows back late in the input.
            Assert.Equal(1.0, actual: instance.Distance(a + "xy", a + "yx"));
            Assert.Equal(3.0, actual: instance.Distance(a + "CA", a + "ABC"));
            Assert.Equal(1.0, actual: instance.Distance(a, a + "b"));
            Assert.Equal(length, actual: instance.Distance(a, new string('b', length)));

            // Again, to check that reused pooled rows give the same result.
            Assert.Equal(3.0, actual: instance.Distance(a + "CA", a + "ABC"));
        }

        [Fact]
        public void NullEmptyDistanceTest()
        {
            var instance = new OptimalStringAlignment();
            NullEmptyTests.TestDistance(instance);
        }
    }
}
