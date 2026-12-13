using System.IO;

namespace Luna;

internal static class SchoolTest
{
    internal static int Check(Rime r)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "school_cases.tsv");
        var seen = new Dictionary<string,string[]>();
        int total = 0, first = 0, visible = 0;
        foreach (var row in File.ReadLines(path))
        {
            var cells = row.Split('\t');
            string id = cells[0], code = cells[1], expected = cells[2];
            if (!seen.TryGetValue(code, out var items))
            {
                r.Clear();
                foreach (var key in code)
                    if (!r.Key(key, out var early) || early.Length > 0)
                        throw new Exception("Unexpected commit: " + code);
                if (r.Corrections.Length>0) throw new Exception($"Unexpected underline: {code} {r.Preedit}");
                seen[code] = items = r.Items;
            }
            var rank = Array.IndexOf(items,expected) + 1;
            if (rank==1) first++;
            if (rank>0) visible++;
            total++;
            Console.WriteLine($"{id}\t{code}\t{expected}\t{rank}\t{items.FirstOrDefault()}");
        }
        Console.WriteLine($"# cases={total} first={first} page1={visible} codes={seen.Count}");
        return total>0 && visible==total ? 0 : 1;
    }
}
