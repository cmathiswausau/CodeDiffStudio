# Development Workflow

## Issue hierarchy
Epics describe major systems. Features and user stories are tracked as issues; implementation tasks may use issue sub-issues or task lists. Bugs are separate issues.

## Status
Backlog -> Ready -> In Progress -> In Review -> Done. Blocked is a separate label or field.

## Branches
- main: stable, validated release branch
- test: validation branch; receives changes from dev
- dev: integration branch for ongoing development
- feature/issue-N-short-description
- fix/issue-N-short-description
- docs/issue-N-short-description

Create feature, fix, and docs branches from dev. Merge completed work through pull requests in this order: feature/fix/docs -> dev -> test -> main. Validate changes on test before promoting them to main.

At the start and end of each workday, check the active branch, uncommitted changes, and unpushed commits. Commit and push a reviewable checkpoint or remind the developer before ending the session.

## Definition of ready
Clear objective, acceptance criteria, dependencies, and test approach.

## Definition of done
Acceptance criteria met; relevant tests added and passing; StyleCop checks addressed; docs updated; pull request reviewed and merged.

## Pull requests
Reference the issue, explain changes and test evidence, and avoid unrelated modifications.

## Reviewed auto-merge into dev

Create pull requests manually. Auto-merge is optional for each pull request and is used only for feature/fix/docs branches targeting dev. Promotions from dev to test and from test to main remain manual and require explicit authorization.

Before enabling auto-merge, check the latest PR commit:

1. Wait for Windows CI, including Build and test, to pass.
2. Wait for the existing automatic Codex review to finish and inspect its findings. If the review is unavailable or its included allowance is exhausted, report that limitation and perform a review in the active chat; do not purchase credits or request paid retries.
3. Fix actionable findings, push the fixes, and verify the updated CI and review evidence. Review feedback from an older commit is not proof that the latest commit was reviewed.
4. Resolve review conversations only after verifying the fixes. Identify any remaining manual acceptance checks before proceeding.
5. Enable auto-merge after verification. GitHub completes the merge when all configured requirements are satisfied.

The dev branch requires a pull request, the GitHub Actions Build and test check, an up-to-date branch, and resolution of review conversations. These settings do not wait for an unfinished AI review or guarantee that review findings will arrive before CI completes. Waiting for review before enabling auto-merge is a process requirement.

When the user reports that a PR is ready in the active chat, check CI and review feedback there. Auto-merge does not start or wake a chat assistant; no background assistant monitoring is configured.

## CI plan
On pull requests targeting dev, test, and main: restore, build, run tests and static analysis. Also run after pushes to test and main to validate promotions. Superseded runs of the same workflow/ref are cancelled. Skip post-merge pushes to dev to reduce duplicate compute use. Add Windows packaging in later releases.

## Project fields to configure
Status, Priority (P0-P3), Type (Epic/Feature/Story/Task/Bug), Target Release, Estimate, and Area.

## Cost controls and review

Use only free features or existing paid-plan allowances. Do not enable new subscriptions, paid trials that renew, additional metered spending, larger paid runners, or paid AI reviewers. Keep account hard-stop budgets at $0 for additional spending; stop work if included limits block execution.

Use standard hosted Windows runners for WPF checks, read-only workflow permissions, and the 15-minute job timeout. The GitHub account billing page remains the source of truth for allowance and usage; GitHub Actions budgets do not govern external AI-provider charges or existing subscriptions.

Use the PR template's user and developer checklists for reviews. Record actual verification methods and known deferred issues. Reusable checklists do not require an AI agent or additional service. Do not assume an AI review is free merely because it appears on GitHub; existing automatic Codex reviews are controlled separately and should be checked before requesting extra AI reviews.
