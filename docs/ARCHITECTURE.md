# Application Architecture

This note records the current implementation. It was last brought up to
date for the settings file in v0.2 (#116). The v0.1 acceptance results are recorded in
issues #21 and #22.

## Project boundaries

- CodeDiffStudio: WPF application. Owns file selection, application
  state, error messages, and presentation of comparison results.
- CodeDiffStudio.Core: comparison contracts, models, limits, and services.
  Has no dependency on WPF.
- CodeDiffStudio.Tests: automated tests for Core behavior.
- CodeDiffStudio.UiTests: automated tests that create the real MainWindow
  on an STA thread. Can see the app's internal members through
  `InternalsVisibleTo`.

Dependency direction:

- WPF -> Core
- Tests -> Core
- UiTests -> WPF (and Core through it)
- Core does not reference WPF or either test project.

Shared build settings (nullable, implicit usings, StyleCop) live in
`Directory.Build.props`. Package versions live in
`Directory.Packages.props` (central package management).

## Contracts and data flow

1. MainWindow receives an ITextFileReader and an IFileComparer.
   The default constructor supplies TextFileReader and FileComparer.
2. ITextFileReader.ReadAsync loads a file without modifying it and
   returns an immutable FileSnapshot containing its path, text, and
   FileMetadata (encoding, BOM, and line-ending style).
3. IFileComparer.CompareText compares the loaded text on a worker thread
   and returns an immutable ComparisonResults containing:
   - LineDifferences: one entry per aligned line, with character
     differences for modified lines.
   - DifferenceBlocks: ordered groups of consecutive changed lines.
   - DisplayRows: aligned rows mapping display order to source lines.
4. MainWindow shows the text in read-only editor panes, highlights
   added, removed, and modified lines, and lets the user move between
   difference blocks.

The reader uses strict UTF-8 by default and selects strict UTF-8,
UTF-16, or UTF-32 when a recognized BOM is present. It skips the BOM
before decoding. Malformed or incomplete input raises
DecoderFallbackException.

## File operations in the WPF app

Open, Refresh, Swap, and changing a comparison rule are file operations.
Only one runs at a time: while one runs, Open, Refresh, Swap, the Options
menu, and difference navigation are disabled. All of them run through
`MainWindow.RunFileOperationAsync`, which:

1. Creates a cancellation source. Escape requests cancellation.
2. Runs the operation's work, which reads any files it needs (Open and
   Refresh only), compares on a worker thread with Task.Run, checks
   cancellation again, and only then replaces the snapshots, pane
   contents, headers, paths, highlights, and status.
3. Reports cancellation, passes expected file and comparison errors back
   to the operation to describe, and always clears the busy state.

A cancelled or failed operation leaves the previous comparison on screen
and reports the result in the status box. `Helpers/FileErrorMessages`
chooses the recovery advice for Open and Refresh errors, and
`Helpers/FilePathDisplay` shortens long paths in the pane headers.
`Helpers/FileMetadataDisplay` describes a file's encoding and line endings.

A path can also be typed or pasted into a pane's path box. Enter calls
`MainWindow.OpenTypedPathAsync`, which removes surrounding quotes, asks for
a full path when it gets a partial one, opens the file picker for a folder
and otherwise loads the file the same way as Open. The box's `Tag` always
holds the loaded file's path. Escape, or leaving the box without pressing
Enter, shows that path again, so the box never keeps the name of a file
that is not loaded. A path to a Windows device, such as `\\.\NUL`, is
reported like any other file that cannot be read.

The status box and the difference position are announced to screen readers
through `MainWindow.Announce`, which raises a UI Automation notification.
It runs when an operation completes or is cancelled and when F7 moves to a
difference. Errors move the keyboard focus to the status box instead, so
they are not announced a second time.

The splitter between the panes resizes them by mouse or with the arrow
keys. Each pane's column has a minimum width, so neither can be hidden.

`Themes/DesignSystem.xaml` holds the window's colors, fonts and control
styles from the CodeDiff Studio design system. `MainWindow` merges it into
its own resources, so the window and the UI tests get the same styles.
Difference highlight colors stay in `Rendering/DifferenceBrushes`.

