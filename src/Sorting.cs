using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// The game runs with System.Globalization.Invariant, so every string comparison is ordinal: "Âmbar Akrasan" and
/// "Ônix Yotapiano" came after "Xukantar" in the resource lists (2026-12-19). Resource.NameComparer now compares the
/// names with the accents taken off (Â -> A, Ç -> C), case ignored; the original names break ties. A table of our own,
/// since string normalization is not reliable in invariant mode.
/// </summary>
internal static class Sorting
{
    private const string Accented = "ÁÀÂÃÄÉÈÊËÍÌÎÏÓÒÔÕÖÚÙÛÜÇÑáàâãäéèêëíìîïóòôõöúùûüçñ";
    private const string Plain = "AAAAAEEEEIIIIOOOOOUUUUCNaaaaaeeeeiiiiooooouuuucn";

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(Resource.NameComparer), nameof(Resource.NameComparer.Compare), new[] { typeof(Resource), typeof(Resource) }),
            prefix: new HarmonyMethod(typeof(Sorting), nameof(ComparePrefix)));
    }

    private static bool ComparePrefix(Resource x, Resource y, ref int __result)
    {
        __result = CompareNames(x?.Name, y?.Name);
        return false;
    }

    public static int CompareNames(string a, string b)
    {
        if (a == null || b == null)
        {
            return a == null ? (b == null ? 0 : -1) : 1;
        }
        int c = string.Compare(Plainify(a), Plainify(b), StringComparison.OrdinalIgnoreCase);
        return c != 0 ? c : string.CompareOrdinal(a, b);
    }

    private static string Plainify(string s)
    {
        char[] chars = null;
        for (int i = 0; i < s.Length; i++)
        {
            int k = Accented.IndexOf(s[i]);
            if (k >= 0)
            {
                chars ??= s.ToCharArray();
                chars[i] = Plain[k];
            }
        }
        return chars == null ? s : new string(chars);
    }
}
