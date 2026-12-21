# Development Workflow

## Planning on GitHub
Work is planned on the [CodeDiff Studio Development](https://github.com/users/cmathiswausau/projects/1) project board using GitHub's built-in issue types, sub-issues, milestones and iterations.

### Issue hierarchy
Set the issue type on every issue and link it to its parent with **Sub-issues**, not only in the body text. Each issue has one parent.

- **Epic:** a major system or release theme. No parent.
- **Feature:** a user-visible capability. Child of an epic.
- **User Story:** "As a … I want … so that …" with acceptance criteria. Child of a feature, or of an epic for the original v0.1 stories.
- **Task:** technical work such as a refactor, test, CI or docs change. Child of the epic, feature or task it supports.
- **Bug:** a defect. Child of the story or epic it affects.

Mention related issues that are not parents in the issue body ("Related: #22").

### Releases
Milestones are releases (v0.1 to v1.0), plus **Post-1.0** for work planned after the 1.0 release. Give each story, task and bug a milestone, and set the board's **Target Release** to match. Unscheduled ideas have no milestone.

### Board fields
- **Status:** see below.
- **Priority:** P0 broken or blocking, P1 needed for the current release, P2 normal, P3 later or research.
- **Target Release:** matches the milestone.
- **Sprint:** the two-week iteration the item is planned for.
- **Estimate:** story points (see below).
- **Area:** Core, UI, CI or Docs.
- **Parent issue** and **Sub-issues progress** fill in automatically from sub-issues.

### Status
- **Backlog:** captured, not yet ready.
- **Ready:** meets the definition of ready and is estimated.
- **In Progress:** a branch exists and work has started.
- **In Review:** a pull request into dev is open.
- **Done:** merged into dev with acceptance verified.

Pull requests merge into dev, so "Closes #N" closes the issue only when the change is promoted to main. Done on the board is the sprint measure; the closed issue marks the release. If an item is blocked, comment on the issue with what it is waiting for and keep its status.

### Sprints
Sprints are two weeks and start on Monday.

- **Planning (start):** move the highest-priority Ready items into the sprint until their estimates add up to about the recent velocity.
- **During:** keep Status current. Add new work to the Backlog, not the current sprint, unless it is a P0.
- **Review (end):** note what reached Done. Unfinished items move to the next sprint or back to the Backlog.
- **Velocity:** the average story points reaching Done over the last three sprints. Until there is history, plan small and adjust.

### Estimates
Estimate stories, tasks and bugs in story points using 1, 2, 3, 5, 8 or 13. Points compare size, not hours: they combine effort, complexity and uncertainty. Epics and features are not estimated; their size is the sum of their children.

- **1:** tiny, well understood, one file (for example #79, using directives).
- **2:** small change with a test or a config update (for example #80, CI warnings).
- **3:** a few files plus tests (for example #78, shared file handling).
- **5:** a full story across Core and UI.
- **8:** large or uncertain; consider splitting.
- **13:** too big for one sprint; split before planning it.

Compare a new item with ones already estimated rather than estimating from scratch.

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
Clear objective, acceptance criteria, dependencies, test approach, issue type, parent, milestone and estimate.

## Definition of done
Acceptance criteria met; relevant tests added and passing; StyleCop checks addressed; docs updated; pull request reviewed and merged.

## Pull requests
Reference the issue, explain changes and test evidence, and avoid unrelated modifications.

## CI plan
On pull requests targeting dev, test, and main: restore, build, run tests and static analysis. Also run after pushes to test and main to validate promotions. Superseded runs of the same workflow/ref are cancelled. Skip post-merge pushes to dev to reduce duplicate compute use. Add Windows packaging in later releases.

Release builds (what CI runs) treat all compiler and StyleCop warnings as errors, including missing XML doc comments, so a warning fails the PR check. Debug builds in Visual Studio still show them as warnings. Fix the warning rather than suppressing it; if a rule truly doesn't fit, change its severity in `.editorconfig` and explain why in the PR.

## Cost controls and review

Use only free features or existing paid-plan allowances. Do not enable new subscriptions, paid trials that renew, additional metered spending, larger paid runners, or paid AI reviewers. Keep account hard-stop budgets at $0 for additional spending; stop work if included limits block execution.

Use standard hosted Windows runners for WPF checks, read-only workflow permissions, and the 15-minute job timeout. The GitHub account billing page remains the source of truth for allowance and usage; GitHub Actions budgets do not govern external AI-provider charges or existing subscriptions.

Use the PR template's user and developer checklists for reviews. Record actual verification methods and known deferred issues. Reusable checklists do not require an AI agent or additional service. Do not assume an AI review is free merely because it appears on GitHub. Automatic Codex reviews are turned off for this repository (ChatGPT Settings → Code Review), and "Use credits for reviews" stays off. A review can still be requested by commenting `@codex review` on a pull request; check the Codex usage limit first, and do not add credits or upgrade to continue reviews.