`Rendering/LineDifferenceBackgroundRenderer` draws the highlights behind
each pane's text: first the line background, then the changed characters
of modified lines on top. It widens each changed range to whole
characters, because part of an emoji or an accented letter has no width to
draw. When a line ending differs, it draws ↵ on the same color at the end
of the line, so it does not look like a changed space. On the longest line
the editor may not scroll far enough to show all of that mark. The text
itself is never changed.

`Rendering/DifferenceMarkerMargin` is a narrow column beside each pane's
line numbers. It shows + for added, − for removed and ~ for changed lines,
so the kind of difference does not depend on color alone, and the symbol
stays when a selected line changes color. A changed line whose text is the
same, apart from anything the active rules ignore, shows ↵ instead of ~ in
both panes, because only its line ending differs. The legend beside the difference
buttons explains the symbols and colors. It reads its colors from
`DifferenceBrushes`, which is public because XAML can only read public
members.

Where only one file has lines, the other pane shows a gap so matching
lines stay level. `Rendering/AlignmentGapGenerator` finds the gaps from
DisplayRows, and `Rendering/AlignmentGapElement` makes the next line
taller, or the last line when nothing follows. The document text stays
exactly the file's text, so gaps have no line numbers and are never
copied. The editor assumes that lines it has not shown yet have the normal
height, so the generator measures every line that has a gap or just lost
one. Gaps are gray, with stripes beside them that show whether the other
file has added (green) or removed (red) lines. A text selection on a line
with a gap also covers the gap, because AvalonEdit draws it.

`Rendering/ScrollSynchronizer` keeps both panes at the same scroll
position. The pane that scrolled last leads and the other follows; a flag
stops the follower's own scroll event from starting another move. This
relies on both panes being equally tall, so the gaps also cover a final
empty line that only one file has, and both panes always show a horizontal
scroll bar. Sideways, AvalonEdit lets a pane scroll only as far as its
longest visible line, so a pane with shorter lines waits at its end
without pulling the other back. View > Synchronized Scrolling turns this
off and on for the session; turning it on lines the panes up again. While
it is on, difference navigation scrolls only a pane that has lines in the
block. WPF has no event for a mouse wheel that moves sideways, so
MainWindow handles that Windows message itself.

The editor panes are read-only. Inside a pane, Tab is AvalonEdit's
indent key, so it does not move focus; Ctrl+Tab and Ctrl+Shift+Tab leave
the pane. The editor controls themselves are not tab stops, so focus goes
straight to their text areas and backward navigation does not bounce
back in. While a pane has keyboard focus, its border is thicker, its file
label is underlined, and a hint at the right end of the menu row names the
keys that leave the pane. These are XAML triggers in `MainWindow.xaml`.
Tab and Ctrl+Tab skip the menu bar; Alt, F10 and the menu access keys
open it.

- Open replaces one pane's file. With only one file loaded, nothing is
  compared.
- Refresh reloads each loaded file from disk. With both files loaded it
  compares them again; with only one, nothing is compared.
- Swap exchanges the loaded snapshots without reading the disk. With both
  files loaded it compares in the new direction and keeps the selected
  difference block. With one file loaded it moves that file to the other
  pane and resets the original pane.
- Changing a rule in the Options menu compares the loaded snapshots again
  without reading the disk. With fewer than two files loaded, the rule is
  kept for the next comparison.

`MainWindow.activeRules` holds the rules for the result on screen, and
Open, Refresh and Swap use them too. It changes only after a comparison
succeeds, so a cancelled or failed rule change keeps the previous rules.
`ShowActiveRules` sets the menu's marks and the line above the result from
that field. Reset to Exact Comparison turns every rule off and is disabled
when none is on. The rules are saved with the other settings.

Whitespace is a choice of three items, because ignoring all whitespace
already covers the start and end of a line. `WhitespaceChoice_Click` keeps
exactly one of them on, and choosing it again changes nothing. These items
show a dot (`ChoiceMenuItemStyle`), and items that turn on and off by
themselves show a check mark (`CheckMenuItemStyle`). Both styles are in
`Themes/DesignSystem.xaml` and share one template.

The result has three wordings: "Text is identical.", "Text is equal under
the active rules, but not identical." and "Files differ." with the number of
difference blocks. The first two say "text" because files with the same text
can still have different bytes, for example a different encoding. When the
encoding or BOM differs, the identical result says so.

