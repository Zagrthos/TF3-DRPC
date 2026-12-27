---
title: Commits and pull requests
type: guide
summary: The checks that decide a merge, the labels, stacked pull requests, and how the skill for Transport Fever 3 modding is updated.
audience: [agent, human]
covers: [.github/PULL_REQUEST_TEMPLATE.md, CHANGELOG.md]
last_reviewed: 2026-12-24
status: current
---

# Commits and pull requests

How a change gets from a branch into `main`.

## Steps

1. Commit with a short, imperative subject, for example `Fix the log truncation check`, one topic per commit.
   Dependency commits use bracketed scopes: `[NuGet]`, `[.NET SDK]`.
   Commits and pull requests carry no AI attribution: no `Co-Authored-By` trailer for an AI model and no "Generated with" line.
2. Pass the [docs gate](035-documentation.md#docs-gate) before each commit.
3. A change players notice gets a line in [CHANGELOG.md](../../CHANGELOG.md), in the section of the next release.
   Each paragraph and list item of a section stays on one line, because the GitHub release and the Mod Hub show every line break.
   A section that isn't released says "not released yet" in place of the date; `release.yml` refuses a tag until the heading ends with the date.
4. Open the pull request from the [template](../../.github/PULL_REQUEST_TEMPLATE.md): what changes and why, the validation performed, and what wasn't verified (for example the other platform).

## Stacked pull requests

The maintainers stack work with [`gh stack`](https://github.com/github/gh-stack): one branch and one pull request per topic, each based on the one below, with `main` as the trunk.

- Start a new stack from `main` with `gh stack init <branch>`.
- Commit a change on the layer that owns it (`gh stack checkout <branch>`), then `gh stack rebase --upstack` and `gh stack push --remote origin`.
- A new topic is a new layer on top: `gh stack add <branch>`, later `gh stack submit --auto --open --remote origin` for its pull request.
- Show the stack with `gh stack view --json`; the bare `gh stack view` opens an interactive screen.
- Merge with `gh stack merge <top PR> --yes`; it merges that pull request and everything below it.
- A pull request of a stack merges only through `gh stack merge`, and that can't bypass a required check.
  When the maintainer decides to bypass one, merge the pull requests below it with `gh stack merge <PR> --yes`, run `gh stack sync`, take the last one out with `gh stack unstack`, and merge it with `gh pr merge <PR> --squash --admin`.
- `gh pr checks` can end with exit code 0 although a check was cancelled, so read each check's result before a merge.
- A pull request stacked on a branch that GitHub doesn't know as part of the stack merges into that branch, not into `main`: add it with `gh stack add`, or retarget it to `main` before merging.

## The TF3 modding skill

[.claude/skills/tf3-modding/](../../.claude/skills/tf3-modding/) is a copy of a package that is published online, so it gets old with every game update.
Work on the mod or on a new game build starts with it:

1. Compare its `VERSION` file with <https://tf3-docs.transportfever.net/agents/skill-version.txt>.
2. When they differ, replace the folder with the one from <https://tf3-docs.transportfever.net/downloads/tf3-modding-skill.zip>, look at the changes to its instruction files, and pass the docs gate.
3. Commit that folder alone and push it straight to `main`, without a pull request; this is the only change that goes there directly.
   Without push rights, open a pull request.
