using System.Windows;
using System.Windows.Controls;

namespace CodeDiffStudio
{
    /// <summary>
    /// Chooses a path display that fits a pane header.
    /// </summary>
    internal static class FilePathDisplay
    {
        /// <summary>
        /// Returns the full path when it fits or a shorter display that keeps the filename.
        /// </summary>
        /// <param name="fullPath">The complete path to the selected file.</param>
        /// <param name="pathBox">The text box that will display the path.</param>
        /// <returns>The path text to show when the box does not have keyboard focus.</returns>
        internal static string GetDisplayText(string fullPath, TextBox pathBox)
        {
            double availableWidth = pathBox.ActualWidth
                - pathBox.Padding.Left - pathBox.Padding.Right
                - pathBox.BorderThickness.Left - pathBox.BorderThickness.Right
                - 8;

            if (availableWidth <= 0)
            {
                return fullPath;
            }

            TextBlock measurement = new TextBlock
            {
                FontFamily = pathBox.FontFamily,
                FontSize = pathBox.FontSize,
                FontStretch = pathBox.FontStretch,
                FontStyle = pathBox.FontStyle,
                FontWeight = pathBox.FontWeight,
            };

            bool Fits(string text)
            {
                measurement.Text = text;
                measurement.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                return measurement.DesiredSize.Width <= availableWidth;
            }

            if (Fits(fullPath))
            {
                return fullPath;
            }

            string root = System.IO.Path.GetPathRoot(fullPath) ?? string.Empty;
            string[] parts = fullPath[root.Length..].Split(
                new[] { '\\', '/' },
                StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
            {
                return fullPath;
            }

            string fileName = parts[^1];
            int folderCount = parts.Length - 1;

            string BuildCandidate(int firstHidden, int hiddenCount, string markers)
            {
                string relativePath = string.Join(
                    "\\",
                    parts.Take(firstHidden)
                        .Append(markers)
                        .Concat(parts.Skip(firstHidden + hiddenCount)));

                return System.IO.Path.Combine(root, relativePath);
            }

            for (int hiddenCount = 1; hiddenCount <= folderCount; hiddenCount++)
            {
                string markers = string.Join("\\", Enumerable.Repeat("..", hiddenCount));

                if (!Fits(System.IO.Path.Combine(root, markers, fileName)))
                {
                    break;
                }

                // Try hiding middle folders first to keep both ends recognizable.
                int lastStart = folderCount - hiddenCount;
                for (int firstHidden = 1; firstHidden < lastStart; firstHidden++)
                {
                    string candidate = BuildCandidate(firstHidden, hiddenCount, markers);
                    if (Fits(candidate))
                    {
                        return candidate;
                    }
                }

                string keepEnd = BuildCandidate(0, hiddenCount, markers);
                if (Fits(keepEnd))
                {
                    return keepEnd;
                }

                if (lastStart > 0)
                {
                    string keepStart = BuildCandidate(lastStart, hiddenCount, markers);
                    if (Fits(keepStart))
                    {
                        return keepStart;
                    }
                }
            }

            return fileName;
        }
    }
}