Each pane shows its file's encoding, BOM and line endings under the path.
`ShowFileInPane` sets that text from the snapshot's FileMetadata, so it changes
together with the file and stays the same when a file cannot be read.
`FileMetadataDisplay` chooses the words.

## Settings

`AppSettings` in Core holds what the app keeps between runs: the window's
size, position and maximized state, the splitter position, the active rules,
whether to save automatically, and the folders below. It never holds file
text. `SettingsFile` saves and loads it as readable JSON at
`%LOCALAPPDATA%\CodeDiff Studio\settings.json`. A save writes a temporary file
first, so a failed save leaves the previous settings whole. A missing setting
gets its default and an unknown one is ignored, so a file from a newer version
still loads.

`App.OnStartup` creates the window and calls `UseSettingsFile` before showing
it. A window created without that call has no settings file and never saves, so
the UI tests cannot touch the real one. A missing, damaged or unreadable file
never stops the app: the defaults are used, and a damaged or unreadable file is
reported in the status box.

`Helpers/ScreenPosition` checks that the middle of the title bar would be on a
connected monitor. If not, Windows chooses the position. A maximized window is
maximized only once it exists, because doing it sooner always uses the main
monitor.

The settings are saved when the window closes. Stopping the app from the
debugger skips that. The Options menu adds:

- Save Settings Automatically: on by default. When it is off, closing does not
  save. Clicking it also saves right away, so the choice is remembered.
- Save Settings Now: saves everything to the app's own settings file.
- Save Settings As and Load Settings: use a file the user chooses and handle
  only the comparison rules, so loading never moves the window. Loading compares
  the open files again. An unusable file shows a message and changes nothing.

`MainWindow.GetStartFolder` chooses where a file window starts: the last folder
used, then `DefaultFolder` from the settings file, then the folder the app runs
from. A folder that is blank or gone is skipped. Open and the settings commands
each remember their own last folder. `DefaultFolder` has no menu command; it is
changed in the settings file while the app is closed.

## Limits

ComparisonLimits defines every size limit once:

- MaximumFileBytes: 1 MiB per file, checked before decoding.
- MaximumLineLength: 65,536 UTF-16 code units per decoded line,
  excluding its line ending.
- MaximumLineMatchingCells: 25,010,001 cells for the line-matching table,
  which allows 5,000 lines in each file. Larger pairs are rejected.
- MaximumCharacterMatchingCells: 1,000,000 cells for each changed line's
  character table. Longer lines fall back to one changed range found from
  the matching prefix and suffix.

Ordinally identical text skips the line-matching table. See
COMPARISON_LIMITS_VERIFICATION.md for measurements.

## Comparison behavior

FileComparer aligns lines using longest common subsequence matching,
then finds changed UTF-16 ranges within modified lines. Line and
character matching use separate tables; they are expected to diverge as
comparison features grow. By default, comparison is exact and preserves
CRLF, LF, CR, and final-newline differences.

ComparisonRules lists the differences a comparison ignores. Every rule is
off by default, and `ComparisonRules.Exact` is the set with none on. Pass
rules to CompareText to use them. The window offers them in the Options menu.

- IgnoreLeadingAndTrailingWhitespace: whitespace at the start and end of a
  line.
- IgnoreAllWhitespace: whitespace anywhere in a line. When both whitespace
  rules are on, this one decides.
- IgnoreCase: uppercase and lowercase letters are equal. It uses the
  invariant culture, so Windows language settings do not change the answer.
- IgnoreLineEndings: CRLF, LF and CR are equal.
- IgnoreMissingFinalLineEnding: it does not matter if only one file ends
  with a line ending.

The whitespace rules never cover line endings, and no rule ignores a blank
line that only one file has.

For each line, ComparableLine holds the text left after the rules are
applied and the source position of each remaining character. FileComparer
compares that text, then converts changed ranges back to source positions,
leaving out ignored characters. Results always hold the original text and
line numbers.

`ComparisonResults.AreIdentical` means the text is exactly equal.
`AreEqualUnderRules` means no differences remain after the rules are
applied.

Comparison methods accept an optional CancellationToken and check it
during processing. Cancellation throws OperationCanceledException.

## Failure contracts

Core uses typed .NET exceptions:

