using System.Text.RegularExpressions;

/// <summary>
/// Picks the right particle after a word: write "A(B)" in a line and it becomes A after a final consonant,
/// B after a vowel. 은(는) 이(가) 을(를) 과(와) 이었다(였다) 이야(야) 으로(로) — either order works.
/// e.g. "나은(는)" → "나는", "교수님은(는)" → "교수님은", "공포탄이었다(였다)" → "공포탄이었다".
/// </summary>
public static class KoreanJosa
{
    private static readonly string[][] Pairs =
    {
        new[] { "은", "는" }, new[] { "이", "가" }, new[] { "을", "를" }, new[] { "과", "와" },
        new[] { "이었다", "였다" }, new[] { "이야", "야" }, new[] { "으로", "로" },
    };

    private static readonly Regex Pattern = new Regex(@"(?<=[가-힣A-Za-z0-9])(이었다|이야|으로|은|는|이|가|을|를|과|와|였다|야|로)\((이었다|이야|으로|은|는|이|가|을|를|과|와|였다|야|로)\)");

    public static string Apply(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('(') < 0)
            return text;
        return Pattern.Replace(text, m =>
        {
            string a = m.Groups[1].Value, b = m.Groups[2].Value;
            foreach (var pair in Pairs)
            {
                if ((a == pair[0] && b == pair[1]) || (a == pair[1] && b == pair[0]))
                {
                    char last = text[m.Index - 1];
                    return Pick(last, pair[0], pair[1]);
                }
            }
            return m.Value;
        });
    }

    private static string Pick(char last, string consonantForm, string vowelForm)
    {
        if (last < '가' || last > '힣')
            return vowelForm;
        int final = (last - '가') % 28;
        if (final == 0)
            return vowelForm;
        if (consonantForm == "으로" && final == 8) // ㄹ: 로
            return vowelForm;
        return consonantForm;
    }
}
