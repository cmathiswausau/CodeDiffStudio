# Comparison limits and responsiveness verification

**Updated December 24, 2026:** the line limit is now 5,000 lines in each file. See [Raised line limit](#raised-line-limit-december-24-2026). The verification and measurements before that section used the earlier 999-line limit.

December 13, 2026. Evidence for [issue #24](https://github.com/cmathiswausau/CodeDiffStudio/issues/24) from the `feature/issue-24-line-table-limit` branch at `f82ab6b` with the working-tree cancellation and file-byte limit changes.

## Current behavior

- The line-matching table is limited to 25,010,001 cells, counting the extra row and column. The comparer checks the product before allocation and rejects pairs above the limit. A pair with 5,000 lines on each side uses exactly 25,010,001 cells.
- Ordinally identical text takes a separate path that preserves every display row and skips the matching table. Line endings and the final newline still participate in equality.
- Character matching has its own 1,000,000-cell limit per line pair. Above that limit the comparer uses matching prefixes and suffixes to report a single changed range.
- Open and Refresh compare on a worker thread. Esc requests cancellation after the file picker has closed. The app allows one operation at a time and checks cancellation again before replacing snapshots and panes.

## Verification

- The cancellation checkpoint passed all 102 Debug tests. After adding both reader guards, the Release build passed with zero warnings and errors, and all 106 tests passed. Reader tests accept exactly 1 MiB and reject one byte over. They also verify the exact line-length boundary and an oversized line after mixed line endings. The WPF interaction checks below were run against the line-table guard and cancellation paths.
- In WPF, an oversized pair was rejected both during Open and during F5 Refresh. The previous file names, text, one-difference summary, and line 3 highlight stayed visible. Restoring valid content and pressing F5 cleared the error.
- Separate WPF probes paused an active Open comparison and an active Refresh comparison. One Esc press signalled the token in each probe. The paused comparer deliberately returned a result after cancellation to exercise the check before display. Both panes and the previous highlight stayed visible. Reopening the file and pressing F5 worked in their respective probes.

## Release measurements

Windows build 26300 on an Intel Core i9-14900HX with an 800 × 450 DIP WPF window. Each Core case used 15 measured calls after five warmups. Each WPF case used nine measured refreshes after three warmups. Refresh timing includes both file reads, comparison, pane updates, the next WPF render callback, and dispatcher idle. File preparation and window startup were outside the interval.

| Fixture | Core median | Median managed bytes allocated by Core | WPF median | WPF slowest |
| --- | ---: | ---: | ---: | ---: |
| 999 × 999 differing short lines | 3.96 ms | 4,872,616 | 17.73 ms | 31.85 ms |
| 20,000 identical short lines per file | 3.96 ms | 4,446,024 | 44.49 ms | 65.84 ms |
| 999 × 1,000 differing short lines, rejected | 0.05 ms | 136,960 | — | — |
| Two 64 KiB ASCII single-line files, one change | — | — | 68.24 ms | 77.61 ms |

## Working targets and open limits

The agreed working line-table cap is 1,000,000 cells. The provisional responsiveness target is 100 ms per warm Refresh for the three measured WPF fixtures on comparable hardware. All measured runs met it. The cell limit bounds a table allocation. File bytes, decoded text, line splitting, and display rows can still consume memory independently of that limit.

The measurements cover one Windows machine. Cold reads, input latency, cancellation latency, physical presentation, peak process memory, and lower-spec hardware remain unmeasured. The shared reader now limits each file to 1 MiB before full decode. Each decoded line is limited to 65,536 UTF-16 code units, excluding its terminator. The two input guards run before comparison, including the identical-text path.

### Follow-up file and line probes

Before enforcing the reader limits, the same warm WPF method tested two extra fixtures independently of the line-table cap.

| Fixture | WPF median | WPF slowest |
| --- | ---: | ---: |
| Two identical 1 MiB ASCII files, 4,096 short lines per file | 29.55 ms | 56.92 ms |
| Two 128 KiB ASCII single lines, one change | 74.39 ms | 100.64 ms |

The 1 MiB fixture shows that this size can fit comfortably with short lines on the tested machine. The 128 KiB single-line fixture crossed 100 ms once in nine measured runs. The two reader caps are working defaults and can be revised as measurements broaden.

## WPF Open and Refresh verification of reader limits

An isolated WPF probe called the normal Refresh method with a file over 1 MiB and then with a file containing an oversized third line. Both were rejected. The previously displayed text and summary stayed visible, and the status identified the affected path and the applicable limit. Retrying with valid text updated the pane and cleared the error. In a separate WPF probe, Open Right rejected both a file one byte over the cap and a file with an oversized third line. Each error named the selected file and its limit. The previous text, line 3 highlight, and one-difference summary stayed visible. A valid replacement opened and cleared the error.

## Raised line limit, December 24, 2026

Part of [issue #21](https://github.com/cmathiswausau/CodeDiffStudio/issues/21). The line-matching table and the per-line character table shared one limit. They now have separate limits: 25,010,001 cells for lines and 1,000,000 cells for the characters of one changed line, which is unchanged.

Core timings with 2% of the lines changed, one run per size on the same machine:

| Lines in each file | Time | Memory allocated |
| ---: | ---: | ---: |
| 998 | 7 ms | 4 MB |
| 3,000 | 35 ms | 35 MB |
| 5,000 | 100 ms | 97 MB |
| 10,000 (above the limit) | 382 ms | 385 MB |

WPF Refresh in an 800 × 450 DIP window, five measured refreshes after two warmups, until the dispatcher was idle:

| Fixture | 998 lines, median | 4,950 lines, median | 4,950 lines, slowest |
| --- | ---: | ---: | ---: |
| 2% of lines changed | 11 ms | 147 ms | 177 ms |
| 2% of lines added | 11 ms | 103 ms | 125 ms |
| Every other line removed | 62 ms | 673 ms | 755 ms |

- The 100 ms Refresh target still applies to the original fixtures, not to files near the new limit.
- Scrolling cost was about the same at both sizes.
- Memory is the reason the limit is not higher, because the table grows with left lines × right lines. [Issue #94](https://github.com/cmathiswausau/CodeDiffStudio/issues/94) covers a method that does not need the full table.
- Automated tests now cover pressing Esc during an active Open or Refresh comparison, ignoring a result that arrives after cancellation, and stopping the comparer partway through.