- ArgumentNullException: the file path is null.
- ArgumentException: the file path is empty or whitespace.
- IOException and its subclasses: file-reading failures, including
  missing files or directories, TextFileSizeLimitExceededException, and
  TextFileLineLengthLimitExceededException.
- UnauthorizedAccessException: access to the file is denied.
- DecoderFallbackException: the text is invalid for its encoding.
- ComparisonLimitExceededException: the inputs are too large to compare.
- OperationCanceledException: a read or comparison is cancelled.

ITextFileReader documents the file-reading exception contract.
IFileComparer documents comparison cancellation.

The WPF layer catches each of these expected failures, names the
affected file, gives a recovery instruction, and keeps the previous
comparison. Programming errors and unexpected exceptions are not
converted into ordinary file-access messages.

## Test ownership

- TextFileReaderTests: file loading, encodings, limits, and snapshots.
- FileComparerTests: line comparison and line-ending behavior.
- FileComparerValidationTests: invalid comparison inputs and limits.
- FileComparerCancellationTests: cancellation contracts.
- ComparisonRulesTests: each ignore rule alone and combined, Unicode case
  matching, language settings, highlighting inside changed lines, limits and
  cancellation with rules on.
- FileComparerSummaryTests: changed-line and block summaries.
- CharacterDifferenceTests: character ranges within modified lines.
- DifferenceBlockTests: grouping changed lines into blocks.
- DisplayRowTests: mapping results to aligned display rows.
- ComparisonIntegrityTests: source files are unchanged by loading and
  comparing.
- ComparisonResultsTests: result summary behavior.
- SettingsFileTests: saving and loading every setting; missing, damaged, partial
  and newer files; a failed save keeps the previous file; and only known settings
  are written.
- MainWindowSettingsTests (UiTests): the window, splitter and rules come back; a
  position outside every monitor and impossible sizes are corrected; bad files do
  not stop the window; automatic saving off and on; and loading changes only the
  rules.
- MainWindowStartFolderTests (UiTests): the last folders are remembered
  separately and come back, and the order of last, default and app folder.
- MainWindowStartupTests (UiTests): command availability and empty panes
  in a new window.
- MainWindowSwapTests (UiTests): Swap with no files, one file, two files,
  a selected difference and a load in progress; source files unchanged.
- MainWindowNavigationTests (UiTests): Next and Previous selection,
  wrapping, the position text, and disabled navigation without a
  comparison or with identical files.
- MainWindowRefreshTests (UiTests): when Refresh is available, reloading
  one or two changed files, and keeping the previous text and comparison
  when a file is missing.
- MainWindowErrorTests (UiTests): missing, invalid-text, oversized and
  too-many-lines files show an error naming the file, the previous
  comparison stays visible, and a valid retry clears the error.
- MainWindowTypedPathTests (UiTests): Enter loads a typed or quoted path into
  its own pane; missing, invalid and partial paths show an error and keep the
  comparison; Esc or leaving the box restores the loaded path; resizing keeps
  what is being typed; and Enter does nothing during another load.
- MainWindowPaneTests (UiTests): the active-pane indicator and hint,
  keyboard navigation out of each pane and past the menu bar, rejected
  editing, and exact
  display of empty, unequal-length, long-line and Unicode files.
- MainWindowHighlightTests (UiTests): changed-character ranges in each
  pane, before and after Swap; no highlights for identical files; and the
  highlight color drawn for letters, emoji, accents and line endings, with a
  symbol for a line ending and none for a changed space.
- MainWindowMarkerTests (UiTests): the symbol for each kind of difference,
  before and after Swap; ↵ only when nothing but the line ending differs;
  symbols drawn only when files differ; and a legend
  that matches the symbols and colors.
- MainWindowGapTests (UiTests): matching lines stay level with gaps at the
  start, middle and end, for empty files and repeated lines; text stays
  exact; off-screen gaps are measured and removed; the caret moves past
  gaps; and the stripes match the kind of difference.
- MainWindowCancellationTests (UiTests): Esc during an active Open or
  Refresh comparison keeps the previous files and result, a late result is
  ignored, and the operation works again afterward.
- MainWindowLayoutTests (UiTests): the splitter resizes both panes without
  hiding either, and File > Exit closes the window.
- FileMetadataDisplayTests and MainWindowDetailsTests (UiTests): the words for
  each encoding and line-ending style; the details follow their file, stay after
  an error and wrap in a narrow pane; the result when only storage differs.
