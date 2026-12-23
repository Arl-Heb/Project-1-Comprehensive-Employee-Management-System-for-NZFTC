using System;
using System.Collections.Generic;
using System.Linq;

namespace NZFTC_EmployeeSystem
{
    /// <summary>Works out how well something fits what was typed in the quick search.</summary>
    public static class SearchMatch
    {
        /// <summary>0 means it doesn't fit. Higher is better.</summary>
        public static int Score(string typed, string title, string otherWords = "")
        {
            var words = Words(typed);
            if (words.Length == 0)
                return 0;

            if (title.StartsWith(typed.Trim(), StringComparison.CurrentCultureIgnoreCase))
                return 4;
            if (EachStartsAWord(words, title))
                return 3;
            if (words.All(w => title.Contains(w, StringComparison.CurrentCultureIgnoreCase)))
                return 2;
            return EachStartsAWord(words, $"{title} {otherWords}") ? 1 : 0;
        }

        /// <summary>The best few. Ones that fit equally well stay in the order they came in.</summary>
        public static List<T> Best<T>(IEnumerable<T> items, Func<T, int> score, int howMany) =>
            items.Select(item => (Item: item, Score: score(item)))
                .Where(found => found.Score > 0)
                .OrderByDescending(found => found.Score)
                .Take(howMany)
                .Select(found => found.Item)
                .ToList();

        private static bool EachStartsAWord(string[] typed, string text)
        {
            var words = Words(text);
            return typed.All(t => words.Any(w => w.StartsWith(t, StringComparison.CurrentCultureIgnoreCase)));
        }

        private static string[] Words(string text) =>
            text.Split(new[] { ' ', ',', '/', '-' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
