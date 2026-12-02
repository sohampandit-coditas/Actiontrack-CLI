using System.Security.Cryptography;
using System.Text;

namespace ActionTrack.Core.Items;

/// <summary>Short, stable ids derived from item keys (REQ-STO-2).</summary>
public static class ItemId
{
    private const string Prefix = "AT-";
    private const int FirstLength = 6;
    private const int LengthStep = 2;

    /// <summary>
    /// One id per key: "AT-" plus 6 hex characters. Keys whose ids collide all get longer ids,
    /// so an id can lengthen if a colliding item first appears later.
    /// </summary>
    public static Dictionary<string, string> AssignUnique(IReadOnlyCollection<string> keys, Func<string, string>? fullHashHex = null)
    {
        Func<string, string> hash = fullHashHex ?? Sha256Hex;
        List<string> pending = keys.Distinct(StringComparer.Ordinal).ToList();
        Dictionary<string, string> assigned = new(StringComparer.Ordinal);

        for (int length = FirstLength; pending.Count > 0; length += LengthStep)
        {
            ILookup<string, string> byId = pending.ToLookup(key => IdOf(hash(key), length));
            foreach (IGrouping<string, string> group in byId.Where(group => group.Count() == 1))
            {
                assigned[group.Single()] = group.Key;
            }

            pending = byId.Where(group => group.Count() > 1).SelectMany(group => group).ToList();
            if (pending.Count > 0 && length >= hash(pending[0]).Length)
            {
                throw new InvalidOperationException($"Item keys collide in full: {string.Join(" / ", pending)}");
            }
        }

        return assigned;
    }

    private static string IdOf(string fullHashHex, int length) => Prefix + fullHashHex[..Math.Min(length, fullHashHex.Length)];

    private static string Sha256Hex(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
}
