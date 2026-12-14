using System;
using F23.StringSimilarity.Experimental;
using Xunit;

namespace F23.StringSimilarity.Tests.Experimental
{
    public class Sift4Test
    {
        [Fact]
        public void TestDistance()
        {
            string s1 = "This is the first string";
            string s2 = "And this is another string";

            var sift4 = new Sift4
            {
                MaxOffset = 5
            };
            
            double result = sift4.Distance(s1, s2);

            Assert.Equal(
                expected: 11.0, 
                actual: result, 
                precision: 1); // 0.0

            sift4.MaxOffset = 10;

            result = sift4.Distance(
                "Lorem ipsum dolor sit amet, consectetur adipiscing elit.",
                "Amet Lorm ispum dolor sit amet, consetetur adixxxpiscing elit.");

            Assert.Equal(
                expected: 12.0,
                actual: result,
                precision: 1); // 0.0
        }

        /// <summary>
        /// Unlike most other distances, Sift4 accepts null and empty strings
        /// and returns the length of the other string.
        /// </summary>
        [Fact]
        public void TestNullAndEmpty()
        {
            var sift4 = new Sift4();
            Assert.Equal(0, sift4.Distance(null, null));
            Assert.Equal(0, sift4.Distance("", ""));
            Assert.Equal(3, sift4.Distance(null, "foo"));
            Assert.Equal(3, sift4.Distance("foo", null));
            Assert.Equal(3, sift4.Distance("", "foo"));
            Assert.Equal(3, sift4.Distance("foo", ""));
        }

        /// <summary>
        /// A transposition costs 1 (not 2 as two separate edits would).
        /// </summary>
        [Theory]
        [InlineData("ab", "ba", 1)]
        [InlineData("abc", "acb", 1)]
        public void TestTranspositions(string s1, string s2, double expected)
        {
            Assert.Equal(expected, new Sift4().Distance(s1, s2));
        }

        /// <summary>
        /// Reference values from the Sift4 test suite.
        /// </summary>
        [Theory]
        [InlineData("abcd", "abc", 1)]
        [InlineData("1321", "1212", 1)]
        [InlineData("1213", "1132", 1)]
        [InlineData("121212", "123123", 2)]
        [InlineData("MyString", "My $tring", 2)]
        public void TestReferenceVectors(string s1, string s2, double expected)
        {
            Assert.Equal(expected, new Sift4().Distance(s1, s2));
        }

        /// <summary>
        /// Strings of different lengths, in both directions.
        /// </summary>
        [Theory]
        [InlineData("abc", "abcd", 1)]
        [InlineData("ab", "abcd", 2)]
        [InlineData("abcd", "ab", 2)]
        [InlineData("a", "abcde", 4)]
        [InlineData("abcde", "a", 4)]
        [InlineData("ab", "abcde", 3)]
        [InlineData("abcde", "ab", 3)]
        [InlineData("abc", "abcde", 2)]
        [InlineData("abcde", "abc", 2)]
        [InlineData("abx", "abc", 1)]
        [InlineData("abc", "abx", 1)]
        // When s1 is longer and the mismatched character has a follower,
        // the forward search in s2 can hit the end of s2 before a match.
        [InlineData("abcd", "abx", 2)]
        [InlineData("abx", "abcd", 2)]
        public void TestAsymmetricLengths(string s1, string s2, double expected)
        {
            Assert.Equal(expected, new Sift4().Distance(s1, s2));
        }
    }
}
