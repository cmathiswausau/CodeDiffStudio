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

## Comparison behavior

FileComparer aligns lines using longest common subsequence matching.
Text comparison preserves CRLF, LF, CR, and final-newline differences.

Comparison methods accept an optional CancellationToken and check it
during processing. Cancellation throws OperationCanceledException.

File-reading failures propagate as exceptions for the WPF layer to
report. A dedicated application failure model is not yet implemented.

## Test ownership

- TextFileReaderTests: file loading and snapshot behavior.
- FileComparerTests: line comparison and line-ending behavior.
- FileComparerCancellationTests: cancellation contracts.
- ComparisonResultsTests: result summary behavior.

WPF interaction and visual behavior require separate acceptance checks.
Builds and automated tests also run through the Windows CI workflow.

## Remaining work

- Comparison results and line differences are currently mutable.
- Encoding and line-ending metadata are not stored in FileSnapshot.
- Character differences, ordered difference blocks, and display-row
  mapping remain part of the engine work in issue #21.
- Background comparison and a UI cancellation control are not implemented.
- The matching table uses memory proportional to the product of the
  two input line counts; large-file limits remain unresolved.
- Navigation, synchronized scrolling, and display alignment remain
  part of the interface work in issue #22.
