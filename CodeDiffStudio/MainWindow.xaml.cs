using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using CodeDiffStudio.Core;
using CodeDiffStudio.Rendering;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;

namespace CodeDiffStudio
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml.
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// The Windows message sent when a mouse wheel is tilted or scrolled sideways.
        /// </summary>
        private const int HorizontalWheelMessage = 0x020E;

        /// <summary>
        /// Compares the loaded file text.
        /// </summary>
        private readonly IFileComparer fileComparer;

        /// <summary>
        /// Draws difference backgrounds in the left editor.
        /// </summary>
        private readonly LineDifferenceBackgroundRenderer leftBackgroundRenderer =
            new LineDifferenceBackgroundRenderer();

        /// <summary>
        /// Shows gaps in the left editor where only the right file has lines.
        /// </summary>
        private readonly AlignmentGapGenerator leftGapGenerator;

        /// <summary>
        /// Shows difference symbols beside the left editor's lines.
        /// </summary>
        private readonly DifferenceMarkerMargin leftMarkerMargin =
            new DifferenceMarkerMargin(DifferenceBrushes.AddedGapStripes);

        /// <summary>
        /// Draws difference backgrounds in the right editor.
        /// </summary>
        private readonly LineDifferenceBackgroundRenderer rightBackgroundRenderer =
            new LineDifferenceBackgroundRenderer();

        /// <summary>
        /// Shows gaps in the right editor where only the left file has lines.
        /// </summary>
        private readonly AlignmentGapGenerator rightGapGenerator;

        /// <summary>
        /// Shows difference symbols beside the right editor's lines.
        /// </summary>
        private readonly DifferenceMarkerMargin rightMarkerMargin =
            new DifferenceMarkerMargin(DifferenceBrushes.RemovedGapStripes);

        /// <summary>
        /// Keeps both editors at the same scroll position.
        /// </summary>
        private readonly ScrollSynchronizer scrollSynchronizer;

        /// <summary>
        /// Reads the selected text files.
        /// </summary>
        private readonly ITextFileReader textFileReader;

        /// <summary>
        /// Contains the rules used for the result on screen and for the next comparison.
        /// </summary>
        private ComparisonRules activeRules = ComparisonRules.Exact;

        /// <summary>
        /// Tracks the selected block. A value of -1 means no block is selected.
        /// </summary>
        private int currentDifferenceIndex = -1;

        /// <summary>
        /// Contains the ordered blocks from the most recent successful comparison.
        /// </summary>
        private IReadOnlyList<DifferenceBlock> differenceBlocks =
            Array.Empty<DifferenceBlock>();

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
        private FileSnapshot? leftSnapshot;

        /// <summary>
        /// Contains the successfully loaded right file.
        /// </summary>
        private FileSnapshot? rightSnapshot;

        /// <summary>
        /// Indicates whether the settings are saved when the window closes.
        /// </summary>
        private bool saveSettingsAutomatically = true;

        /// <summary>
        /// Contains the path of the settings file, or null when this window saves no settings.
        /// </summary>
        private string? settingsPath;

        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindow" /> class.
        /// </summary>
        public MainWindow()
            : this(
                new TextFileReader(),
                new FileComparer())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindow" /> class with the specified
        /// file reader and comparer.
        /// </summary>
        /// <param name="textFileReader">The reader used to load text files.</param>
        /// <param name="fileComparer">The service used to compare text.</param>
        public MainWindow(
            ITextFileReader textFileReader,
            IFileComparer fileComparer)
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

            this.leftGapGenerator = new AlignmentGapGenerator(this.LeftFileContents.TextArea.TextView);
            this.rightGapGenerator = new AlignmentGapGenerator(this.RightFileContents.TextArea.TextView);
            this.LeftFileContents.TextArea.TextView.ElementGenerators.Add(this.leftGapGenerator);
            this.RightFileContents.TextArea.TextView.ElementGenerators.Add(this.rightGapGenerator);

            // Position 1 is right after the line numbers.
            this.LeftFileContents.TextArea.LeftMargins.Insert(1, this.leftMarkerMargin);
            this.RightFileContents.TextArea.LeftMargins.Insert(1, this.rightMarkerMargin);

            this.scrollSynchronizer = new ScrollSynchronizer(
                this.LeftFileContents.TextArea.TextView,
                this.RightFileContents.TextArea.TextView);

            this.UpdateFileControls();
        }

        /// <summary>
        /// Gets the folder where the file windows start while no last folder is known, or null to
        /// use the folder the app runs from.
        /// </summary>
        internal string? DefaultFolder { get; private set; }

        /// <summary>
        /// Gets the folder of the last file opened for comparison, or null when there is none.
        /// </summary>
        internal string? LastFileFolder { get; private set; }

        /// <summary>
        /// Gets the folder of the last settings file the user chose, or null when there is none.
        /// </summary>
        internal string? LastSettingsFolder { get; private set; }

        /// <summary>
        /// Chooses the folder where a file window starts: the last folder, then the default folder,
        /// then the folder the app runs from. A folder that is blank or gone is skipped.
        /// </summary>
        /// <param name="lastFolder">The folder used last time, or null when there is none.</param>
        /// <param name="defaultFolder">The default folder, or null when none was set.</param>
        /// <returns>The folder where the file window starts.</returns>
        internal static string GetStartFolder(string? lastFolder, string? defaultFolder)
        {
            if (Directory.Exists(lastFolder))
            {
                return lastFolder;
            }

            return Directory.Exists(defaultFolder) ? defaultFolder : AppContext.BaseDirectory;
        }

        /// <summary>
        /// Scrolls a pane sideways by the amount a mouse wheel reported.
        /// </summary>
        /// <param name="pane">The pane to scroll.</param>
        /// <param name="wheelAmount">The amount to scroll. Positive moves to the right.</param>
        internal static void ScrollSideways(TextEditor pane, int wheelAmount)
        {
            pane.ScrollToHorizontalOffset(Math.Max(0, pane.HorizontalOffset + wheelAmount));
        }

        /// <summary>
        /// Changes which differences are ignored. When both panes have files, they are compared
        /// again without reading the disk. If that is cancelled or fails, the previous rules stay.
        /// </summary>
        /// <param name="newRules">The rules to use.</param>
        /// <returns>A task that completes when the change finishes.</returns>
        internal async Task ChangeRulesAsync(ComparisonRules newRules)
        {
            if (this.isFileOperationRunning)
            {
                return;
            }

            FileSnapshot? leftFile = this.leftSnapshot;
            FileSnapshot? rightFile = this.rightSnapshot;

            if (leftFile is null || rightFile is null)
            {
                this.activeRules = newRules;
                this.UpdateFileControls();
                return;
            }

            await this.RunFileOperationAsync(
                "Rule change",
                async token =>
                {
                    ComparisonResults results = await Task.Run(
                        () => this.fileComparer.CompareText(leftFile.Text, rightFile.Text, newRules, token),
                        token);

                    token.ThrowIfCancellationRequested();

                    this.activeRules = newRules;
                    this.DisplayComparisonResults(results);
                },
                ex =>
                {
                    this.ShowFileError(
                        $"{leftFile.FilePath}\n{rightFile.FilePath}",
                        "compare the files with the new rules",
                        ex.Message);
                });
        }

        /// <summary>
        /// Loads a file into the pane and shows it after any comparison succeeds. Open uses this
        /// after the picker closes, and tests call it directly with a path.
        /// </summary>
        /// <param name="paneSelection">The pane that receives the file.</param>
        /// <param name="filePath">The full path of the file to load.</param>
        /// <returns>A task that completes when the load finishes.</returns>
        internal async Task LoadFileAsync(
            PaneSelection paneSelection,
            string filePath)
        {
            if (this.isFileOperationRunning)
            {
                return;
            }

            await this.RunFileOperationAsync(
                "Open",
                async token =>
                {
                    FileSnapshot snapshot =
                        await this.textFileReader.ReadAsync(filePath, token);

                    FileSnapshot? proposedLeft =
                        paneSelection == PaneSelection.Left ? snapshot : this.leftSnapshot;
                    FileSnapshot? proposedRight =
                        paneSelection == PaneSelection.Right ? snapshot : this.rightSnapshot;

                    ComparisonResults? results = null;
                    if (proposedLeft is not null && proposedRight is not null)
                    {
                        results = await Task.Run(
                            () => this.fileComparer.CompareText(proposedLeft.Text, proposedRight.Text, this.activeRules, token),
                            token);
                    }

                    token.ThrowIfCancellationRequested();

                    this.leftSnapshot = proposedLeft;
                    this.rightSnapshot = proposedRight;
                    this.LastFileFolder = Path.GetDirectoryName(filePath);
                    this.ShowFileInPane(paneSelection, snapshot);

                    if (results is null)
                    {
                        this.ComparisonStatus.Text = "Open two files to compare.";
                    }
                    else
                    {
                        this.DisplayComparisonResults(results);
                    }
                },
                ex =>
                {
                    if (ex is ComparisonLimitExceededException)
                    {
                        this.ShowFileError(
                            filePath,
                            "compare the selected file with the other pane",
                            ex.Message);
                    }
                    else
                    {
                        this.ShowFileError(
                            filePath,
                            "open the file",
                            FileErrorMessages.GetRecoveryInstruction(ex, false));
                    }
                });
        }

        /// <summary>
        /// Loads the comparison rules from a settings file and compares the open files again. When
        /// the file cannot be used, the current rules stay. The window and automatic saving stay as
        /// they are.
        /// </summary>
        /// <param name="filePath">The full path of the settings file.</param>
        /// <returns>A task that completes when the rules are applied.</returns>
        internal async Task LoadSettingsAsync(string filePath)
        {
            if (this.isFileOperationRunning)
            {
                return;
            }

            AppSettings settings;

            try
            {
                settings = SettingsFile.Load(filePath);
            }
            catch (Exception ex) when (
                ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                this.ShowFileError(
                    filePath,
                    "load the settings",
                    "The file is damaged or cannot be read. The current settings have not changed.");
                return;
            }

            this.LastSettingsFolder = Path.GetDirectoryName(filePath);
            this.ShowSettingsMessage("Settings loaded.");
            await this.ChangeRulesAsync(settings.Rules);
        }

        /// <summary>
        /// Selects the next or previous difference block and scrolls both panes to it. Navigation
        /// wraps at either end of the comparison.
        /// </summary>
        /// <param name="direction">Use 1 for next or -1 for previous.</param>
        internal void MoveToDifference(int direction)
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

            DifferenceBlock block =
                this.differenceBlocks[this.currentDifferenceIndex];

            // While the panes scroll together, move only one that has lines in this block. The
            // other pane follows it.
            bool scrollTogether = this.scrollSynchronizer.IsEnabled;
            if (!scrollTogether || block.OriginalLineCount > 0)
            {
                this.LeftFileContents.ScrollToLine(
                    Math.Min(block.OriginalStartIndex + 1, this.LeftFileContents.Document.LineCount));
            }

            if (!scrollTogether || block.OriginalLineCount == 0)
            {
                this.RightFileContents.ScrollToLine(
                    Math.Min(block.NewStartIndex + 1, this.RightFileContents.Document.LineCount));
            }

            this.leftBackgroundRenderer.SelectedBlock =
               (block.OriginalStartIndex + 1, block.OriginalLineCount);
            this.rightBackgroundRenderer.SelectedBlock =
                (block.NewStartIndex + 1, block.NewLineCount);

            this.LeftFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);
            this.RightFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);
            this.UpdateDifferenceNavigation();
            Announce(this.DifferencePosition);
        }

        /// <summary>
        /// Loads the file whose path was typed or pasted. A folder's path opens the file picker in
        /// that folder.
        /// </summary>
        /// <param name="paneSelection">The pane that receives the file.</param>
        /// <param name="typedPath">The typed path, which may have quotes around it.</param>
        /// <returns>A task that completes when the file is loaded or the path is rejected.</returns>
        internal async Task OpenTypedPathAsync(PaneSelection paneSelection, string typedPath)
        {
            // Explorer's Copy as path puts quotes around the path.
            string path = typedPath.Trim().Trim('"').Trim();

            if (this.isFileOperationRunning || path.Length == 0)
            {
                return;
            }

            if (!Path.IsPathFullyQualified(path))
            {
                this.ShowFileError(
                    path,
                    "open the file",
                    @"Enter the full path, such as C:\Projects\example.txt.");
                return;
            }

            // Checking a folder on a network drive can be slow, so keep the window responsive.
            bool isFolder = await Task.Run(() => Directory.Exists(path));

            if (isFolder)
            {
                string pickerTitle = paneSelection == PaneSelection.Left
                    ? "Open left file"
                    : "Open right file";
                await this.OpenFileAsync(paneSelection, pickerTitle, path);
            }
            else
            {
                await this.LoadFileAsync(paneSelection, Path.GetFullPath(path));
            }
        }

        /// <summary>
        /// Reloads each loaded file from disk. When both panes have files, they are compared again.
        /// The panes change only after everything succeeds.
        /// </summary>
        /// <returns>A task that completes when the refresh finishes.</returns>
        internal async Task RefreshFilesAsync()
        {
            FileSnapshot? leftFile = this.leftSnapshot;
            FileSnapshot? rightFile = this.rightSnapshot;

            if (this.isFileOperationRunning ||
                (leftFile is null && rightFile is null))
            {
                return;
            }

            string pathBeingRead = string.Empty;

            await this.RunFileOperationAsync(
                "Refresh",
                async token =>
                {
                    FileSnapshot? newLeftSnapshot = null;
                    if (leftFile is not null)
                    {
                        pathBeingRead = leftFile.FilePath;
                        newLeftSnapshot =
                            await this.textFileReader.ReadAsync(leftFile.FilePath, token);
                    }

                    FileSnapshot? newRightSnapshot = null;
                    if (rightFile is not null)
                    {
                        pathBeingRead = rightFile.FilePath;
                        newRightSnapshot =
                            await this.textFileReader.ReadAsync(rightFile.FilePath, token);
                    }

                    ComparisonResults? results = null;
                    if (newLeftSnapshot is not null && newRightSnapshot is not null)
                    {
                        results = await Task.Run(
                            () => this.fileComparer.CompareText(newLeftSnapshot.Text, newRightSnapshot.Text, this.activeRules, token),
                            token);
                    }

                    token.ThrowIfCancellationRequested();

                    this.leftSnapshot = newLeftSnapshot;
                    this.rightSnapshot = newRightSnapshot;
                    this.ShowFileInPane(PaneSelection.Left, newLeftSnapshot);
                    this.ShowFileInPane(PaneSelection.Right, newRightSnapshot);

                    if (results is null)
                    {
                        this.ComparisonStatus.Text = "Open two files to compare.";
                    }
                    else
                    {
                        this.DisplayComparisonResults(results);
                    }
                },
                ex =>
                {
                    if (ex is ComparisonLimitExceededException)
                    {
                        this.ShowFileError(
                            $"{leftFile?.FilePath}\n{rightFile?.FilePath}",
                            "refresh the comparison",
                            ex.Message);
                    }
                    else
                    {
                        this.ShowFileError(
                            pathBeingRead,
                            "reload the file",
                            FileErrorMessages.GetRecoveryInstruction(ex, true));
                    }
                });
        }

        /// <summary>
        /// Saves the current settings to a file and shows whether it worked.
        /// </summary>
        /// <param name="filePath">The full path of the settings file.</param>
        /// <param name="rulesOnly">
        /// True to save only the comparison rules, or false to save the window layout and automatic
        /// saving too.
        /// </param>
        internal void SaveSettings(string filePath, bool rulesOnly)
        {
            try
            {
                if (rulesOnly)
                {
                    SettingsFile.SaveRules(filePath, this.activeRules);
                    this.LastSettingsFolder = Path.GetDirectoryName(filePath);
                }
                else
                {
                    SettingsFile.Save(filePath, this.GetSettings());
                }

                this.ShowSettingsMessage("Settings saved.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                this.ShowFileError(
                    filePath,
                    "save the settings",
                    "Check that the file can be changed, then try again.");
            }
        }

        /// <summary>
        /// Exchanges the left and right files. When both panes have files, the comparison is
        /// recomputed in the new direction. When only one pane has a file, it moves to the other
        /// pane. Files on disk are not read or changed.
        /// </summary>
        /// <returns>A task that completes when the swap finishes.</returns>
        internal async Task SwapFilesAsync()
        {
            if (this.isFileOperationRunning ||
                (this.leftSnapshot is null && this.rightSnapshot is null))
            {
                return;
            }

            FileSnapshot? newLeftSnapshot = this.rightSnapshot;
            FileSnapshot? newRightSnapshot = this.leftSnapshot;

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

            int differenceToRestore = -1;

            await this.RunFileOperationAsync(
                "Swap",
                async token =>
                {
                    ComparisonResults results = await Task.Run(
                        () => this.fileComparer.CompareText(newLeftSnapshot.Text, newRightSnapshot.Text, this.activeRules, token),
                        token);

                    token.ThrowIfCancellationRequested();

                    this.leftSnapshot = newLeftSnapshot;
                    this.rightSnapshot = newRightSnapshot;
                    this.ShowFileInPane(PaneSelection.Left, newLeftSnapshot);
                    this.ShowFileInPane(PaneSelection.Right, newRightSnapshot);
                    differenceToRestore = this.currentDifferenceIndex;
                    this.DisplayComparisonResults(results);
                },
                ex =>
                {
                    this.ShowFileError(
                        $"{newLeftSnapshot.FilePath}\n{newRightSnapshot.FilePath}",
                        "compare the swapped files",
                        ex.Message);
                });

            if (differenceToRestore >= 0 &&
                differenceToRestore < this.differenceBlocks.Count)
            {
                this.currentDifferenceIndex = differenceToRestore - 1;
                this.MoveToDifference(1);
            }
        }

        /// <summary>
        /// Restores the settings saved in a file and saves them there again when the window closes.
        /// Call this before the window is shown. When the file is missing or cannot be used, the
        /// window keeps its defaults.
        /// </summary>
        /// <param name="filePath">The full path of the settings file.</param>
        internal void UseSettingsFile(string filePath)
        {
            this.settingsPath = filePath;

            try
            {
                AppSettings settings = SettingsFile.Load(filePath);

                this.saveSettingsAutomatically = settings.SaveAutomatically;
                this.SaveSettingsAutomaticallyMenuItem.IsChecked = settings.SaveAutomatically;
                this.activeRules = settings.Rules;
                this.DefaultFolder = settings.DefaultFolder;
                this.LastFileFolder = settings.LastFileFolder;
                this.LastSettingsFolder = settings.LastSettingsFolder;
                this.RestoreLayout(settings);
                this.ShowActiveRules();
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                // Nothing has been saved yet, so this is the first run.
            }
            catch (Exception ex) when (
                ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                this.ComparisonStatus.Text =
                    "The saved settings could not be read, so the defaults are used. Open two files to compare.";
            }
        }

        /// <summary>
        /// Saves the settings when the window closes, if automatic saving is on.
        /// </summary>
        /// <param name="e">The event data.</param>
        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);

            if (this.settingsPath is null || !this.saveSettingsAutomatically)
            {
                return;
            }

            try
            {
                SettingsFile.Save(this.settingsPath, this.GetSettings());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The window still closes. The previous settings stay in the file.
            }
        }

        /// <summary>
        /// Starts listening for Windows messages once the window exists.
        /// </summary>
        /// <param name="e">The event data.</param>
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            HwndSource source = (HwndSource)PresentationSource.FromVisual(this);
            source.AddHook(this.HandleWindowMessage);
        }

        /// <summary>
        /// Asks a screen reader, such as Narrator, to read a text box without moving the focus.
        /// </summary>
        /// <param name="textBox">The text box to read.</param>
        private static void Announce(TextBox textBox)
        {
            AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(textBox);
            peer.RaiseNotificationEvent(
                AutomationNotificationKind.ActionCompleted,
                AutomationNotificationProcessing.MostRecent,
                textBox.Text,
                textBox.Name);
        }

        /// <summary>
        /// Uses the rules that are on in the Options menu.
        /// </summary>
        /// <param name="sender">The rule's menu item.</param>
        /// <param name="e">The click event data.</param>
        private async void ComparisonRule_Click(object sender, RoutedEventArgs e)
        {
            await this.ChangeRulesAsync(new ComparisonRules
            {
                IgnoreLeadingAndTrailingWhitespace = this.IgnoreOuterWhitespaceMenuItem.IsChecked,
                IgnoreAllWhitespace = this.IgnoreAllWhitespaceMenuItem.IsChecked,
                IgnoreCase = this.IgnoreCaseMenuItem.IsChecked,
                IgnoreLineEndings = this.IgnoreLineEndingsMenuItem.IsChecked,
                IgnoreMissingFinalLineEnding = this.IgnoreFinalLineEndingMenuItem.IsChecked,
            });
        }

        /// <summary>
        /// Checks whether a changed line has the same text on both sides, so that only its line
        /// ending differs. Text that the active rules ignore does not count.
        /// </summary>
        /// <param name="line">The changed line.</param>
        /// <returns>
        /// <see langword="true" /> when only the line ending differs; otherwise, <see
        /// langword="false" />.
        /// </returns>
        private bool DiffersOnlyInLineEnding(LineDifference line)
        {
            // These lengths leave out the line ending, so a change at or past them is in the ending.
            int leftLength =
                this.LeftFileContents.Document.GetLineByNumber(line.OriginalLineNumber).Length;
            int rightLength =
                this.RightFileContents.Document.GetLineByNumber(line.NewLineNumber).Length;

            return line.CharacterDifferences.Count > 0 &&
                line.CharacterDifferences.All(difference =>
                    difference.OriginalStartIndex >= leftLength &&
                    difference.NewStartIndex >= rightLength);
        }

        /// <summary>
        /// Displays the highlights and summary for a completed comparison.
        /// </summary>
        /// <param name="results">The completed comparison results.</param>
        private void DisplayComparisonResults(
            ComparisonResults results)
        {
            this.leftBackgroundRenderer.SelectedBlock = null;
            this.rightBackgroundRenderer.SelectedBlock = null;
            this.UpdateDifferenceBackgrounds(results);
            this.ShowGaps(results);
            this.scrollSynchronizer.AlignViews();
            this.differenceBlocks = results.DifferenceBlocks;
            this.currentDifferenceIndex = -1;
            this.UpdateDifferenceNavigation();

            if (results.AreIdentical)
            {
                bool isStoredDifferently =
                    this.leftSnapshot?.Metadata.EncodingName != this.rightSnapshot?.Metadata.EncodingName ||
                    this.leftSnapshot?.Metadata.HasByteOrderMark != this.rightSnapshot?.Metadata.HasByteOrderMark;

                this.lastComparisonSummary = isStoredDifferently
                    ? "Text is identical, but the files are not. Their encoding or BOM is different."
                    : "Text is identical.";
            }
            else if (results.AreEqualUnderRules)
            {
                this.lastComparisonSummary =
                    "Text is equal under the active rules, but not identical.";
            }
            else
            {
                this.lastComparisonSummary =
                    $"Files differ. Difference blocks: {this.differenceBlocks.Count}.";
            }

            this.ComparisonStatus.Text = this.lastComparisonSummary;
        }

        /// <summary>
        /// Turns every rule off, so ignored differences show again.
        /// </summary>
        /// <param name="sender">The Reset to Exact Comparison menu item.</param>
        /// <param name="e">The click event data.</param>
        private async void ExactComparison_Click(object sender, RoutedEventArgs e)
        {
            await this.ChangeRulesAsync(ComparisonRules.Exact);
        }

        /// <summary>
        /// Closes the window.
        /// </summary>
        /// <param name="sender">The Exit menu item.</param>
        /// <param name="e">The click event data.</param>
        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// Opens the typed path when Enter is pressed, or restores the loaded file's path when
        /// Escape is pressed.
        /// </summary>
        /// <param name="sender">The path text box that raised the event.</param>
        /// <param name="e">The keyboard event data.</param>
        private async void FilePath_KeyDown(object sender, KeyEventArgs e)
        {
            TextBox pathBox = (TextBox)sender;

            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                PaneSelection paneSelection = pathBox == this.LeftFilePath
                    ? PaneSelection.Left
                    : PaneSelection.Right;
                await this.OpenTypedPathAsync(paneSelection, pathBox.Text);
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                this.UpdateFilePathDisplay(pathBox);
                pathBox.SelectAll();
            }
        }

        /// <summary>
        /// Moves the focus to a path box on the first click, which selects its whole path so that
        /// pasting replaces it. Later clicks place the cursor as usual.
        /// </summary>
        /// <param name="sender">The path text box that was clicked.</param>
        /// <param name="e">The mouse event data.</param>
        private void FilePath_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            TextBox pathBox = (TextBox)sender;

            if (!pathBox.IsFocused)
            {
                e.Handled = true;
                pathBox.Focus();
            }
        }

        /// <summary>
        /// Updates the path when its box resizes, gains focus or loses focus. Losing focus discards
        /// a typed path that was not opened.
        /// </summary>
        /// <param name="sender">The path text box that raised the event.</param>
        /// <param name="e">The event data.</param>
        private void FilePathDisplay_Changed(object sender, RoutedEventArgs e)
        {
            TextBox pathBox = (TextBox)sender;

            // Resizing the window must not replace a path that is being typed.
            if (e is SizeChangedEventArgs && pathBox.IsFocused)
            {
                return;
            }

            this.UpdateFilePathDisplay(pathBox);

            if (pathBox.IsFocused)
            {
                pathBox.SelectAll();
            }
        }

        /// <summary>
        /// Collects the current window layout, rules and last folders, ready to save.
        /// </summary>
        /// <returns>The current settings.</returns>
        private AppSettings GetSettings()
        {
            // While the window is maximized or minimized, use the size and position it returns to.
            Rect bounds = this.WindowState == WindowState.Normal
                ? new Rect(this.Left, this.Top, this.Width, this.Height)
                : this.RestoreBounds;

            double leftWidth = this.LeftPaneColumn.Width.Value;
            double rightWidth = this.RightPaneColumn.Width.Value;

            // A window that was never shown has no position yet.
            bool hasPosition = double.IsFinite(bounds.Left) && double.IsFinite(bounds.Top);

            return new AppSettings
            {
                DefaultFolder = this.DefaultFolder,
                IsWindowMaximized = this.WindowState == WindowState.Maximized,
                LastFileFolder = this.LastFileFolder,
                LastSettingsFolder = this.LastSettingsFolder,
                LeftPaneShare = leftWidth / (leftWidth + rightWidth),
                Rules = this.activeRules,
                SaveAutomatically = this.saveSettingsAutomatically,
                WindowHeight = hasPosition ? bounds.Height : null,
                WindowLeft = hasPosition ? bounds.Left : null,
                WindowTop = hasPosition ? bounds.Top : null,
                WindowWidth = hasPosition ? bounds.Width : null,
            };
        }

        /// <summary>
        /// Scrolls the pane under the mouse when the wheel moves sideways. WPF has no event for
        /// this, so the Windows message is handled directly.
        /// </summary>
        /// <param name="windowHandle">The window that received the message.</param>
        /// <param name="message">The message number.</param>
        /// <param name="firstValue">The wheel amount, stored in the upper half of the number.</param>
        /// <param name="secondValue">The mouse position, which isn't needed here.</param>
        /// <param name="handled">Set to <see langword="true" /> when the message was used.</param>
        /// <returns>Zero, which tells Windows the message needs no other result.</returns>
        private nint HandleWindowMessage(
            nint windowHandle,
            int message,
            nint firstValue,
            nint secondValue,
            ref bool handled)
        {
            if (message == HorizontalWheelMessage)
            {
                // Shifting right by 16 bits leaves the upper half, which can be negative.
                int wheelAmount = (short)(firstValue >> 16);

                if (this.LeftFileContents.IsMouseOver)
                {
                    ScrollSideways(this.LeftFileContents, wheelAmount);
                    handled = true;
                }
                else if (this.RightFileContents.IsMouseOver)
                {
                    ScrollSideways(this.RightFileContents, wheelAmount);
                    handled = true;
                }
            }

            return 0;
        }

        /// <summary>
        /// Lets the user choose a settings file to load.
        /// </summary>
        /// <param name="sender">The Load Settings menu item.</param>
        /// <param name="e">The click event data.</param>
        private async void LoadSettings_Click(object sender, RoutedEventArgs e)
        {
            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Load settings",
                Filter = "Settings files (*.json)|*.json|All files (*.*)|*.*",
                CheckFileExists = true,
                InitialDirectory = GetStartFolder(this.LastSettingsFolder, this.DefaultFolder),
            };

            if (picker.ShowDialog(this) == true)
            {
                await this.LoadSettingsAsync(picker.FileName);
            }
        }

        /// <summary>
        /// Handles the window's keyboard shortcuts.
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
                return;
            }

            if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                await this.OpenFileAsync(PaneSelection.Left, "Open left file");
                return;
            }

            if (e.Key == Key.O &&
                Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                e.Handled = true;
                await this.OpenFileAsync(PaneSelection.Right, "Open right file");
            }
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
        /// Opens a file picker and loads the selected file into the pane.
        /// </summary>
        /// <param name="paneSelection">The pane that receives the file.</param>
        /// <param name="pickerTitle">The title of the file picker.</param>
        /// <param name="startFolder">
        /// The folder where the picker starts, or null for the last folder used.
        /// </param>
        /// <returns>A task that completes when the file-opening operation finishes.</returns>
        private async Task OpenFileAsync(
            PaneSelection paneSelection,
            string pickerTitle,
            string? startFolder = null)
        {
            if (this.isFileOperationRunning)
            {
                return;
            }

            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Title = pickerTitle,
                CheckFileExists = true,
                InitialDirectory = startFolder ??
                    GetStartFolder(this.LastFileFolder, this.DefaultFolder),
            };

            if (picker.ShowDialog(this) != true)
            {
                return;
            }

            await this.LoadFileAsync(paneSelection, picker.FileName);
        }

        /// <summary>
        /// Opens the file picker for the left pane.
        /// </summary>
        /// <param name="sender">The button that raised the event.</param>
        /// <param name="e">The click event data.</param>
        private async void OpenLeft_Click(object sender, RoutedEventArgs e)
        {
            await this.OpenFileAsync(PaneSelection.Left, "Open left file");
        }

        /// <summary>
        /// Opens the right-side file.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The event data.</param>
        private async void OpenRight_Click(object sender, RoutedEventArgs e)
        {
            await this.OpenFileAsync(PaneSelection.Right, "Open right file");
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
        /// Reloads the loaded files when the Refresh button or menu item is clicked.
        /// </summary>
        /// <param name="sender">The button that raised the event.</param>
        /// <param name="e">The click event data.</param>
        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await this.RefreshFilesAsync();
        }

        /// <summary>
        /// Restores the window's size and position and the splitter. A position that no connected
        /// monitor shows is left out, so Windows chooses one that can be seen.
        /// </summary>
        /// <param name="settings">The settings to restore.</param>
        private void RestoreLayout(AppSettings settings)
        {
            if (settings.WindowWidth is double width && settings.WindowHeight is double height)
            {
                this.Width = Math.Clamp(
                    width,
                    this.MinWidth,
                    Math.Max(this.MinWidth, SystemParameters.VirtualScreenWidth));
                this.Height = Math.Clamp(
                    height,
                    this.MinHeight,
                    Math.Max(this.MinHeight, SystemParameters.VirtualScreenHeight));
            }

            // Check the middle of the title bar, because that is where the window can be dragged.
            if (settings.WindowLeft is double left &&
                settings.WindowTop is double top &&
                ScreenPosition.IsOnMonitor(
                    left + (this.Width / 2),
                    top + (SystemParameters.CaptionHeight / 2),
                    VisualTreeHelper.GetDpi(this)))
            {
                this.Left = left;
                this.Top = top;
            }

            if (settings.IsWindowMaximized)
            {
                // Wait until the window exists. Maximizing it sooner always uses the main monitor.
                this.SourceInitialized += (sender, e) => this.WindowState = WindowState.Maximized;
            }

            if (settings.LeftPaneShare > 0 && settings.LeftPaneShare < 1)
            {
                this.LeftPaneColumn.Width = new GridLength(settings.LeftPaneShare, GridUnitType.Star);
                this.RightPaneColumn.Width = new GridLength(1 - settings.LeftPaneShare, GridUnitType.Star);
            }
        }

        /// <summary>
        /// Runs a file operation with the busy state, Escape cancellation and error handling that
        /// Open, Refresh and Swap share.
        /// </summary>
        /// <param name="operationName">The name shown if the operation is cancelled, such as "Open".</param>
        /// <param name="operation">The work to run. It receives the token that Escape cancels.</param>
        /// <param name="showError">Shows a file or comparison error for this operation.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task RunFileOperationAsync(
            string operationName,
            Func<CancellationToken, Task> operation,
            Action<Exception> showError)
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            CancellationToken token = cancellation.Token;
            this.fileOperationCancellation = cancellation;
            this.isFileOperationRunning = true;
            this.UpdateFileControls();

            try
            {
                await operation(token);
                Announce(this.ComparisonStatus);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                this.ComparisonStatus.Text = this.lastComparisonSummary is null
                    ? $"{operationName} cancelled."
                    : $"{operationName} cancelled. Showing previous comparison. {this.lastComparisonSummary}";
                Announce(this.ComparisonStatus);
            }
            catch (Exception ex) when (
                ex is ComparisonLimitExceededException or IOException or
                UnauthorizedAccessException or DecoderFallbackException or
                NotSupportedException)
            {
                showError(ex);
            }
            finally
            {
                this.fileOperationCancellation = null;
                this.isFileOperationRunning = false;
                this.UpdateFileControls();
            }
        }

        /// <summary>
        /// Lets the user choose a file to save the comparison rules in.
        /// </summary>
        /// <param name="sender">The Save Settings As menu item.</param>
        /// <param name="e">The click event data.</param>
        private void SaveSettingsAs_Click(object sender, RoutedEventArgs e)
        {
            var picker = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Save settings as",
                Filter = "Settings files (*.json)|*.json|All files (*.*)|*.*",
                FileName = "CodeDiff Studio settings.json",
                InitialDirectory = GetStartFolder(this.LastSettingsFolder, this.DefaultFolder),
            };

            if (picker.ShowDialog(this) == true)
            {
                this.SaveSettings(picker.FileName, true);
            }
        }

        /// <summary>
        /// Turns automatic saving on or off, and saves the settings so the choice is remembered.
        /// </summary>
        /// <param name="sender">The Save Settings Automatically menu item.</param>
        /// <param name="e">The click event data.</param>
        private void SaveSettingsAutomatically_Click(object sender, RoutedEventArgs e)
        {
            this.saveSettingsAutomatically = this.SaveSettingsAutomaticallyMenuItem.IsChecked;

            if (this.settingsPath is not null)
            {
                this.SaveSettings(this.settingsPath, false);
            }
        }

        /// <summary>
        /// Saves the settings right away.
        /// </summary>
        /// <param name="sender">The Save Settings Now menu item.</param>
        /// <param name="e">The click event data.</param>
        private void SaveSettingsNow_Click(object sender, RoutedEventArgs e)
        {
            if (this.settingsPath is not null)
            {
                this.SaveSettings(this.settingsPath, false);
            }
        }

        /// <summary>
        /// Shows the active rules near the result and as marks in the Options menu.
        /// </summary>
        private void ShowActiveRules()
        {
            this.IgnoreOuterWhitespaceMenuItem.IsChecked =
                this.activeRules.IgnoreLeadingAndTrailingWhitespace;
            this.IgnoreAllWhitespaceMenuItem.IsChecked = this.activeRules.IgnoreAllWhitespace;
            this.CompareAllWhitespaceMenuItem.IsChecked =
                !this.activeRules.IgnoreLeadingAndTrailingWhitespace &&
                !this.activeRules.IgnoreAllWhitespace;
            this.IgnoreCaseMenuItem.IsChecked = this.activeRules.IgnoreCase;
            this.IgnoreLineEndingsMenuItem.IsChecked = this.activeRules.IgnoreLineEndings;
            this.IgnoreFinalLineEndingMenuItem.IsChecked =
                this.activeRules.IgnoreMissingFinalLineEnding;

            List<string> ignored = new List<string>();

            if (this.activeRules.IgnoreLeadingAndTrailingWhitespace)
            {
                ignored.Add("leading and trailing whitespace");
            }

            if (this.activeRules.IgnoreAllWhitespace)
            {
                ignored.Add("all whitespace");
            }

            if (this.activeRules.IgnoreCase)
            {
                ignored.Add("case");
            }

            if (this.activeRules.IgnoreLineEndings)
            {
                ignored.Add("line endings");
            }

            if (this.activeRules.IgnoreMissingFinalLineEnding)
            {
                ignored.Add("missing final line ending");
            }

            this.ExactComparisonMenuItem.IsEnabled = ignored.Count > 0;
            this.ActiveRules.Text = ignored.Count == 0
                ? "Exact comparison"
                : $"Ignoring: {string.Join(", ", ignored)}";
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
            FileSnapshot? snapshot)
        {
            bool isLeftPane = paneSelection == PaneSelection.Left;
            string side = isLeftPane ? "Left" : "Right";
            TextBlock fileName = isLeftPane ? this.LeftFileName : this.RightFileName;
            TextBox pathBox = isLeftPane ? this.LeftFilePath : this.RightFilePath;
            TextBox fileDetails = isLeftPane ? this.LeftFileDetails : this.RightFileDetails;
            ICSharpCode.AvalonEdit.TextEditor fileContents =
                isLeftPane ? this.LeftFileContents : this.RightFileContents;

            if (snapshot is null)
            {
                fileContents.Text = string.Empty;
                fileName.Text = $"{side} · No file selected";
                pathBox.Tag = null;
                pathBox.Text = string.Empty;
                fileDetails.Text = string.Empty;
                fileDetails.Visibility = Visibility.Collapsed;
                return;
            }

            fileContents.Text = snapshot.Text;
            fileName.Text = $"{side} · {Path.GetFileName(snapshot.FilePath)}";
            pathBox.Tag = snapshot.FilePath;
            this.UpdateFilePathDisplay(pathBox);
            fileDetails.Text = FileMetadataDisplay.GetDisplayText(snapshot.Metadata);
            fileDetails.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// Shows gaps in both panes so matching lines stay level.
        /// </summary>
        /// <param name="results">The completed comparison results.</param>
        private void ShowGaps(ComparisonResults results)
        {
            IEnumerable<int?> leftLines = results.DisplayRows.Select(row => row.OriginalLineNumber);
            IEnumerable<int?> rightLines = results.DisplayRows.Select(row => row.NewLineNumber);

            // A file that ends with a line ending has one more empty line in the editor. When only
            // one file has it, the other pane needs a gap there to be equally tall.
            bool leftHasEmptyLastLine = this.LeftFileContents.Document.Lines[^1].Length == 0;
            bool rightHasEmptyLastLine = this.RightFileContents.Document.Lines[^1].Length == 0;

            if (leftHasEmptyLastLine && !rightHasEmptyLastLine)
            {
                rightLines = rightLines.Append(null);
            }
            else if (rightHasEmptyLastLine && !leftHasEmptyLastLine)
            {
                leftLines = leftLines.Append(null);
            }

            this.leftGapGenerator.ShowGaps(leftLines);
            this.rightGapGenerator.ShowGaps(rightLines);
        }

        /// <summary>
        /// Shows a message about the settings, followed by the current comparison result.
        /// </summary>
        /// <param name="message">The message to show.</param>
        private void ShowSettingsMessage(string message)
        {
            this.ComparisonStatus.Text =
                $"{message} {this.lastComparisonSummary ?? "Open two files to compare."}";
            Announce(this.ComparisonStatus);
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
        /// Turns synchronized scrolling on or off.
        /// </summary>
        /// <param name="sender">The menu item that raised the event.</param>
        /// <param name="e">The click event data.</param>
        private void SynchronizeScrolling_Click(object sender, RoutedEventArgs e)
        {
            this.scrollSynchronizer.IsEnabled = this.SynchronizeScrollingMenuItem.IsChecked;
        }

        /// <summary>
        /// Records which characters changed on each side of a changed line.
        /// </summary>
        /// <param name="line">The changed line.</param>
        private void UpdateCharacterRanges(LineDifference line)
        {
            List<TextSegment> leftRanges = new List<TextSegment>();
            List<TextSegment> rightRanges = new List<TextSegment>();

            foreach (CharacterDifference difference in line.CharacterDifferences)
            {
                if (difference.OriginalLength > 0)
                {
                    leftRanges.Add(new TextSegment
                    {
                        StartOffset = difference.OriginalStartIndex,
                        Length = difference.OriginalLength,
                    });
                }

                if (difference.NewLength > 0)
                {
                    rightRanges.Add(new TextSegment
                    {
                        StartOffset = difference.NewStartIndex,
                        Length = difference.NewLength,
                    });
                }
            }

            this.leftBackgroundRenderer.CharacterRanges[line.OriginalLineNumber] = leftRanges;
            this.rightBackgroundRenderer.CharacterRanges[line.NewLineNumber] = rightRanges;
        }

        /// <summary>
        /// Updates line backgrounds and symbols using the comparison results.
        /// </summary>
        /// <param name="results">The differences to highlight.</param>
        private void UpdateDifferenceBackgrounds(
            ComparisonResults results)
        {
            this.leftBackgroundRenderer.LineBackgrounds.Clear();
            this.rightBackgroundRenderer.LineBackgrounds.Clear();

            this.leftBackgroundRenderer.CharacterRanges.Clear();
            this.rightBackgroundRenderer.CharacterRanges.Clear();

            this.leftMarkerMargin.LineMarkers.Clear();
            this.rightMarkerMargin.LineMarkers.Clear();

            foreach (LineDifference line in results.LineDifferences)
            {
                switch (line.DifferenceType)
                {
                    case DifferenceType.Added:
                        this.rightBackgroundRenderer.LineBackgrounds[line.NewLineNumber] =
                            DifferenceBrushes.Added;

                        this.rightMarkerMargin.LineMarkers[line.NewLineNumber] =
                            DifferenceMarkerMargin.Added;
                        break;

                    case DifferenceType.Removed:
                        this.leftBackgroundRenderer.LineBackgrounds[line.OriginalLineNumber] =
                            DifferenceBrushes.Removed;

                        this.leftMarkerMargin.LineMarkers[line.OriginalLineNumber] =
                            DifferenceMarkerMargin.Removed;
                        break;

                    case DifferenceType.Modified:
                        this.leftBackgroundRenderer.LineBackgrounds[line.OriginalLineNumber] =
                            DifferenceBrushes.Modified;

                        this.rightBackgroundRenderer.LineBackgrounds[line.NewLineNumber] =
                            DifferenceBrushes.Modified;

                        string marker = this.DiffersOnlyInLineEnding(line)
                            ? DifferenceMarkerMargin.LineEnding
                            : DifferenceMarkerMargin.Modified;

                        this.leftMarkerMargin.LineMarkers[line.OriginalLineNumber] = marker;
                        this.rightMarkerMargin.LineMarkers[line.NewLineNumber] = marker;

                        this.UpdateCharacterRanges(line);
                        break;
                }
            }

            this.LeftFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);

            this.RightFileContents.TextArea.TextView.InvalidateLayer(
                ICSharpCode.AvalonEdit.Rendering.KnownLayer.Background);

            this.leftMarkerMargin.InvalidateVisual();
            this.rightMarkerMargin.InvalidateVisual();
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
            this.OptionsMenuItem.IsEnabled = canOpen;

            // Refresh and Swap both work with one file or two.
            bool hasFileReady =
                canOpen &&
                (this.leftSnapshot is not null || this.rightSnapshot is not null);

            this.RefreshButton.IsEnabled = hasFileReady;
            this.RefreshMenuItem.IsEnabled = hasFileReady;
            this.SwapButton.IsEnabled = hasFileReady;
            this.SwapMenuItem.IsEnabled = hasFileReady;

            this.ShowActiveRules();
            this.UpdateDifferenceNavigation();
        }

        /// <summary>
        /// Shows the full path for editing when focused, or shortens it to fit.
        /// </summary>
        /// <param name="pathBox">The text box containing the full path in its tag.</param>
        private void UpdateFilePathDisplay(TextBox pathBox)
        {
            // The tag is empty when the pane has no file.
            string fullPath = pathBox.Tag as string ?? string.Empty;

            string displayText = pathBox.IsFocused
                ? fullPath
                : FilePathDisplay.GetDisplayText(fullPath, pathBox);

            if (pathBox.Text != displayText)
            {
                pathBox.Text = displayText;
            }
        }

        /// <summary>
        /// Turns on the chosen whitespace item and turns the other two off. Choosing the one that
        /// is already on changes nothing.
        /// </summary>
        /// <param name="sender">The whitespace menu item.</param>
        /// <param name="e">The click event data.</param>
        private void WhitespaceChoice_Click(object sender, RoutedEventArgs e)
        {
            MenuItem choice = (MenuItem)sender;

            // WPF has already switched the item, so an item that was on is now off.
            if (!choice.IsChecked)
            {
                choice.IsChecked = true;
                return;
            }

            this.CompareAllWhitespaceMenuItem.IsChecked = choice == this.CompareAllWhitespaceMenuItem;
            this.IgnoreOuterWhitespaceMenuItem.IsChecked = choice == this.IgnoreOuterWhitespaceMenuItem;
            this.IgnoreAllWhitespaceMenuItem.IsChecked = choice == this.IgnoreAllWhitespaceMenuItem;
            this.ComparisonRule_Click(sender, e);
        }
    }
}
