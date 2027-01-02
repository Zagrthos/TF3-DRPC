---
title: Git workflow of this project
type: rules
summary: The checks that decide a merge here, stacked pull requests, and the one change that goes to main without a pull request, the update of the modding skill.
audience: [agent, human]
covers: [.github/workflows/*.yml, .claude/skills/tf3-modding/VERSION]
last_reviewed: 2026-12-27
status: current
---

# Git workflow of this project

These rules complete the [working rules](010-working-rules.md) and the rules for [commits and pull requests](040-commits-and-prs.md).

## The gate

1. **GitHub Actions decides whether a pull request can be merged:** the checks `Windows`, `macOS`, `Test the mod`, `Docs`, `Pull request check` and `Pull request text` have to pass ([CI and the workflows](../500-operations/005-ci.md)).
   A contributor without a Mac still gets the result for the Mac.
2. **A plain `git push` is enough, and nobody has to run the whole [local check](../500-operations/030-local-check.md) before it.**
   This differs from [the general rule](010-working-rules.md#the-gate-and-the-push), because GitHub runs the same script on every pull request, which costs a public repository nothing.
   What is quick is still worth a run before the push, such as the hooks, the text checks and the tests of the changed code.
3. **Read the result of each check before a merge,** because `gh pr checks` can end with exit code 0 although a check was cancelled.
4. **A job for the Mac that has no runner after 3 minutes is started again later and not waited for,** because GitHub often has none and cancels the job after about 15 minutes without a log.
   A pull request can be merged without it only when the job is none of the checks that the first rule of this section names.

## Stacked pull requests

The maintainers stack work that builds on each other with [`gh stack`](https://github.com/github/gh-stack), one branch and one pull request for each topic.

1. **A stack starts from `main`** with `gh stack init <branch>`, and a new topic is a new layer with `gh stack add <branch>`, because each pull request then shows only its own change.
2. **A change goes to the layer that owns it.**
   Switch to it with `gh stack checkout <branch>`, commit, and carry the change upwards:

   ```bash
   gh stack rebase --upstack
   gh stack push --remote origin
   ```

3. **The pull requests are opened with the tool,** `gh stack submit --auto --open --remote origin`, because one that GitHub does not know as a part of the stack is merged into the branch below it and not into `main`.
   Add such a one with `gh stack add`, or set its base to `main` before the merge.
4. **A stack is merged only with the tool,** `gh stack merge <number of the top pull request> --yes`, which also merges everything below it.
5. **A script reads the stack with `gh stack view --json`,** because the command without the option opens a screen that waits for keys.

## The modding skill

[.claude/skills/tf3-modding/](../../.claude/skills/tf3-modding/) is a copy of a package that the makers of the game publish, so it is out of date after an update of the game.
It is replaced as a whole and never edited, and it stays where the package puts it, which is the exception to [the home of a skill](030-documentation.md#skills).

1. **Work on the mod or on a new build of the game starts with a comparison of the versions,** because an old copy names functions that no longer exist.
   Compare its `VERSION` with the [published version](https://tf3-docs.transportfever.net/agents/skill-version.txt).
2. **When they differ, replace the folder with the [published package](https://tf3-docs.transportfever.net/downloads/tf3-modding-skill.zip) and read what changed in `SKILL.md`, [`AGENTS.md`](../../.claude/skills/tf3-modding/AGENTS.md) and [`README.md`](../../.claude/skills/tf3-modding/README.md),** because an agent follows these files.
3. **Commit that folder alone and push it to `main` without a pull request.**
   This is the one exception to [the rule that every change needs one](010-working-rules.md#the-gate-and-the-push), because there is nothing of ours to review in it and all other work waits for it.
   Without the right to push, open a pull request.
