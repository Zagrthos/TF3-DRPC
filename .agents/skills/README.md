# Agent skills

The skills of this repository for coding agents, one folder for each with its `SKILL.md`.
Claude Code finds each one through a file of the same name in [`.claude/skills/`](../../.claude/skills), which only points here.
A new skill adds its line to this list ([skills](../../docs/000-handbook/030-documentation.md#skills)).

| Skill | What it does |
|---|---|
| [review-dependency-release](review-dependency-release/SKILL.md) | Reviews a release of a dependency with the [facts of this project](../../docs/400-reference/055-dependency-review.md): what is new, what applies here, and what has to be checked. Use it for a pull request of Dependabot or a new version of a package, a tool, an action or the SDK. |
| [tf3-modding](../../.claude/skills/tf3-modding/SKILL.md) | The rules and the functions for mods of Transport Fever 3. It is a copy of a published package, so it stays in `.claude/skills/` ([the modding skill](../../docs/000-handbook/045-git-workflow.md#the-modding-skill)). |
