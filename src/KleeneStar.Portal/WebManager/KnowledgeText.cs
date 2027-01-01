using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace KleeneStar.Portal.WebManager
{
    /// <summary>
    /// The words the knowledge base is searched by.
    /// </summary>
    /// <remarks>
    /// Customers describe a problem in whole sentences and inflect the words differently than the
    /// article does. Words are therefore compared in lower case and without accents, the common
    /// endings of German and English are left out, and words every sentence has do not count.
    /// </remarks>
    internal static class KnowledgeText
    {
        /// <summary>
        /// The shortest word a description is searched by.
        /// </summary>
        private const int MinWordLength = 3;

        /// <summary>
        /// The number of words of a description that are looked at; the problem is named early.
        /// </summary>
        private const int MaxWords = 40;

        /// <summary>
        /// The length from which on a word is found inside another one, as in a compound.
        /// </summary>
        private const int CompoundLength = 5;

        /// <summary>
        /// The length of an excerpt.
        /// </summary>
        private const int ExcerptLength = 180;

        /// <summary>
        /// The endings left out, longest first.
        /// </summary>
        private static readonly string[] _endings = ["ing", "ern", "em", "en", "er", "es", "ed", "e", "n", "s"];

        /// <summary>
        /// The words that say nothing about a problem, in the form <see cref="Fold"/> gives them.
        /// </summary>
        private static readonly HashSet<string> _stopWords = new
        (
            (
                "aber alle allem allen aller alles als also am an auch auf aus bei beim bin bis bitte brauche brauchen da dabei "
                + "dann das dass dein deine dem den denn der des die dies diese diesem diesen dieser dieses doch dort du durch ein "
                + "eine einem einen einer eines er es etwas euch fur gar geht gehen gerade gibt haben habe hallo hat hatte hier hilfe "
                + "ich ihm ihn ihr ihre ihren im immer in ist ja jetzt kann kannst kein keine keinen konnen konnte leider mal man mehr "
                + "mein meine meinem meinen meiner mich mir mit mochte muss mussen nach nicht nichts noch nun nur ob oder ohne problem "
                + "probleme schon sehr sein seine seit sich sie sind so soll sollte sondern uber um und uns unser unsere unter vom von "
                + "vor war waren warum was weil welche welcher wenn wer werde werden wie wieder will wir wird wo wurde zu zum zur "
                + "a about after all also am an and any are as at be because been but by can cannot could did do does don for from get "
                + "had has have hello help her here him his how i if in into is issue it its just like me more my need no not now of on "
                + "one only or our out please she should so some than thanks that the their them then there these they this those to "
                + "too unable up us very want was we were what when where which who why will with would you your"
            ).Split(' '),
            StringComparer.Ordinal
        );

        /// <summary>
        /// Returns the words of a text in the form they are compared in, joined by single blanks
        /// and enclosed by them, so that the beginning of a word is recognized by the blank.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The folded text; a single blank for none.</returns>
        public static string Fold(string text)
        {
            var result = new StringBuilder(" ");

            foreach (var c in (text ?? string.Empty).Normalize(NormalizationForm.FormD))
            {
                if (char.IsLetterOrDigit(c))
                {
                    result.Append(c == '\u00DF' ? "ss" : char.ToLowerInvariant(c).ToString());
                }
                else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && result[^1] != ' ')
                {
                    result.Append(' ');
                }
            }

            if (result[^1] != ' ')
            {
                result.Append(' ');
            }

            return result.ToString();
        }

        /// <summary>
        /// Returns the words somebody searches for, all of which an article has to contain.
        /// </summary>
        /// <param name="search">The search.</param>
        /// <returns>The stems; filler words count only when nothing else was entered.</returns>
        public static IReadOnlyList<string> SearchTerms(string search)
        {
            var words = Words(search);
            var telling = words.Where(x => !_stopWords.Contains(x)).ToArray();

            return [.. (telling.Length > 0 ? telling : words).Select(Stem).Distinct(StringComparer.Ordinal)];
        }

        /// <summary>
        /// Returns the words of a description that tell what the problem is about.
        /// </summary>
        /// <param name="text">The description.</param>
        /// <returns>The stems; none for a text of filler words.</returns>
        public static IReadOnlyList<string> ProblemTerms(string text)
        {
            return [.. Words(text)
                .Where(x => x.Length >= MinWordLength && !_stopWords.Contains(x))
                .Take(MaxWords)
                .Select(Stem)
                .Distinct(StringComparer.Ordinal)];
        }

        /// <summary>
        /// Determines whether a folded text contains what somebody searches for, anywhere in a word.
        /// </summary>
        /// <param name="folded">The folded text.</param>
        /// <param name="term">The stem.</param>
        /// <returns><see langword="true"/> when it does.</returns>
        public static bool Contains(string folded, string term)
        {
            return folded.Contains(term, StringComparison.Ordinal);
        }

        /// <summary>
        /// Determines whether a folded text speaks of a word of a description: a word begins with
        /// it, or a longer one contains it. A short word inside another one is chance.
        /// </summary>
        /// <param name="folded">The folded text.</param>
        /// <param name="term">The stem.</param>
        /// <returns><see langword="true"/> when it does.</returns>
        public static bool Mentions(string folded, string term)
        {
            return folded.Contains(term.Length >= CompoundLength ? term : " " + term, StringComparison.Ordinal);
        }

        /// <summary>
        /// Returns a passage of a text: around the first word found, else its beginning.
        /// </summary>
        /// <param name="text">The plain text.</param>
        /// <param name="terms">The stems searched for.</param>
        /// <param name="length">The number of characters it has at most.</param>
        /// <returns>The passage, with an ellipsis where text is left out.</returns>
        public static string Excerpt(string text, IReadOnlyList<string> terms, int length = ExcerptLength)
        {
            var words = (text ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            var hit = terms.Count == 0 ? -1 : Array.FindIndex(words, x => Fold(x) is var folded && terms.Any(t => Contains(folded, t)));

            // a few words ahead of the hit show what it stands in
            var start = Math.Max(0, hit - 6);
            var result = new StringBuilder(start > 0 ? "\u2026" : string.Empty);

            for (var i = start; i < words.Length; i++)
            {
                if (result.Length + words[i].Length > length)
                {
                    // a single word longer than the excerpt is cut, or there would be none
                    return i == start
                        ? string.Concat(result.ToString(), words[i].AsSpan(0, Math.Min(words[i].Length, length)), "\u2026")
                        : result.ToString().TrimEnd() + "\u2026";
                }

                result.Append(words[i]).Append(' ');
            }

            return result.ToString().TrimEnd();
        }

        /// <summary>
        /// Splits a text into folded words.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The words.</returns>
        private static string[] Words(string text)
        {
            return Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// Leaves out the ending of a word, as long as enough of it remains to tell it.
        /// </summary>
        /// <param name="word">The folded word.</param>
        /// <returns>The stem.</returns>
        private static string Stem(string word)
        {
            var ending = word.Any(char.IsDigit) ? null : _endings.FirstOrDefault(x => word.Length >= x.Length + 4 && word.EndsWith(x, StringComparison.Ordinal));

            return ending is null ? word : word[..^ending.Length];
        }
    }
}
