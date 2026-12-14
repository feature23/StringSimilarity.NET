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
    public class LongestCommonSubsequenceTest
    {
        [InlineData("AGCAT", "GAC", 4)]
        [InlineData("AGCAT", "AGCT", 1)]
        [Theory]
        public void TestDistance(string s1, string s2, double expected)
        {
            var instance = new LongestCommonSubsequence();

            // LCS = GA or GC => distance = 4 (remove 3 letters and add 1)

            // test string version
            Assert.Equal(expected, actual: instance.Distance(s1, s2));
            
            // test char span version
            Assert.Equal(expected, actual: instance.Distance(s1.AsSpan(), s2.AsSpan()));
            
            // test byte span version
            Assert.Equal(expected, actual: instance.Distance<byte>(
                EncodingUtil.Latin1.GetBytes(s1).AsSpan(), 
                EncodingUtil.Latin1.GetBytes(s2).AsSpan()));
        }
        
        [Fact]
        public void TestLength()
        {
            var instance = new LongestCommonSubsequence();
            // LCS("AGCAT", "GAC") = "GA" or "GC"
            Assert.Equal(2, instance.Length("AGCAT", "GAC"));

            Assert.Throws<ArgumentNullException>(() => instance.Length(null, "GAC"));
            Assert.Throws<ArgumentNullException>(() => instance.Length("AGCAT", null));
        }

        [InlineData(254)]
        [InlineData(255)]
        [InlineData(256)]
        [InlineData(300)]
        [InlineData(1000)]
        [Theory]
        public void TestLongInputs(int length)
        {
            // Lengths around and past the stack-allocation threshold, so both
            // stack-allocated and pooled rows are exercised.
            var instance = new LongestCommonSubsequence();
            string a = new string('a', length);
            string b = new string('b', length);

            // a is a subsequence of a + "b": one insertion
            Assert.Equal(length, instance.Length(a, a + "b"));
            Assert.Equal(1.0, actual: instance.Distance(a, a + "b"));

            // Equal strings leave large values in the rows. Nothing in common
            // must still give 0, so a reused pooled row has to be cleared first.
            Assert.Equal(length, instance.Length(a, a));
            Assert.Equal(0, instance.Length(a, b));
            Assert.Equal(2.0 * length, actual: instance.Distance(a, b));
        }

        [Fact]
        public void NullEmptyDistanceTest()
        {
            var instance = new LongestCommonSubsequence();
            NullEmptyTests.TestDistance(instance);
        }
    }
}
