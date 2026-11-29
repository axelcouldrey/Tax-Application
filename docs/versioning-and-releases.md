# Versioning And Releases

This document defines how the application is versioned, how releases are
tagged, and what release notes contain. The reasoning is recorded in
[ADR-0004](architecture/decisions/0004-adopt-semantic-versioning.md).

## Semantic Versioning

The application follows [Semantic Versioning 2.0.0](https://semver.org/).
A version has three numbers:

```txt
MAJOR.MINOR.PATCH
  1  .  4  .  2
```

The version in `package.json` is the single source of truth for the current
application version.

### When Each Number Changes

SemVer is defined in terms of a public API. For this application, the public
surface is:

- the user-facing calculator and its documented behaviour
- the backend HTTP API contract, once it exists (Phase 2)
- stored user data, once it exists (Phase 3)

| Change                                                                                              | Bump      | Examples                                                                                                      |
| --------------------------------------------------------------------------------------------------- | --------- | ------------------------------------------------------------------------------------------------------------- |
| A **breaking** change: something that worked before stops working, or users or API clients must act | **MAJOR** | Removing or renaming an API endpoint or field; removing a feature; a data change that needs user action       |
| A **backwards-compatible addition**                                                                 | **MINOR** | A new calculator option; a new API endpoint or optional field; a new country; rules for a new tax year        |
| A **backwards-compatible fix**                                                                      | **PATCH** | Correcting a wrong calculation; fixing a UI bug; fixing a wrong source link; a security patch to a dependency |

When a version number goes up, the numbers to its right reset to zero:
`1.4.2` → `1.5.0` → `2.0.0`.

Changes that do not affect users, such as documentation, tests, CI, or
refactoring, do not need a release on their own. They ship in the next release.

### Before 1.0.0

While the version is `0.y.z`, the application is in initial development and
nothing is guaranteed to be stable. During this period:

- **MINOR** (`0.1.0` → `0.2.0`) marks each completed roadmap phase, including
  phases with breaking changes.
- **PATCH** (`0.2.0` → `0.2.1`) is used for fixes between phases.

Version **1.0.0** is released when Phase 8 (Cloud Infrastructure as Code) is
complete and the application runs on real infrastructure through the CI/CD
pipeline. From then on, breaking changes require a MAJOR version.

## Prereleases

A prerelease is a test version before a final release. It is written as the
target version, a hyphen, a stage, and a counter:

| Stage             | Format          | Meaning                                              |
| ----------------- | --------------- | ---------------------------------------------------- |
| Alpha             | `1.0.0-alpha.1` | Incomplete. Features may still be missing or change. |
| Beta              | `1.0.0-beta.1`  | Feature complete, but may contain known bugs.        |
| Release candidate | `1.0.0-rc.1`    | Ready to ship unless a blocking bug is found.        |

Prereleases sort before the final release:
`1.0.0-alpha.1` < `1.0.0-beta.1` < `1.0.0-rc.1` < `1.0.0`.

Prereleases are optional. Use them when a release needs testing in a real
environment before it is final, which becomes relevant once there is a
deployment pipeline (Phase 7 onward). Mark them as **pre-release** on GitHub.

## Git Tags

Every release is marked with a Git tag on the release commit in `master`.

- **Format:** `v` followed by the version: `v0.1.0`, `v1.0.0-rc.1`.
- **Created by:** Release Please, when it publishes the GitHub Release (see
  [Release Process](#release-process)). Tags are not created by hand.
- **Type:** lightweight tags created through the GitHub Release. The release
  itself records who published it, when, and the notes (see
  [ADR-0006](architecture/decisions/0006-automate-releases-with-release-please.md)).
- **Immutability:** a published tag is never moved or deleted. If a release
  is wrong, publish a new PATCH version.

## Release Notes

Every release is published as a
[GitHub Release](https://github.com/axelcouldrey/Tax-Application/releases) from
its tag. Release notes are written for the people affected by the release,
not as a list of commits.

Group changes under these headings, following
[Keep a Changelog](https://keepachangelog.com/). Omit empty headings.

| Heading        | For                                               |
| -------------- | ------------------------------------------------- |
| **Added**      | New features                                      |
| **Changed**    | Changes to existing behaviour                     |
| **Deprecated** | Features that will be removed in a future release |
| **Removed**    | Features removed in this release                  |
| **Fixed**      | Bug fixes                                         |
| **Security**   | Vulnerability fixes                               |

Each entry:

- describes the change from the reader's point of view in one line
- links the issue or pull request, for example `(#106)`

Breaking changes are listed first, under a **Breaking changes** heading, with
what readers need to do.

### How Notes Are Generated

Release notes and `CHANGELOG.md` are generated from the Conventional Commit
titles of pull requests merged since the last release (see
[commit-conventions.md](commit-conventions.md)):

| Commit type                                | Heading                |
| ------------------------------------------ | ---------------------- |
| `feat`                                     | **Added**              |
| `fix`                                      | **Fixed**              |
| `perf`                                     | **Changed**            |
| `revert`                                   | **Removed**            |
| `docs`                                     | **Documentation**      |
| any `!`                                    | **⚠ BREAKING CHANGES** |
| `refactor`, `test`, `build`, `ci`, `chore` | Not shown              |

**Documentation** is not a Keep a Changelog heading. It is included because
much of this project's progress is documented process.

**Deprecated** and **Security** cannot be derived from commit types. Add them,
along with anything else that needs rewording for readers, after the release
is published (see [Release Process](#release-process)).

## Milestones

Each planned release has a GitHub milestone. Issues are assigned to the
milestone of the release they are expected to ship in, so the milestone's
progress bar shows how close the release is.

Milestones follow the order of work in
[ROADMAP.md](../ROADMAP.md#current-order-of-work), re-sequenced by
[ADR-0007](architecture/decisions/0007-re-sequence-roadmap-for-platform-engineering.md).

| Milestone | Stage                                 | State  |
| --------- | ------------------------------------- | ------ |
| v0.1.0    | Phase 0: Engineering Foundations      | Closed |
| v0.2.0    | 1. Production-ready API (golden path) | Open   |
| v0.3.0    | 2. Traffic management (Gateway API)   | Open   |
| v0.4.0    | 3. Observability and operations       | Later  |
| v0.5.0    | 4. GitOps and safe releases           | Later  |
| v0.6.0    | 5. Cloud infrastructure as code       | Later  |
| v0.7.0    | 6. Resilience and data                | Later  |
| v0.8.0    | 7. Application features               | Later  |

Issues without a milestone are unscheduled. The Phase 1 domain-testing
issues are deliberately left unscheduled as filler work between larger
steps.

Milestones are created when work on the previous stage starts, so there are
only ever one or two open ahead of the current work. If a stage introduces a
breaking change after 1.0.0, its milestone becomes the next MAJOR version.

To list the open issues in the current milestone, the earliest open one, run
`gh next`. It is a local GitHub CLI alias:

```bash
gh alias set next --clobber --shell 'gh issue list --milestone "$(gh api "repos/{owner}/{repo}/milestones?state=open&sort=due_on" -q ".[0].title")" --search "sort:created-asc -label:epic"'
```

## Release Process

Releases are automated with
[Release Please](https://github.com/googleapis/release-please), run by the
[Release workflow](../.github/workflows/release-please.yml) on every push to
`master`.

1. **Work is merged as normal.** After each merge, the workflow opens or
   updates a single **release pull request** titled `chore(release): vX.Y.Z`.
   It contains the version bump in `package.json` and `package-lock.json`
   and the new `CHANGELOG.md` entry, worked out from commit types. If there is
   nothing to release, there is no release pull request.
2. **Leave it open while the phase is in progress.** It updates itself after
   every merge. Its changelog is a live preview of the next release.
3. **When the milestone is complete,** confirm every issue in it is closed or
   moved to a later milestone.
4. **Review the release pull request,** then merge it once checks pass.
   Do not edit it: Release Please regenerates the pull request whenever
   `master` changes, so manual edits can be lost. The workflow then creates
   the `vX.Y.Z` tag and publishes the GitHub Release.
5. **Polish the notes, if needed.** Edit the GitHub Release on the
   [Releases page](https://github.com/axelcouldrey/Tax-Application/releases),
   and make the same change to the entry in `CHANGELOG.md` in a `chore` pull
   request. Use this to add a summary, **Deprecated** or **Security** items,
   or clearer wording. Release Please only adds new entries above existing
   ones, so edits to past entries are kept.
6. **Close the milestone.**

Contributors never change version numbers or `CHANGELOG.md` by hand.

### Configuration

| File                                                              | Purpose                                                            |
| ----------------------------------------------------------------- | ------------------------------------------------------------------ |
| [release-please-config.json](../release-please-config.json)       | Release type, tag format, pull request title, changelog headings   |
| [.release-please-manifest.json](../.release-please-manifest.json) | The last released version. Updated by Release Please, not by hand. |

To force a specific next version, for example `1.0.0` at the end of Phase 8,
set `"release-as"` for the `.` package in the config file, and remove it again
after that release.

The workflow authenticates as a GitHub App so that the release pull request
runs the required checks. See
[repository-settings.md](repository-settings.md#release-automation).
