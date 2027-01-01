using KleeneStar.Core.WebControl;
using System;
using System.Linq;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// What somebody answered to the first question of a new request, as the title and the
    /// description the request starts with.
    /// </summary>
    internal static class RequestProblem
    {
        /// <summary>
        /// The number of characters the question takes.
        /// </summary>
        public const int MaxLength = 2000;

        /// <summary>
        /// The length of a title that is still read at a glance; the rest stands in the description.
        /// </summary>
        private const int TitleLength = 100;

        /// <summary>
        /// The length a title may have.
        /// </summary>
        private const int MaxTitleLength = 256;

        /// <summary>
        /// Returns the title: the first line of the problem, cut at the end of a sentence or a word
        /// when it is long.
        /// </summary>
        /// <param name="problem">The problem.</param>
        /// <param name="described">Whether the form takes a description; without one the title
        /// carries as much as it holds.</param>
        /// <returns>The title; empty for no problem.</returns>
        public static string Title(string problem, bool described)
        {
            var line = described ? Lines(problem).FirstOrDefault() ?? string.Empty : string.Join(' ', Lines(problem));
            var length = described ? TitleLength : MaxTitleLength;

            if (line.Length <= length)
            {
                return line;
            }

            var sentence = line.LastIndexOfAny(['.', '!', '?'], length - 1);

            // a full stop inside a word or a number ends no sentence
            if (sentence > 0 && line[sentence + 1] == ' ')
            {
                return line[..(sentence + 1)];
            }

            var word = line.LastIndexOf(' ', length - 1);

            return line[..(word > 0 ? word : length - 1)].TrimEnd() + "\u2026";
        }

        /// <summary>
        /// Returns the description: the whole problem when the title does not hold it, ahead of what
        /// the service request presets.
        /// </summary>
        /// <param name="problem">The problem.</param>
        /// <param name="preset">The description the service request presets.</param>
        /// <returns>The description.</returns>
        public static string Description(string problem, string preset)
        {
            var lines = Lines(problem);

            if (string.Join(' ', lines) == Title(problem, described: true))
            {
                return preset;
            }

            var document = new ProseDocument();

            foreach (var line in lines)
            {
                document.Paragraph(line);
            }

            return (ProseText.IsEmpty(preset) ? document : document.Append(preset)).ToString();
        }

        /// <summary>
        /// Returns the lines of a text that say something, their blanks folded.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The lines.</returns>
        private static string[] Lines(string text)
        {
            return [.. (text ?? string.Empty)
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Select(x => string.Join(' ', x.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)))
                .Where(x => x.Length > 0)];
        }
    }
}
