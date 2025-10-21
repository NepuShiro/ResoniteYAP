using System.Reflection;
using FrooxEngine;
using FrooxEngine.ProtoFlux;

namespace YAP;

public static class Util
{
    // have to set it here for compilers to be happy and not warn
    internal static Func<string, MatchType, int, IEnumerable<TypeInfo>> AlgorithmDelegate = FindMatchesFzy;

    public enum MatchType
    {
        Components,
        ProtoFlux
    }

    public record struct TypeInfo(Type Type, string NameLower, string Category);

    // library mapping a type of thing to search for to types matching it
    // TODO: this is mapped globally across all worlds, when in the future you'll be able to join worlds
    // without plugin types than what you currently have loaded, so I'll /eventually/ need to make a structure
    // that allows lookup of what types exist in the world when joining a world
    private static readonly Dictionary<MatchType, HashSet<TypeInfo>> Library = new Dictionary<MatchType, HashSet<TypeInfo>>();

    public static void InitLibrary()
    {
        DateTime t0 = DateTime.UtcNow;

        ILookup<bool, TypeInfo> comps;
        {
            List<TypeInfo> list = new List<TypeInfo>();

            foreach (AssemblyTypeRegistry atr in GlobalTypeRegistry.CoreAssemblies)
            {
                foreach (Type t in atr.Types)
                {
                    if (!t.IsSubclassOf(typeof(Component)) || t.IsAbstract)
                        continue;

                    CategoryAttribute? categoryAttr = t.GetCustomAttribute<CategoryAttribute>(inherit: true);
                    string category = categoryAttr?.Paths.FirstOrDefault() ?? "Uncategorized";

                    list.Add(new TypeInfo
                    {
                        Type = t,
                        NameLower = t.Name.ToLowerInvariant(),
                        Category = category
                    });
                }
            }

            comps = list.ToLookup(x => x.Type.IsSubclassOf(typeof(ProtoFluxNode)));
        }
        Library[MatchType.Components] = new HashSet<TypeInfo>(comps[false]);
        // n.b.: binding version of nodes, not protoflux types. but this is what the browser uses anyway
        Library[MatchType.ProtoFlux] = new HashSet<TypeInfo>(comps[true]);
        Plugin.Log.LogDebug($"Time to enumerate types: {(DateTime.UtcNow - t0).TotalMilliseconds}ms");
    }

    public static Type? ParseGenericReal(Type type, string generic, World world)
    {
        string genericString = type.FullName![..type.FullName!.IndexOf('`')] + generic;
        Type parsedType = world.Types.ParseNiceType(genericString, allowAmbigious: true);
        if (parsedType == null || !parsedType.IsConstructedGenericType)
        {
            return null;
        }

        // check if it's a Real Real Generic Type
        PropertyInfo? property = parsedType.GetProperty("IsValidGenericType", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
        if (property != null && !(bool)property.GetValue(null)!)
        {
            return null;
        }

        return parsedType;
    }

    // same algo as cherrypick
    public static float StringScoreCherry(string s, string[] q)
    {
        float score = 0;
        for (int i = 0; i < q.Length; i++)
        {
            if (!s.Contains(q[i], StringComparison.Ordinal))
            {
                return 0;
            }

            score += q[i].Length / (s.Length + i + 1f);
        }

        return score;
    }

    // find all matches of the query across the match type
    public static IEnumerable<TypeInfo> FindMatchesCherryPick(string query, MatchType matchType, int limit)
    {
        string[] queryArray = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        List<(TypeInfo Type, float Score)> scored = new List<(TypeInfo, float)>();

        foreach (TypeInfo typeInfo in Library[matchType])
        {
            float score = StringScoreCherry(typeInfo.Type.Name, queryArray);
            if (score > 0)
            {
                scored.Add((typeInfo, score));
            }
        }

        return scored
               .OrderByDescending(s => s.Score)
               .Take(limit)
               .Select(s => s.Type);
    }

    public static IEnumerable<TypeInfo> FindMatchesFzy(string query, MatchType matchType, int limit)
    {
        string queryLower = query.ToLowerInvariant();

        List<(TypeInfo Type, float Score)> scored = new List<(TypeInfo, float)>();

        foreach (TypeInfo typeInfo in Library[matchType])
        {
            if (!FzyMatcher.HasMatch(typeInfo.NameLower, queryLower)) continue;

            float score = FzyMatcher.Score(typeInfo.Type.Name, typeInfo.NameLower, query, queryLower);
            if (score > 0)
            {
                scored.Add((typeInfo, score));
            }
        }

        return scored
               .OrderByDescending(s => s.Score)
               .Take(limit)
               .Select(s => s.Type);
    }
}