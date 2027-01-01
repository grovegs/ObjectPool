#if !NET8_0_OR_GREATER
using System.Collections.Generic;

namespace System.Collections.Frozen;

internal static class FrozenDictionary
{
    public static Dictionary<TKey, TValue> ToFrozenDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source) where TKey : notnull
    {
        return ToFrozenDictionary(source, null);
    }

    public static Dictionary<TKey, TValue> ToFrozenDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source, IEqualityComparer<TKey>? comparer) where TKey : notnull
    {
        var dictionary = new Dictionary<TKey, TValue>(comparer);

        foreach (var kvp in source)
        {
            dictionary.Add(kvp.Key, kvp.Value);
        }

        return dictionary;
    }
}
#endif
