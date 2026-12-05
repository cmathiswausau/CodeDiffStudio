# Active cancellation verification

Date: December 5, 2026
Commit tested: 4d8e4fa
Configuration: Debug
Method: Visual Studio debugger

## Scenario and result

Used CancelledLineComparisonThrowsOperationCanceledException with
"Original" and "Changed" as inputs.

Skipped the test's initial Cancel call using Set Next Statement.
Execution reached the inner loop of BuildMatchingCharacterTable
with cancellation still false.

Called cancellationSource.Cancel() from the test's stack frame
through the Immediate Window and confirmed cancellation became true.

Continued execution. The expected OperationCanceledException
satisfied the assertion: 1 passed, 0 failed, 0 skipped.

## Limitations

This was manual debugger verification of one active character-comparison
cancellation case. It does not add automated active-cancellation coverage,
verify cancellation responsiveness, or verify stale-result protection.

Issue #21 remains open.
