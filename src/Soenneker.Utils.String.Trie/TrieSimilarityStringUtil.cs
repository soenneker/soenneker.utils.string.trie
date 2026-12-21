using System;
using System.Diagnostics.Contracts;

namespace Soenneker.Utils.String.Trie;

/// <summary>
/// Compares strings by the length of their common leading prefix.
/// </summary>
public static class TrieSimilarityStringUtil
{
    /// <summary>
    /// Calculates normalized trie-based string similarity on a zero-to-one scale.
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>A score from 0 to 1.</returns>
    [Pure]
    public static double CalculateSimilarity(string s1, string s2)
    {
        if (ReferenceEquals(s1, s2))
            return 1;

        if (s1.Length != 0 && s2.Length != 0 && s1[0] != s2[0])
            return 0;

        return ComparePrefix(s1, s2);
    }

    private static double ComparePrefix(string s1, string s2)
    {
        int maxLength = Math.Max(s1.Length, s2.Length);
        ReadOnlySpan<char> left = s1;
        ReadOnlySpan<char> right = s2;
        const int block = 64;
        while (left.Length >= block && right.Length >= block && left[..block].SequenceEqual(right[..block]))
        {
            left = left[block..];
            right = right[block..];
        }

        int common = s1.Length - left.Length + left.CommonPrefixLength(right);
        return common == maxLength ? 1 : (double)common / maxLength;
    }

    /// <summary>
    /// Calculates trie-based string similarity as a percentage.
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>A percentage from 0 to 100.</returns>
    [Pure]
    public static double CalculateSimilarityPercentage(string s1, string s2)
    {
        double similarity = CalculateSimilarity(s1, s2);
        double percentageMatch = similarity * 100;

        return percentageMatch;
    }
}
