using System.Collections.Generic;
using System.Text;

namespace Survive.Cutscenes
{
    // Produces visual lines for TMP with isRightToLeftText and wrapping disabled.
    public static class PersianTextShaper
    {
        // Isolated, final, initial, medial. Right-joining letters have no last two forms.
        private static readonly Dictionary<char, string> Forms = new Dictionary<char, string>
        {
            ['پ'] = "ﭖﭗﭘﭙ", ['چ'] = "ﭺﭻﭼﭽ", ['ژ'] = "ﮊﮋ", ['ک'] = "ﮎﮏﮐﮑ",
            ['گ'] = "ﮒﮓﮔﮕ", ['ۀ'] = "ﮤﮥ", ['ى'] = "ﻯﻰ", ['ی'] = "ﯼﯽﯾﯿ",
            ['ء'] = "ﺀ", ['آ'] = "ﺁﺂ", ['أ'] = "ﺃﺄ", ['ؤ'] = "ﺅﺆ",
            ['إ'] = "ﺇﺈ", ['ئ'] = "ﺉﺊﺋﺌ", ['ا'] = "ﺍﺎ", ['ب'] = "ﺏﺐﺑﺒ",
            ['ة'] = "ﺓﺔ", ['ت'] = "ﺕﺖﺗﺘ", ['ث'] = "ﺙﺚﺛﺜ", ['ج'] = "ﺝﺞﺟﺠ",
            ['ح'] = "ﺡﺢﺣﺤ", ['خ'] = "ﺥﺦﺧﺨ", ['د'] = "ﺩﺪ", ['ذ'] = "ﺫﺬ",
            ['ر'] = "ﺭﺮ", ['ز'] = "ﺯﺰ", ['س'] = "ﺱﺲﺳﺴ", ['ش'] = "ﺵﺶﺷﺸ",
            ['ص'] = "ﺹﺺﺻﺼ", ['ض'] = "ﺽﺾﺿﻀ", ['ط'] = "ﻁﻂﻃﻄ", ['ظ'] = "ﻅﻆﻇﻈ",
            ['ع'] = "ﻉﻊﻋﻌ", ['غ'] = "ﻍﻎﻏﻐ", ['ف'] = "ﻑﻒﻓﻔ", ['ق'] = "ﻕﻖﻗﻘ",
            ['ك'] = "ﻙﻚﻛﻜ", ['ل'] = "ﻝﻞﻟﻠ", ['م'] = "ﻡﻢﻣﻤ", ['ن'] = "ﻥﻦﻧﻨ",
            ['ه'] = "ﻩﻪﻫﻬ", ['و'] = "ﻭﻮ", ['ي'] = "ﻱﻲﻳﻴ", ['ﻻ'] = "ﻻﻼ",
            ['ﻵ'] = "ﻵﻶ", ['ﻷ'] = "ﻷﻸ", ['ﻹ'] = "ﻹﻺ",
        };

        public static string Shape(string logical)
        {
            if (string.IsNullOrEmpty(logical)) return string.Empty;

            string text = logical.Replace("\r\n", "\n").Replace("لا", "ﻻ").Replace("لآ", "ﻵ")
                .Replace("لأ", "ﻷ").Replace("لإ", "ﻹ");
            var result = new StringBuilder(text.Length);
            int start = 0;
            for (int end = 0; end <= text.Length; end++)
            {
                if (end < text.Length && text[end] != '\n') continue;
                if (start > 0) result.Append('\n');
                AppendVisualLine(text, start, end, result);
                start = end + 1;
            }
            return result.ToString();
        }

        private static void AppendVisualLine(string text, int start, int end, StringBuilder result)
        {
            for (int i = end - 1; i >= start; i--)
            {
                char c = text[i];
                // Keep ZWNJ in the input for neighbour checks but emit no glyph.
                if (c == '\u200C') continue;

                if (char.IsDigit(c))
                {
                    int last = i;
                    while (i > start)
                    {
                        char previous = text[i - 1];
                        if (char.IsDigit(previous)) i--;
                        else if ((previous == ':' || previous == '.' || previous == '٫') &&
                                 i >= start + 2 && char.IsDigit(text[i - 2])) i -= 2;
                        else break;
                    }
                    result.Append(text, i, last - i + 1);
                    continue;
                }

                if (!Forms.TryGetValue(c, out string forms))
                {
                    result.Append(c);
                    continue;
                }

                bool before = forms.Length >= 2 && i > start &&
                    Forms.TryGetValue(text[i - 1], out string left) && left.Length == 4;
                bool after = forms.Length == 4 && i + 1 < end &&
                    Forms.TryGetValue(text[i + 1], out string right) && right.Length >= 2;
                result.Append(forms[(before ? 1 : 0) + (after ? 2 : 0)]);
            }
        }
    }
}
