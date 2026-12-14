using F23.StringSimilarity.Tests.TestUtil;
using Xunit;

namespace F23.StringSimilarity.Tests
{
    public class NGramTest
    {
        [Fact]
        public void TestDistance()
        {
            var s0 = "ABABABAB";
            var s1 = "ABCABCABCABC";
            var s2 = "POIULKJH";

            var ngram = new NGram();

            Assert.True(ngram.Distance(s0, s1) < ngram.Distance(s0, s2));

            Assert.Equal(
                expected: 0.0,
                actual: ngram.Distance("SIJK", "SIJK"),
                precision: 1); // 0.0

            Assert.Equal(
                expected: 0.0,
                actual: ngram.Distance("S", "S"),
                precision: 1); // 0.0

            Assert.Equal(
                expected: 1.0,
                actual: ngram.Distance("", "S"),
                precision: 1); // 0.0

            Assert.Equal(
                expected: 1.0,
                actual: ngram.Distance("", "SIJK"),
                precision: 1); // 0.0

            NullEmptyTests.TestDistance(ngram);
        }

        /// <summary>
        /// When one of the strings is shorter than n, the distance falls back
        /// to a character-by-character comparison.
        /// </summary>
        [Fact]
        public void TestShortStrings()
        {
            var ngram = new NGram(3);

            Assert.Equal(1.0, ngram.Distance("a", "b"));
            Assert.Equal(1.0, ngram.Distance("ab", "cd"));
            Assert.Equal(0.5, ngram.Distance("ab", "ac"));
            // Also cover the "tl < n" side of the condition (s0 is long enough,
            // s1 is not): the fallback only compares the common prefix.
            Assert.Equal(0.0, ngram.Distance("abc", "ab"));
        }
    }
}
