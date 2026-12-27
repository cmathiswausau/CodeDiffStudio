using System.Text;

namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Holds the part of a source line that is compared, and remembers where each character came
    /// from. The source line itself is never changed.
    /// </summary>
    internal sealed class ComparableLine
    {
        /// <summary>
        /// The compared text without its line ending.
        /// </summary>
        private readonly string content;

        /// <summary>
        /// Whether the source line has a line ending.
        /// </summary>
        private readonly bool hasLineEnding;

        /// <summary>
        /// Whether a line ending that only one of two lines has is ignored.
        /// </summary>
        private readonly bool ignoreMissingLineEnding;

        /// <summary>
        /// The position in the source line of each compared character.
        /// </summary>
        private readonly int[] sourcePositions;

        /// <summary>
        /// The compared text, including its line ending.
        /// </summary>
        private readonly string text;

        /// <summary>
        /// Initializes a new instance of the <see cref="ComparableLine" /> class.
        /// </summary>
        /// <param name="sourceText">The source line, with its line ending if it has one.</param>
        /// <param name="rules">The differences to ignore.</param>
        public ComparableLine(string sourceText, ComparisonRules rules)
        {
            // The line ending has its own rule, so the whitespace rules stop before it.
            int lineEndingStart = sourceText.TrimEnd('\r', '\n').Length;
            int contentStart = 0;
            int contentEnd = lineEndingStart;

            if (rules.IgnoreLeadingAndTrailingWhitespace)
            {
                while (contentStart < contentEnd && char.IsWhiteSpace(sourceText[contentStart]))
                {
                    contentStart++;
                }

                while (contentEnd > contentStart && char.IsWhiteSpace(sourceText[contentEnd - 1]))
                {
                    contentEnd--;
                }
            }

            StringBuilder builder = new StringBuilder(sourceText.Length);
            List<int> positions = new List<int>(sourceText.Length);

            for (int index = contentStart; index < contentEnd; index++)
            {
                if (!rules.IgnoreAllWhitespace || !char.IsWhiteSpace(sourceText[index]))
                {
                    builder.Append(sourceText[index]);
                    positions.Add(index);
                }
            }

            // Invariant means the same on every computer, whatever its language settings.
            this.content = rules.IgnoreCase
                ? builder.ToString().ToUpperInvariant()
                : builder.ToString();

            string lineEnding = sourceText.Substring(lineEndingStart);
            this.hasLineEnding = lineEnding.Length > 0;
            this.ignoreMissingLineEnding = rules.IgnoreMissingFinalLineEnding;

            if (this.hasLineEnding && rules.IgnoreLineEndings)
            {
                // Every kind of line ending is compared as the same single character.
                lineEnding = "\n";
            }

            for (int index = sourceText.Length - lineEnding.Length; index < sourceText.Length; index++)
            {
                positions.Add(index);
            }

            this.text = this.content + lineEnding;
            this.sourcePositions = positions.ToArray();
        }

        /// <summary>
        /// Counts the characters that are side by side in the source line, stopping where an
        /// ignored character comes between them.
        /// </summary>
        /// <param name="startIndex">The compared position to start from.</param>
        /// <param name="endIndex">The compared position to stop before.</param>
        /// <returns>The number of characters, or zero when the start is at the end.</returns>
        public int CountAdjacentCharacters(int startIndex, int endIndex)
        {
            int index = startIndex;

            while (index < endIndex &&
                this.sourcePositions[index] - this.sourcePositions[startIndex] == index - startIndex)
            {
                index++;
            }

            return index - startIndex;
        }

        /// <summary>
        /// Finds where a range of compared text starts in the source line.
        /// </summary>
        /// <param name="index">The range's starting position in the compared text.</param>
        /// <param name="length">The range's length, or zero for a place between characters.</param>
        /// <returns>The starting position in the source line.</returns>
        public int GetSourceStart(int index, int length)
        {
            if (length > 0)
            {
                return this.sourcePositions[index];
            }

            // An empty range sits just after the compared character before it.
            return index == 0 ? 0 : this.sourcePositions[index - 1] + 1;
        }

        /// <summary>
        /// Gets the text to compare with another line, without the ignored characters.
        /// </summary>
        /// <param name="other">The line to compare with.</param>
        /// <returns>
        /// The text, without its line ending when only one line has an ending and that is ignored.
        /// </returns>
        public string GetTextToCompare(ComparableLine other)
        {
            return this.ignoreMissingLineEnding && this.hasLineEnding != other.hasLineEnding
                ? this.content
                : this.text;
        }

        /// <summary>
        /// Checks whether two lines are equal under the rules.
        /// </summary>
        /// <param name="other">The line to compare with.</param>
        /// <returns>True when nothing differs except what the rules ignore.</returns>
        public bool Matches(ComparableLine other)
        {
            return this.GetTextToCompare(other) == other.GetTextToCompare(this);
        }
    }
}
