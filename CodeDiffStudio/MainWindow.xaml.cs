using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CodeDiffStudio.Rendering;

namespace CodeDiffStudio
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml.
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// Compares the loaded file text.
        /// </summary>
        private readonly CodeDiffStudio.Core.IFileComparer fileComparer;

        /// <summary>
        /// Draws difference backgrounds in the left editor.
        /// </summary>
        private readonly LineDifferenceBackgroundRenderer leftBackgroundRenderer =
            new LineDifferenceBackgroundRenderer();

        /// <summary>
        /// Draws difference backgrounds in the right editor.
        /// </summary>
        private readonly LineDifferenceBackgroundRenderer rightBackgroundRenderer =
            new LineDifferenceBackgroundRenderer();

        /// <summary>
        /// Reads the selected text files.
        /// </summary>
        private readonly CodeDiffStudio.Core.ITextFileReader textFileReader;

        /// <summary>
        /// Tracks the selected block. A value of -1 means no block is selected.
        /// </summary>
        private int currentDifferenceIndex = -1;

        /// <summary>
        /// Contains the ordered blocks from the most recent successful comparison.
        /// </summary>
        private IReadOnlyList<CodeDiffStudio.Core.DifferenceBlock> differenceBlocks =
            Array.Empty<CodeDiffStudio.Core.DifferenceBlock>();

        /// <summary>
        /// Allows the current file operation to be cancelled.
        /// </summary>
        private CancellationTokenSource? fileOperationCancellation;

        /// <summary>
        /// Indicates whether a file-opening or refresh operation is running.
        /// </summary>
        private bool isFileOperationRunning;

        /// <summary>
        /// Contains the summary of the most recent successful comparison.
        /// </summary>
        private string? lastComparisonSummary;

        /// <summary>
        /// Contains the successfully loaded left file.
        /// </summary>
        private CodeDiffStudio.Core.FileSnapshot? leftSnapshot;

        /// <summary>
        /// Contains the successfully loaded right file.
        /// </summary>
        private CodeDiffStudio.Core.FileSnapshot? rightSnapshot;

        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindow" /> class.
        /// </summary>
        public MainWindow()
            : this(
                new CodeDiffStudio.Core.TextFileReader(),
                new CodeDiffStudio.Core.FileComparer())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindow" /> class with the specified
        /// text file reader.
        /// </summary>
        /// <param name="textFileReader">The reader used to load text files.</param>
        public MainWindow(CodeDiffStudio.Core.ITextFileReader textFileReader)
            : this(textFileReader, new CodeDiffStudio.Core.FileComparer())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindow" /> class with the specified
        /// file reader and comparer.
        /// </summary>
        /// <param name="textFileReader">The reader used to load text files.</param>
        /// <param name="fileComparer">The service used to compare text.</param>
        public MainWindow(
            CodeDiffStudio.Core.ITextFileReader textFileReader,
            CodeDiffStudio.Core.IFileComparer fileComparer)
        {
            ArgumentNullException.ThrowIfNull(textFileReader);
            ArgumentNullException.ThrowIfNull(fileComparer);

            this.textFileReader = textFileReader;
            this.fileComparer = fileComparer;
            this.InitializeComponent();

            this.LeftFileContents.TextArea.TextView.BackgroundRenderers.Add(
                this.leftBackgroundRenderer);

            this.RightFileContents.TextArea.TextView.BackgroundRenderers.Add(
                this.rightBackgroundRenderer);

            this.UpdateFileControls();
        }

        /// <summary>
        /// Displays the highlights and summary for a completed comparison.
        /// </summary>
        /// <param name="results">The completed comparison results.</param>
        private void DisplayComparisonResults(
            CodeDiffStudio.Core.ComparisonResults results)
        {
            this.leftBackgroundRenderer.SelectedBlock = null;
            this.rightBackgroundRenderer.SelectedBlock = null;
            this.UpdateDifferenceBackgrounds(results);
            this.differenceBlocks = results.DifferenceBlocks;
            this.currentDifferenceIndex = -1;
            this.UpdateDifferenceNavigation();
            this.lastComparisonSummary = results.AreIdentical
                ? "Files are identical."
                : $"Files differ. Difference blocks: {this.differenceBlocks.Count}.";

            this.ComparisonStatus.Text = this.lastComparisonSummary;
        }

        /// <summary>
        /// Updates the path when its box resizes or changes keyboard focus.
        /// </summary>
        /// <param name="sender">The path text box that raised the event.</param>
        /// <param name="e">The event data.</param>
        private void FilePathDisplay_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox pathBox)
            {
                this.UpdateFilePathDisplay(pathBox);
            }
        }

        /// <summary>
        /// Handles the F5 refresh and Escape cancellation shortcuts.
        /// </summary>
        /// <param name="sender">The window that raised the event.</param>
        /// <param name="e">The keyboard event data.</param>
        private async void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F7 &&
                (Keyboard.Modifiers == ModifierKeys.None ||
                Keyboard.Modifiers == ModifierKeys.Shift))
            {
                int direction = Keyboard.Modifiers == ModifierKeys.Shift ? -1 : 1;
                this.MoveToDifference(direction);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape && this.fileOperationCancellation is not null)
            {
                e.Handled = true;
                this.fileOperationCancellation.Cancel();
                return;
            }

            if (e.Key == Key.F5 && this.RefreshButton.IsEnabled)
            {
                e.Handled = true;
                await this.RefreshFilesAsync();
            }
        }

        /// <summary>
        /// Selects the next or previous difference block and scrolls both panes to it. Navigation
        /// wraps at either end of the comparison.
        /// </summary>
        /// <param name="direction">Use 1 for next or -1 for previous.</param>
        private void MoveToDifference(int direction)
        {
            int blockCount = this.differenceBlocks.Count;
            if (this.isFileOperationRunning || blockCount == 0)
            {
                return;
            }

            if (this.currentDifferenceIndex < 0)
            {
                this.currentDifferenceIndex = direction < 0 ? blockCount - 1 : 0;
            }
            else
            {
                this.currentDifferenceIndex =
                    (this.currentDifferenceIndex + direction + blockCount) % blockCount;
            }

            CodeDiffStudio.Core.DifferenceBlock block =
                this.differenceBlocks[this.currentDifferenceIndex];

            this.LeftFileContents.ScrollToLine(
                Math.Min(block.OriginalStartIndex + 1, this.LeftFileContents.Document.LineCount));
            this.RightFileContents.ScrollToLine(
                Math.Min(block.NewStartIndex + 1, this.RightFileContents.Document.LineCount));

            this.leftBackgroundRenderer.SelectedBlock =
               (block.OriginalStartIndex + 1, block.OriginalLineCount);
            this.rightBackgroundRenderer.SelectedBlock =
                (block.NewStartIndex + 1, block.NewLineCount);

            this.LeftFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);
            this.RightFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);
            this.UpdateDifferenceNavigation();
        }

        /// <summary>
        /// Moves to the next difference block.
        /// </summary>
        /// <param name="sender">The Next Difference button.</param>
        /// <param name="e">The click event data.</param>
        private void NextDifference_Click(object sender, RoutedEventArgs e)
        {
            this.MoveToDifference(1);
        }

        /// <summary>
        /// Opens a file picker and loads the selected file after any comparison succeeds.
        /// </summary>
        /// <param name="paneSelection">The pane that receives the file.</param>
        /// <param name="openButton">The button that opens the picker for the pane.</param>
        /// <param name="fileName">The label that displays the selected file name.</param>
        /// <param name="fileContents">The editor that displays the file contents.</param>
        /// <param name="pickerTitle">The title of the file picker.</param>
        /// <returns>A task that completes when the file-opening operation finishes.</returns>
        private async Task OpenFileAsync(
            PaneSelection paneSelection,
            Button openButton,
            TextBlock fileName,
            ICSharpCode.AvalonEdit.TextEditor fileContents,
            string pickerTitle)
        {
            if (this.isFileOperationRunning)
            {
                return;
            }

            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Title = pickerTitle,
                CheckFileExists = true,
            };

            if (picker.ShowDialog(this) != true)
            {
                return;
            }

            using CancellationTokenSource cancellation = new CancellationTokenSource();
            CancellationToken token = cancellation.Token;
            this.fileOperationCancellation = cancellation;
            this.isFileOperationRunning = true;
            this.UpdateFileControls();

            try
            {
                CodeDiffStudio.Core.FileSnapshot snapshot =
                    await this.textFileReader.ReadAsync(picker.FileName, token);

                CodeDiffStudio.Core.FileSnapshot? proposedLeft =
                    paneSelection == PaneSelection.Left ? snapshot : this.leftSnapshot;
                CodeDiffStudio.Core.FileSnapshot? proposedRight =
                    paneSelection == PaneSelection.Right ? snapshot : this.rightSnapshot;

                CodeDiffStudio.Core.ComparisonResults? results = null;
                if (proposedLeft is not null && proposedRight is not null)
                {
                    results = await Task.Run(
                        () => this.fileComparer.CompareText(proposedLeft.Text, proposedRight.Text, token),
                        token);
                }

                token.ThrowIfCancellationRequested();

                this.leftSnapshot = proposedLeft;
                this.rightSnapshot = proposedRight;
                fileContents.Text = snapshot.Text;

                bool isLeftPane = paneSelection == PaneSelection.Left;
                string side = isLeftPane ? "Left" : "Right";
                fileName.Text = $"{side} · {System.IO.Path.GetFileName(snapshot.FilePath)}";

                TextBox pathBox = isLeftPane ? this.LeftFilePath : this.RightFilePath;
                pathBox.Tag = snapshot.FilePath;
                this.UpdateFilePathDisplay(pathBox);

                if (results is null)
                {
                    this.ComparisonStatus.Text = "Open two files to compare.";
                }
                else
                {
                    this.DisplayComparisonResults(results);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                this.ComparisonStatus.Text = this.lastComparisonSummary is null
                    ? "Open cancelled."
                    : $"Open cancelled. Showing previous comparison. {this.lastComparisonSummary}";
            }
            catch (CodeDiffStudio.Core.ComparisonLimitExceededException ex)
            {
                this.ShowFileError(
                    picker.FileName,
                    "compare the selected file with the other pane",
                    ex.Message);
            }
            catch (System.Exception ex) when (
                ex is System.IO.IOException or System.UnauthorizedAccessException or
                System.Text.DecoderFallbackException)
            {
                this.ShowFileError(
                    picker.FileName,
                    "open the file",
                    ex switch
                    {
                        CodeDiffStudio.Core.TextFileSizeLimitExceededException or
                        CodeDiffStudio.Core.TextFileLineLengthLimitExceededException => ex.Message,
                        System.Text.DecoderFallbackException =>
                            "The file contains invalid text for its encoding. Save it as valid UTF-8 in a text editor, or choose another file.",
                        System.UnauthorizedAccessException => "Access was denied. Choose another file.",
                        _ => "Try opening the file again or choose another file.",
                    });
            }
            finally
            {
                this.fileOperationCancellation = null;
                this.isFileOperationRunning = false;
                this.UpdateFileControls();
            }
        }

        /// <summary>
        /// Opens the file picker for the left pane.
        /// </summary>
        /// <param name="sender">The button that raised the event.</param>
        /// <param name="e">The click event data.</param>
        private async void OpenLeft_Click(object sender, RoutedEventArgs e)
        {
            await this.OpenFileAsync(
                PaneSelection.Left,
                this.OpenLeftButton,
                this.LeftFileName,
                this.LeftFileContents,
                "Open left file");
        }

        /// <summary>
        /// Opens the right-side file.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The event data.</param>
        private async void OpenRight_Click(object sender, RoutedEventArgs e)
        {
            await this.OpenFileAsync(
                PaneSelection.Right,
                this.OpenRightButton,
                this.RightFileName,
                this.RightFileContents,
                "Open right file");
        }

        /// <summary>
        /// Moves to the previous difference block.
        /// </summary>
        /// <param name="sender">The Previous Difference button.</param>
        /// <param name="e">The click event data.</param>
        private void PreviousDifference_Click(object sender, RoutedEventArgs e)
        {
            this.MoveToDifference(-1);
        }

        /// <summary>
        /// Refreshes the selected file pair when the button is clicked.
        /// </summary>
        /// <param name="sender">The button that raised the event.</param>
        /// <param name="e">The click event data.</param>
        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await this.RefreshFilesAsync();
        }

        /// <summary>
        /// Reloads both selected files and displays the new comparison after it succeeds.
        /// </summary>
        /// <returns>A task that completes when the refresh finishes.</returns>
        private async Task RefreshFilesAsync()
        {
            if (this.isFileOperationRunning ||
                this.leftSnapshot is not CodeDiffStudio.Core.FileSnapshot leftFile ||
                this.rightSnapshot is not CodeDiffStudio.Core.FileSnapshot rightFile)
            {
                return;
            }

            using CancellationTokenSource cancellation = new CancellationTokenSource();
            CancellationToken token = cancellation.Token;
            this.fileOperationCancellation = cancellation;
            this.isFileOperationRunning = true;
            this.UpdateFileControls();

            string pathBeingRead = leftFile.FilePath;
            try
            {
                CodeDiffStudio.Core.FileSnapshot newLeftSnapshot =
                    await this.textFileReader.ReadAsync(leftFile.FilePath, token);

                pathBeingRead = rightFile.FilePath;
                CodeDiffStudio.Core.FileSnapshot newRightSnapshot =
                    await this.textFileReader.ReadAsync(rightFile.FilePath, token);

                CodeDiffStudio.Core.ComparisonResults results = await Task.Run(
                    () => this.fileComparer.CompareText(newLeftSnapshot.Text, newRightSnapshot.Text, token),
                    token);

                token.ThrowIfCancellationRequested();

                this.leftSnapshot = newLeftSnapshot;
                this.rightSnapshot = newRightSnapshot;
                this.LeftFileContents.Text = newLeftSnapshot.Text;
                this.RightFileContents.Text = newRightSnapshot.Text;

                this.DisplayComparisonResults(results);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                this.ComparisonStatus.Text =
                    $"Refresh cancelled. Showing previous comparison. {this.lastComparisonSummary}";
            }
            catch (CodeDiffStudio.Core.ComparisonLimitExceededException ex)
            {
                this.ShowFileError(
                    $"{leftFile.FilePath}\n{rightFile.FilePath}",
                    "refresh the comparison",
                    ex.Message);
            }
            catch (System.Exception ex) when (
                ex is System.IO.IOException or System.UnauthorizedAccessException or
                System.Text.DecoderFallbackException)
            {
                string recoveryInstruction = ex switch
                {
                    CodeDiffStudio.Core.TextFileSizeLimitExceededException or
                    CodeDiffStudio.Core.TextFileLineLengthLimitExceededException => ex.Message,
                    System.Text.DecoderFallbackException =>
                        "The file contains invalid text for its encoding. Save it as valid UTF-8 in a text editor and press F5, or choose a replacement file.",
                    System.UnauthorizedAccessException => "Access was denied. Restore access and press F5, or choose a replacement file.",
                    _ => "Press F5 to retry or choose a replacement file.",
                };

                this.ShowFileError(
                    pathBeingRead,
                    "reload the file",
                    recoveryInstruction);
            }
            finally
            {
                this.fileOperationCancellation = null;
                this.isFileOperationRunning = false;
                this.UpdateFileControls();
            }
        }

        /// <summary>
        /// Displays a file error while preserving the previous comparison.
        /// </summary>
        /// <param name="filePath">The full path of the file that failed.</param>
        /// <param name="operation">The operation that failed.</param>
        /// <param name="recoveryInstruction">Instructions for recovering from the error.</param>
        private void ShowFileError(
            string filePath,
            string operation,
            string recoveryInstruction)
        {
            string previousResult = this.lastComparisonSummary is null
                ? string.Empty
                : $"Showing previous comparison. {this.lastComparisonSummary}\n";

            this.ComparisonStatus.Text =
                $"{previousResult}Couldn't {operation}:\n{filePath}\n{recoveryInstruction}";

            this.ComparisonStatus.CaretIndex = 0;
            this.ComparisonStatus.ScrollToHome();
            this.ComparisonStatus.Focus();
        }

        /// <summary>
        /// Shows a file in one pane, or resets the pane to empty when no file is given.
        /// </summary>
        /// <param name="paneSelection">The pane to update.</param>
        /// <param name="snapshot">The file to show, or <see langword="null" /> to empty the pane.</param>
        private void ShowFileInPane(
            PaneSelection paneSelection,
            CodeDiffStudio.Core.FileSnapshot? snapshot)
        {
            bool isLeftPane = paneSelection == PaneSelection.Left;
            string side = isLeftPane ? "Left" : "Right";
            TextBlock fileName = isLeftPane ? this.LeftFileName : this.RightFileName;
            TextBox pathBox = isLeftPane ? this.LeftFilePath : this.RightFilePath;
            ICSharpCode.AvalonEdit.TextEditor fileContents =
                isLeftPane ? this.LeftFileContents : this.RightFileContents;

            if (snapshot is null)
            {
                fileContents.Text = string.Empty;
                fileName.Text = $"{side} · No file selected";
                pathBox.Tag = null;
                pathBox.Text = string.Empty;
                return;
            }

            fileContents.Text = snapshot.Text;
            fileName.Text = $"{side} · {System.IO.Path.GetFileName(snapshot.FilePath)}";
            pathBox.Tag = snapshot.FilePath;
            this.UpdateFilePathDisplay(pathBox);
        }

        /// <summary>
        /// Swaps the files when the Swap button or menu item is clicked.
        /// </summary>
        /// <param name="sender">The button or menu item that raised the event.</param>
        /// <param name="e">The click event data.</param>
        private async void Swap_Click(object sender, RoutedEventArgs e)
        {
            await this.SwapFilesAsync();
        }

        /// <summary>
        /// Exchanges the left and right files. When both panes have files, the comparison is
        /// recomputed in the new direction. When only one pane has a file, it moves to the other
        /// pane. Files on disk are not read or changed.
        /// </summary>
        /// <returns>A task that completes when the swap finishes.</returns>
        private async Task SwapFilesAsync()
        {
            if (this.isFileOperationRunning ||
                (this.leftSnapshot is null && this.rightSnapshot is null))
            {
                return;
            }

            CodeDiffStudio.Core.FileSnapshot? newLeftSnapshot = this.rightSnapshot;
            CodeDiffStudio.Core.FileSnapshot? newRightSnapshot = this.leftSnapshot;

            if (newLeftSnapshot is null || newRightSnapshot is null)
            {
                this.leftSnapshot = newLeftSnapshot;
                this.rightSnapshot = newRightSnapshot;
                this.ShowFileInPane(PaneSelection.Left, newLeftSnapshot);
                this.ShowFileInPane(PaneSelection.Right, newRightSnapshot);
                this.ComparisonStatus.Text = "Open two files to compare.";
                this.UpdateFileControls();
                return;
            }

            using CancellationTokenSource cancellation = new CancellationTokenSource();
            CancellationToken token = cancellation.Token;
            this.fileOperationCancellation = cancellation;
            this.isFileOperationRunning = true;
            this.UpdateFileControls();

            int differenceToRestore = -1;

            try
            {
                CodeDiffStudio.Core.ComparisonResults results = await Task.Run(
                    () => this.fileComparer.CompareText(newLeftSnapshot.Text, newRightSnapshot.Text, token),
                    token);

                token.ThrowIfCancellationRequested();

                this.leftSnapshot = newLeftSnapshot;
                this.rightSnapshot = newRightSnapshot;
                this.ShowFileInPane(PaneSelection.Left, newLeftSnapshot);
                this.ShowFileInPane(PaneSelection.Right, newRightSnapshot);
                differenceToRestore = this.currentDifferenceIndex;
                this.DisplayComparisonResults(results);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                this.ComparisonStatus.Text =
                    $"Swap cancelled. Showing previous comparison. {this.lastComparisonSummary}";
            }
            catch (CodeDiffStudio.Core.ComparisonLimitExceededException ex)
            {
                this.ShowFileError(
                    $"{newLeftSnapshot.FilePath}\n{newRightSnapshot.FilePath}",
                    "compare the swapped files",
                    ex.Message);
            }
            finally
            {
                this.fileOperationCancellation = null;
                this.isFileOperationRunning = false;
                this.UpdateFileControls();
            }

            if (differenceToRestore >= 0 &&
                differenceToRestore < this.differenceBlocks.Count)
            {
                this.currentDifferenceIndex = differenceToRestore - 1;
                this.MoveToDifference(1);
            }
        }

        /// <summary>
        /// Updates line backgrounds using the comparison results.
        /// </summary>
        /// <param name="results">The differences to highlight.</param>
        private void UpdateDifferenceBackgrounds(
            CodeDiffStudio.Core.ComparisonResults results)
        {
            this.leftBackgroundRenderer.LineBackgrounds.Clear();
            this.rightBackgroundRenderer.LineBackgrounds.Clear();

            foreach (CodeDiffStudio.Core.LineDifference line in results.LineDifferences)
            {
                switch (line.DifferenceType)
                {
                    case CodeDiffStudio.Core.DifferenceType.Added:
                        this.rightBackgroundRenderer.LineBackgrounds[line.NewLineNumber] =
                            System.Windows.Media.Brushes.LightGreen;
                        break;

                    case CodeDiffStudio.Core.DifferenceType.Removed:
                        this.leftBackgroundRenderer.LineBackgrounds[line.OriginalLineNumber] =
                            System.Windows.Media.Brushes.LightPink;
                        break;

                    case CodeDiffStudio.Core.DifferenceType.Modified:
                        this.leftBackgroundRenderer.LineBackgrounds[line.OriginalLineNumber] =
                            System.Windows.Media.Brushes.Gold;

                        this.rightBackgroundRenderer.LineBackgrounds[line.NewLineNumber] =
                            System.Windows.Media.Brushes.Gold;
                        break;
                }
            }

            this.LeftFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);

            this.RightFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);
        }

        /// <summary>
        /// Shows the current block position and enables navigation when blocks are available.
        /// </summary>
        private void UpdateDifferenceNavigation()
        {
            int blockCount = this.differenceBlocks.Count;
            this.DifferencePosition.Text = this.currentDifferenceIndex < 0
                ? "No difference selected"
                : $"Difference {this.currentDifferenceIndex + 1} of {blockCount}";

            bool canNavigate = !this.isFileOperationRunning && blockCount > 0;
            this.PreviousDifferenceButton.IsEnabled = canNavigate;
            this.NextDifferenceButton.IsEnabled = canNavigate;
        }

        /// <summary>
        /// Updates file controls to reflect the current operation state.
        /// </summary>
        private void UpdateFileControls()
        {
            bool canOpen = !this.isFileOperationRunning;

            this.OpenLeftButton.IsEnabled = canOpen;
            this.OpenRightButton.IsEnabled = canOpen;
            this.OpenLeftMenuItem.IsEnabled = canOpen;
            this.OpenRightMenuItem.IsEnabled = canOpen;

            bool canRefresh =
                canOpen &&
                this.leftSnapshot is not null &&
                this.rightSnapshot is not null;

            this.RefreshButton.IsEnabled = canRefresh;
            this.RefreshMenuItem.IsEnabled = canRefresh;

            bool canSwap =
                canOpen &&
                (this.leftSnapshot is not null || this.rightSnapshot is not null);

            this.SwapButton.IsEnabled = canSwap;
            this.SwapMenuItem.IsEnabled = canSwap;

            this.UpdateDifferenceNavigation();
        }

        /// <summary>
        /// Shows the full path for selection when focused, or shortens it to fit.
        /// </summary>
        /// <param name="pathBox">The text box containing the full path in its tag.</param>
        private void UpdateFilePathDisplay(TextBox pathBox)
        {
            if (pathBox.Tag is not string fullPath)
            {
                return;
            }

            string displayText = pathBox.IsKeyboardFocused
                ? fullPath
                : FilePathDisplay.GetDisplayText(fullPath, pathBox);

            if (pathBox.Text != displayText)
            {
                pathBox.Text = displayText;
            }
        }
    }
}
