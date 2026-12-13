using System.Text.RegularExpressions;

namespace Luna;

// Offsets refer to the unmodified preedit, in WPF UTF-16 units. A space and
// its displayed apostrophe use one unit each.
internal readonly record struct Correction(int Start, string Typed, string Reading)
{
    public int End => Start + Typed.Length;
    static readonly Regex Syllables = new("[a-zü]+", RegexOptions.CultureInvariant);

    static string Normalize(string s)
    {
        s = s.Replace('ü','v');
        if (s.Length > 1 && s[1]=='v' && "jqxy".Contains(s[0])) s = s[0] + "u" + s[2..];
        if (s is "nve" or "lve") s = s[0] + "ue";
        if (s.EndsWith("uen",StringComparison.Ordinal)) return s[..^3] + "un";
        if (s.EndsWith("uei",StringComparison.Ordinal)) return s[..^3] + "ui";
        if (s.EndsWith("iou",StringComparison.Ordinal)) return s[..^3] + "iu";
        return s;
    }

    public static Correction[] Find(string preedit, string? hint)
    {
        if (string.IsNullOrEmpty(hint) || preedit.Length < 3) return [];
        var words = Syllables.Matches(preedit);
        var sounds = Syllables.Matches(hint);
        List<Correction> result = new();
        // A candidate can cover just the first few syllables or predict more.
        // Never mark the remaining text or a prefix used for abbreviation.
        for (int i=0; i<Math.Min(words.Count,sounds.Count); i++)
        {
            var word = words[i];
            var typed = Normalize(word.Value);
            var sound = Normalize(sounds[i].Value);
            if (typed.Length < 3 || sound.StartsWith(typed,StringComparison.Ordinal)) continue;
            // An editing cursor can join multiple syllables into an unsegmented
            // suffix. Do not guess a correction when alignment has broken.
            bool repeatedEnd = typed.Length == sound.Length+1 && typed[^1] == typed[^2];
            if (Math.Abs(typed.Length-sound.Length)>1 ||
                (!repeatedEnd && typed.StartsWith(sound,StringComparison.Ordinal)))
                break;
            result.Add(new Correction(word.Index,word.Value,sounds[i].Value));
        }
        return result.ToArray();
    }
}
