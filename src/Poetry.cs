namespace Luna;

internal static class Poetry
{
    static readonly Dictionary<string,string> couplets = LoadCouplets();

    static Dictionary<string,string> LoadCouplets()
    {
        var data = new Dictionary<string,string>();
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "data", "couplets.tsv");
        foreach (string line in System.IO.File.ReadLines(path))
        {
            var parts = line.Split('\t');
            if (parts.Length == 2) data[parts[0]] = parts[1];
        }
        return data;
    }

    public static string Verse(string text)
    {
        var comma = text.EndsWith('，') || text.EndsWith(',');
        if (comma) text = text[..^1];
        for (int len = Math.Min(20, text.Length); len >= 4; --len)
            if (couplets.TryGetValue(text[^len..], out var line)) return (comma ? "" : "，") + line;
        return "";
    }
}
