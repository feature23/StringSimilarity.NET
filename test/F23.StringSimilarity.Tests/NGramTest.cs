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

        [InlineData(253)]
        [InlineData(254)]
        [InlineData(255)]
        [InlineData(300)]
        [InlineData(1000)]
        [Theory]
        public void TestDistanceLongInputs(int length)
        {
            // Lengths around and past the stack-allocation threshold, so both
            // stack-allocated and pooled work buffers are exercised.
            var ngram = new NGram();
            string a = new string('a', length);

            // One inserted character costs 1, normalized by the longer length.
            double expected = 1.0 / (length + 1);

            Assert.Equal(expected, actual: ngram.Distance(a, a + "b"), precision: 6);
            Assert.Equal(expected, actual: ngram.Distance(a + "b", a), precision: 6);

            // Again, to check that reused pooled buffers give the same result.
            Assert.Equal(expected, actual: ngram.Distance(a, a + "b"), precision: 6);
        }
    }
}
