# Application Architecture

This note records the current implementation for issue #20.
It does not mark the full v0.1 scope complete.

## Project boundaries

- CodeDiffStudio: WPF application. Owns file selection, application
  state, error messages, and presentation of comparison results.
- CodeDiffStudio.Core: comparison contracts, models, and services.
  Has no dependency on WPF.
- CodeDiffStudio.Tests: automated tests for Core behavior.

Dependency direction:

- WPF -> Core
- Tests -> Core
- Core does not reference WPF or Tests.

## Contracts and data flow

1. MainWindow receives an ITextFileReader and an IFileComparer.
   Default constructors supply their concrete implementations.
2. ITextFileReader.ReadAsync loads a file without modifying it and
   returns an immutable FileSnapshot containing its path and text.
3. IFileComparer.CompareText compares the loaded text and returns
   ComparisonResults containing LineDifference entries.
4. MainWindow displays the results in read-only editor panes.

Refresh reads both replacement snapshots before publishing them.
A failed refresh preserves the previous comparison.

FileSnapshot includes immutable encoding, BOM, and line-ending metadata.
The shared reader uses strict UTF-8 by default and selects strict UTF-8,
UTF-16, or UTF-32 when a recognized BOM is present. It skips the BOM
before decoding. Malformed or incomplete input raises
DecoderFallbackException, which Open and Refresh report with the affected
path while preserving the previous comparison.

MainWindow allows only one file operation at a time and disables
Open and Refresh while that operation runs. Comparison currently runs
synchronously on the UI thread. This prevents overlapping requests
through the current UI, but does not establish stale-result protection
for future background comparisons. When background comparison is added,
a superseded request must be prevented from publishing its results,
even if it completes after cancellation is requested.

## Comparison behavior

FileComparer aligns lines using longest common subsequence matching.
Text comparison preserves CRLF, LF, CR, and final-newline differences.

Comparison methods accept an optional CancellationToken and check it
during processing. Cancellation throws OperationCanceledException.

## Failure contracts

Core uses typed .NET exceptions rather than custom failure classes.

- ArgumentNullException: the file path is null.
- ArgumentException: the file path is empty or whitespace.
- IOException and its subclasses: file-reading failures, including
  missing files or directories.
- UnauthorizedAccessException: access to the file is denied.
- OperationCanceledException: a read or comparison is cancelled.

ITextFileReader documents the file-reading exception contract.
IFileComparer documents comparison cancellation.

The WPF layer currently catches IOException and UnauthorizedAccessException
and displays a recovery message. UI cancellation handling remains unfinished;
Core cancellation support does not imply that a UI Cancel control exists.

Programming errors and unexpected exceptions are not converted into
ordinary file-access messages.

## Test ownership

- TextFileReaderTests: file loading and snapshot behavior.
- FileComparerTests: line comparison and line-ending behavior.
- FileComparerCancellationTests: cancellation contracts.
- ComparisonResultsTests: result summary behavior.

WPF interaction and visual behavior require separate acceptance checks.
Builds and automated tests also run through the Windows CI workflow.

## Remaining work

- Comparison results and line differences are currently mutable.
- Character differences, ordered difference blocks, and display-row
  mapping remain part of the engine work in issue #21.
- Background comparison and a UI cancellation control are not implemented.
- The matching table uses memory proportional to the product of the
  two input line counts; large-file limits remain unresolved.
- Navigation, synchronized scrolling, and display alignment remain
  part of the interface work in issue #22.

## Story ownership and verification plan

This mapping identifies responsibility and planned verification.
It does not claim that every acceptance criterion is implemented or tested.

| Story | Owning components | Verification approach |
| --- | --- | --- |
| #13 Open two files | MainWindow, ITextFileReader, FileSnapshot | Automated read and source-integrity tests; WPF checks for selection, replacement, and cancellation of the file picker. |
| #14 Side-by-side display | MainWindow and editor panes | WPF checks for read-only content, resizing, and keyboard access. |
| #15 Highlight differences | FileComparer, ComparisonResults, LineDifference, WPF highlighting | Automated comparison fixtures; WPF checks for added, removed, and modified text. Character highlighting remains unfinished. |
| #16 Navigate differences | Comparison results and WPF navigation | Planned automated ordering and boundary tests; WPF next/previous and keyboard checks. |
| #17 Line numbers and synchronized scrolling | Editor panes and WPF scrolling | WPF checks for line numbers, alignment, and scrolling with unequal file lengths. Synchronization remains unfinished. |
| #18 Identical/different status | FileComparer, ComparisonResults, MainWindow | Automated equality and summary tests; WPF checks after loading and refresh. |
| #19 Clear errors | TextFileReader and MainWindow error handling | Automated failure tests; WPF checks for readable messages, recovery, and preservation of the previous comparison. |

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
