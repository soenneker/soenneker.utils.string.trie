using Soenneker.Tests.HostedUnit;

using AwesomeAssertions;

namespace Soenneker.Utils.String.Trie.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class TrieSimilarityStringUtilTests : HostedUnitTest
{
    public TrieSimilarityStringUtilTests(Host host) : base(host)
    {
    }

    [Test]
    public void Every_position_is_counted_once_across_vector_boundaries()
    {
        for (int length = 1; length <= 130; length++)
        {
            string first = new string('\0', length);
            char[] chars = first.ToCharArray();
            for (int index = 0; index < length; index++)
            {
                chars[index] = '\u8001';
                string second = new string(chars);
                TrieSimilarityStringUtil.CalculateSimilarity(first, second).Should().Be((double)index / length);
                TrieSimilarityStringUtil.CalculateSimilarity(second + "tail", first).Should().Be((double)index / (length + 4));
                chars[index] = '\0';
            }
        }
    }

    [Test]
    [Arguments(63)]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(128)]
    [Arguments(500)]
    public void Handles_equal_strings_and_mismatches_at_block_boundaries(int length)
    {
        string left = new string('x', length);
        TrieSimilarityStringUtil.CalculateSimilarity(left, new string('x', length)).Should().Be(1);
        TrieSimilarityStringUtil.CalculateSimilarity(left + "a", left + "b").Should().Be((double)length / (length + 1));
        TrieSimilarityStringUtil.CalculateSimilarity(left, left + "b").Should().Be((double)length / (length + 1));
    }

    [Test]
    [Arguments("hello", "hell", 80.0)]
    [Arguments("abc", "abcd", 75.0)]
    [Arguments("abc", "xyz", 0.0)]
    [Arguments("prefix", "pre", 50.0)]
    [Arguments("", "", 100.0)]
    [Arguments("abcdef", "abcxyz", 50.0)]
    [Arguments("i bought me a cat", "i bought me a duck", 77.0)]
    public void CalculateSimilarity_ShouldReturnExpectedResult(string str1, string str2, double expected)
    {
        double actual = TrieSimilarityStringUtil.CalculateSimilarityPercentage(str1, str2);
        actual.Should().BeApproximately(expected, 1);
    }
}