- MainWindowRuleTests (UiTests): each Options menu rule turned on and off;
  the whitespace choice; the dots and check marks;
  the active rules and result wording; the reset showing ignored
  differences again in files that also have a real change; rules used by Open,
  Refresh and Swap; gaps redrawn; the previous rules kept after Esc or an
  error; access keys and screen reader names; source files unchanged.
- MainWindowScrollTests (UiTests): panes scroll together in both
  directions, up to both ends and for unequal files; one scroll moves each
  pane once; the menu item turns it off and on; navigation keeps the panes
  together; and a single file scrolls beside an empty pane.

UI tests run one at a time. Most never show the window. The focus tests
in MainWindowPaneTests show it off-screen because keyboard focus needs a
shown window, and they move focus directly rather than sending key
presses. The tests in MainWindowDetailsTests, MainWindowGapTests, MainWindowRuleTests and
MainWindowScrollTests and the
drawing tests in MainWindowHighlightTests and MainWindowMarkerTests also
show it off-screen, to measure lines, scroll or draw it to a picture, and
MainWindowTypedPathTests does so to send keys to the path boxes. Tests
load files through the internal `LoadFileAsync` (the part of Open after
the picker), and asynchronous tests run inside `UiTest.Run`, which keeps
the WPF dispatcher working until the test finishes. Keyboard shortcuts
(F5, F7, Ctrl+O, Ctrl+Shift+O, Ctrl+Tab, Ctrl+Shift+Tab), screen reader
announcements, paste, drag-and-drop, the file
picker, the sideways mouse wheel, resizing and on-screen layout are still checked by hand. Builds
and both test projects run through the Windows CI workflow.

## Story ownership and verification plan

This mapping identifies responsibility and how each story is verified.

| Story | Owning components | Verification approach |
| --- | --- | --- |
| #13 Open two files | MainWindow, ITextFileReader, FileSnapshot | Automated read and source-integrity tests; WPF checks for selection, replacement, and cancellation of the file picker. |
| #14 Side-by-side display | MainWindow and editor panes | WPF checks for read-only content, resizing, and keyboard access. |
| #15 Highlight differences | FileComparer, ComparisonResults, LineDifference, WPF highlighting | Automated comparison fixtures; WPF checks for added, removed, and modified lines. Automated UI tests for character highlights, line symbols, the legend and alignment gaps. |
| #16 Navigate differences | DifferenceBlocks and WPF navigation | Automated block ordering and boundary tests; WPF checks for F7, Shift+F7, wrapping, and selection kept after Swap. |
| #17 Line numbers and synchronized scrolling | Editor panes, ScrollSynchronizer and WPF scrolling | WPF checks for line numbers and the sideways mouse wheel. Automated UI tests for alignment, scrolling with unequal file lengths, and turning synchronization off and on. |
| #18 Identical/different status | FileComparer, ComparisonResults, MainWindow | Automated equality and summary tests; WPF checks after Open, Refresh, and Swap. |
| #19 Clear errors | TextFileReader and MainWindow error handling | Automated failure tests; WPF checks for readable messages, recovery, and preservation of the previous comparison. |
| #60 Active rules and filtered equality | ComparisonRules, ComparisonResults, MainWindow | Automated UI tests for the menu, wording, counts and unchanged files; WPF checks for the menu by keyboard and with a screen reader. |
| #116 App settings file | AppSettings, SettingsFile, ScreenPosition, App, MainWindow | Automated save, load, bad-file and start-folder tests with a temporary folder; WPF checks for the Options menu commands, the file windows and restarting on two monitors. |

## Test fixture conventions

- Keep small comparison inputs directly in tests so expected differences
  are visible beside the input.
- Specify line endings explicitly with \r\n, \n, or \r when relevant.
- Use focused cases for empty and identical text, insertions, deletions,
  modifications, repeated lines, Unicode, and mixed line endings.
- Assert expected difference types, source positions, and summary values
  where the contract supports them.
- File-access tests create uniquely named temporary files and remove
  them in a finally block.
- Source-integrity tests compare file bytes before and after reading.
- Automated tests must not depend on Downloads or other personal files.
- Record WPF acceptance results separately, including the tested commit,
  scenario, outcome, and any deferred checks.
