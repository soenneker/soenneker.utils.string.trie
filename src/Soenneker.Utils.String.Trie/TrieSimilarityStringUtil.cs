using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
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
        int length = Math.Min(left.Length, right.Length);
        if (!Vector256.IsHardwareAccelerated || (!Vector512.IsHardwareAccelerated && length >= 32))
        {
            while (left.Length >= 64 && right.Length >= 64 && left[..64].SequenceEqual(right[..64]))
            {
                left = left[64..];
                right = right[64..];
            }

            int prefix = s1.Length - left.Length + left.CommonPrefixLength(right);
            return prefix == maxLength ? 1 : (double)prefix / maxLength;
        }

        int common;
        if (length >= 32)
            common = PrefixLength(left, right);
        else if (length >= 8)
        {
            var a = MemoryMarshal.Cast<char, ushort>(left);
            var b = MemoryMarshal.Cast<char, ushort>(right);
            // Align the head and tail masks at their original UTF-16 positions. Overlap is harmless.
            uint difference;
            if (length >= 16)
            {
                uint head = Vector256.Equals(Vector256.Create(a), Vector256.Create(b)).ExtractMostSignificantBits();
                uint tail = Vector256.Equals(Vector256.Create(a[(length - 16)..]), Vector256.Create(b[(length - 16)..])).ExtractMostSignificantBits();
                difference = (head ^ 0xffffu) | ((tail ^ 0xffffu) << (length - 16));
            }
            else
            {
                uint head = Vector128.Equals(Vector128.Create(a), Vector128.Create(b)).ExtractMostSignificantBits();
                uint tail = Vector128.Equals(Vector128.Create(a[(length - 8)..]), Vector128.Create(b[(length - 8)..])).ExtractMostSignificantBits();
                difference = (head ^ 0xffu) | ((tail ^ 0xffu) << (length - 8));
            }

            common = Math.Min(length, BitOperations.TrailingZeroCount(difference));
        }
        else
            common = left.CommonPrefixLength(right);

        return common == maxLength ? 1 : (double)common / maxLength;
    }

    private static int PrefixLength(ReadOnlySpan<char> left, ReadOnlySpan<char> right)
    {
        int limit = Math.Min(left.Length, right.Length);
        ref ushort a = ref MemoryMarshal.GetReference(MemoryMarshal.Cast<char, ushort>(left));
        ref ushort b = ref MemoryMarshal.GetReference(MemoryMarshal.Cast<char, ushort>(right));
        int index = 0;
        for (; index <= limit - 64; index += 64)
        {
            ulong low = Vector512.Equals(Vector512.LoadUnsafe(ref a, (nuint)index),
                Vector512.LoadUnsafe(ref b, (nuint)index)).ExtractMostSignificantBits();
            ulong high = Vector512.Equals(Vector512.LoadUnsafe(ref a, (nuint)(index + 32)),
                Vector512.LoadUnsafe(ref b, (nuint)(index + 32))).ExtractMostSignificantBits();
            ulong differentBits = ~(low | (high << 32));
            if (differentBits != 0)
                return index + BitOperations.TrailingZeroCount(differentBits);
        }

        if (index < limit - 32)
        {
            var first = Vector512.LoadUnsafe(ref a, (nuint)index);
            var second = Vector512.LoadUnsafe(ref b, (nuint)index);
            uint mismatch = ~(uint)Vector512.Equals(first, second).ExtractMostSignificantBits();
            if (mismatch != 0)
                return index + BitOperations.TrailingZeroCount(mismatch);
        }

        if (index == limit)
            return limit;

        // Overlap the last full block to include the remaining characters.
        var endA = Vector512.LoadUnsafe(ref a, (nuint)(limit - 32));
        var endB = Vector512.LoadUnsafe(ref b, (nuint)(limit - 32));
        uint different = ~(uint)Vector512.Equals(endA, endB).ExtractMostSignificantBits();
        return limit - 32 + BitOperations.TrailingZeroCount(different);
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
