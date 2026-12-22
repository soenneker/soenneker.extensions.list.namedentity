using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Threading;
using Soenneker.Entities.Named.Abstract;

namespace Soenneker.Extensions.List.NamedEntity;

/// <summary>
/// A collection of helpful <see cref="List{T}"/> extension methods for working with <see cref="INamedEntity"/> lists.
/// </summary>
public static class ListNamedEntityExtension
{
    /// <summary>
    /// Converts a list of <see cref="INamedEntity"/> objects to a list of <c>IdNamePair</c> objects.
    /// </summary>
    /// <param name="values">The list of <see cref="INamedEntity"/> objects to convert.</param>
    /// <returns>
    /// A list of <c>IdNamePair</c> objects with the <c>Id</c> and <c>Name</c> copied from each entity.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static List<Dtos.IdNamePair.IdNamePair> ToIdNamePairs(this List<INamedEntity> values)
    {
        if (values is null)
            throw new ArgumentNullException(nameof(values));

        int count = values.Count;
        var result = new List<Dtos.IdNamePair.IdNamePair>(count);

        for (int i = 0; i < count; i++)
        {
            var e = values[i];

            result.Add(new Dtos.IdNamePair.IdNamePair
            {
                Id = e.Id,
                Name = e.Name
            });
        }

        return result;
    }

    /// <summary>
    /// Converts a list of <see cref="INamedEntity"/> objects to a list of unique <c>IdNamePair</c> objects.
    /// Only the first occurrence of each <c>Id</c> is included.
    /// </summary>
    /// <param name="values">The list of <see cref="INamedEntity"/> objects to convert.</param>
    /// <returns>
    /// A list of unique <c>IdNamePair</c> objects based on distinct <c>Id</c> values.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static List<Dtos.IdNamePair.IdNamePair> ToUniqueIdNamePairs(this List<INamedEntity> values)
    {
        if (values is null)
            throw new ArgumentNullException(nameof(values));

        int count = values.Count;

        // Ordinal comparison is correct + fastest for identifiers
        if (count <= 1)
            return values.ToIdNamePairs();

        // Promote to a set only when the output has enough distinct IDs to justify it.
        const int linearLimit = 4;
        var result = new List<Dtos.IdNamePair.IdNamePair>(count <= 32 ? count : linearLimit);

        for (int i = 0; i < count; i++)
        {
            INamedEntity entity = values[i];
            string id = entity.Id;
            if (ContainsId(result, id))
                continue;

            if (result.Count == linearLimit && count > 8)
                result.EnsureCapacity(count - i + result.Count);
            result.Add(new Dtos.IdNamePair.IdNamePair { Id = id, Name = entity.Name });
            if (result.Count > linearLimit && count > 8 && i + 1 < count)
            {
                AppendRemaining(values, i + 1, count, result);
                break;
            }
        }

        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void AppendRemaining(List<INamedEntity> values, int start, int count, List<Dtos.IdNamePair.IdNamePair> result)
    {
        int capacity = count - start + result.Count;
        HashSet<string> seen = RentIds(capacity, out int slot);
        try
        {
            foreach (var pair in result)
                seen.Add(pair.Id);
            for (int i = start; i < count; i++)
            {
                INamedEntity entity = values[i];
                string id = entity.Id;
                if (seen.Add(id))
                    result.Add(new Dtos.IdNamePair.IdNamePair { Id = id, Name = entity.Name });
            }
        }
        finally
        {
            ReturnIds(seen, slot);
        }
    }

    // Keep at most one cleared set per size range. A nested or concurrent call owns a separate set.
    private static readonly HashSet<string>?[] _idSets = new HashSet<string>?[5];

    private static HashSet<string> RentIds(int capacity, out int slot)
    {
        slot = capacity switch { <= 32 => 0, <= 128 => 1, <= 512 => 2, <= 2048 => 3, <= 8192 => 4, _ => -1 };
        if (slot < 0 || Interlocked.Exchange(ref _idSets[slot], null) is not { } ids)
            return new HashSet<string>(capacity, StringComparer.Ordinal);

        ids.EnsureCapacity(capacity);
        return ids;
    }

    private static void ReturnIds(HashSet<string> ids, int slot)
    {
        if (slot < 0) return;
        ids.Clear();
        Interlocked.CompareExchange(ref _idSets[slot], ids, null);
    }

    private static bool ContainsId(List<Dtos.IdNamePair.IdNamePair> pairs, string id)
    {
        for (int i = 0; i < pairs.Count; i++)
        {
            if (pairs[i].Id == id)
                return true;
        }

        return false;
    }
}
