---
title: Documentation index
type: index
summary: Every document under docs/, by folder, with its summary.
audience: [agent, human]
last_reviewed: 2026-12-27
status: current
---

# Documentation index

Read [AGENTS.md](../AGENTS.md) first: it holds the commands, the hard rules and the review guidelines.
The [handbook overview](000-handbook/000-overview.md) says which page to read for which task.

The part below is generated from the front matter of the documents with `pwsh scripts/Test-Documentation.ps1 -WriteIndex`.
Change the title or the summary in the document and never here ([the index](000-handbook/030-documentation.md#the-index)).

<!-- docs-index:start -->
## Handbook

| Document | Summary |
|---|---|
| [Handbook overview](000-handbook/000-overview.md) | Which page of the handbook to read for which task, which document owns which kind of fact, and how the pages are numbered. |
| [Repository map](000-handbook/005-repository-map.md) | What each folder of the repository holds, what to read before a change of a part, and where each fact of the project lives. |
| [Working rules](000-handbook/010-working-rules.md) | Scope, the gate, pushes and merges, follow-ups, owner's rules, the running program, framework first, shared code, dependencies and releases. |
| [Issues and labels](000-handbook/020-issues-and-labels.md) | The six issue types, the four general area labels, and the GitHub relationships that link related issues, with their commands. |
| [Labels of this project](000-handbook/025-labels.md) | The labels for the parts of this product, next to the four general ones, and which issue types exist here. |
| [Documentation standard](000-handbook/030-documentation.md) | Where each kind of document lives, the document types, the front matter and writing rules, the size limits, the entry points and the documentation pass after every change. |
| [Documentation of this project](000-handbook/035-documentation.md) | What this project adds to the documentation standard, namely its placeholders, what a screenshot may show, its images, the readme and guides for players, the release text and its own check. |
| [Commits and pull requests](000-handbook/040-commits-and-prs.md) | How commit subjects and pull requests are written, which changes get a report with screenshots or numbers, how pull requests merge, and why no text names a coding assistant. |
| [Git workflow of this project](000-handbook/045-git-workflow.md) | The checks that decide a merge here, stacked pull requests, and the one change that goes to main without a pull request, the update of the modding skill. |
| [Writing style and comments](000-handbook/050-writing-style.md) | British English, no em or en dashes, no semicolons in user texts and comments, directions and versions, the capitals of interface text, the spellings an identifier keeps, and when to comment. |
| [Validation of a change](000-handbook/055-validation.md) | What a change of the app, the mod, the documents or the tools is checked with, and what a pull request says about it. |
| [Code review](000-handbook/060-code-review.md) | The baseline that every pull request is checked against, the five review guidelines that always apply, the automatic review loop, how to wait for a person, and how a finding is reported. |
| [Code layout](000-handbook/070-code-layout.md) | What one file holds and that it does one job, how folders and files are named, where tests and shared helpers live, how many tests a behaviour has, and how a resource is released. |
| [Security](000-handbook/080-security.md) | Secrets, logs, connections and encryption, how outside input is treated, which permissions a token gets, what telemetry and personal data need, and how a vulnerability is reported. |
| [Community files](000-handbook/090-community-files.md) | Which community files a public repository keeps, who reads each, what each holds, and the rules of the readme, the issue forms, the security policy and the credits. |
| [C# language features](000-handbook/100-csharp-language.md) | The C# language version, the language features the code uses and where, collection arguments, labelled jumps, closed hierarchies and unions, and the form of records and structs. |
| [Architecture patterns](000-handbook/105-architecture-patterns.md) | The patterns of the companion app, from the builder, the services and the messages to the look and the code of one system. |
| [C# coding rules](000-handbook/110-csharp-coding.md) | Types and names, one type per file, braces, patterns, collections, expressions, texts, events, comments, constants, points in time, files, argument validation, logging and tests. |
| [C# rules of this project](000-handbook/115-csharp.md) | The C# rules that only this project has, about the access of types, the settings of the analysers and the layout of a class. |
| [C# rules for JSON, Native AOT and analysers](000-handbook/120-csharp-json-aot-and-analysers.md) | Source-generated JSON, Native AOT and trimming, invariant formatting, analysers and warnings, suppressions, banned symbols, reproducible builds, targets of our own and Runtime Async. |
| [Lua rules](000-handbook/125-lua.md) | The Lua rules of the mod, about scope, safe reads of the game, numbers and what it writes to the log. |
| [Native AOT in this project](000-handbook/135-native-aot.md) | Where the generated code of the companion app lives, what the publish prints without a fault, and how the translations get into the program. |
| [C# rules for apps](000-handbook/140-csharp-apps.md) | Kind folders with areas, constants, names of helpers, one-line XML summaries, building and publishing, asynchronous code, applications for Windows and versions. |
| [Portable app](000-handbook/145-portable-app.md) | Where the companion app may write, on Windows and on the Mac, and what it never touches. |
| [Move to a new .NET major version](000-handbook/150-dotnet-major-move.md) | How a repository moves to a new .NET major version - readiness, six phases in a fixed order, the release freeze, rules for every phase, the close-out and how to check the result. |
| [Texts and translations of this project](000-handbook/155-texts-and-translations.md) | The languages of the app's own texts, where their files are, and who checks a translation. |
| [PowerShell rules](000-handbook/170-powershell.md) | The PowerShell version, the form of a script, names, parameters, help texts, modules, and the analyser and formatter with one settings file and its suppressions. |
| [Working on Windows](000-handbook/200-windows-tooling.md) | Pitfalls of a Windows workstation and their solutions - line endings, Git Bash paths, the executable bit, signed commits, texts for GitHub, containers and screenshots. |
| [Localisation rules](000-handbook/220-localisation.md) | The source language, keys and placeholders of a translated product, when a text is translated, how code and services hand over text, and how much room a translation needs. |
| [GitHub Actions](000-handbook/230-github-actions.md) | Pitfalls of GitHub Actions and the gh command line and their solutions - what starts a run, files and artifacts, steps, Dependabot, stacks, releases and the cost of a job. |
| [The RUL analysers for C#](000-handbook/240-rul-analysers.md) | What each of the analysers RUL0001 to RUL0029 in src/CodeRules.Analyzers reports and skips, how a project gets them, and how one is switched off. |
| [Asynchronous C# code](000-handbook/250-csharp-async.md) | What an asynchronous method returns, takes and is called, waiting, argument checks, work that nobody awaits, time limits, locks, queues, threads and parallel work in C#. |
| [Errors and resources in C#](000-handbook/260-csharp-errors.md) | What a catch names, how a cancellation is caught, when a failure is a return value, what a failed method leaves behind, exception types and messages, Dispose and unmanaged handles in C#. |
| [Tests in C#](000-handbook/270-csharp-tests.md) | Where C# tests stand and what they are named, what a test may not hold, doubles and set-up, waiting, the state of the process, the database of a test and when a test may be skipped. |
| [Services, settings and HTTP clients in C#](000-handbook/280-csharp-services.md) | How a container is checked, which lifetime a service has, how it is registered and resolved, how a host ends, how settings are read and checked, log categories, HTTP clients and retries. |
| [Web services and Entity Framework Core](000-handbook/290-csharp-web.md) | How a web service in C# protects its endpoints, reads requests, answers and changes its contract, and how Entity Framework Core is used for contexts, queries, writes, conflicts and retries. |
| [PowerShell code](000-handbook/300-powershell-code.md) | How PowerShell code handles lists, output, conditions, paths, texts, errors, native programs, web calls, generated code and speed, each rule with its reason. |
| [PowerShell tests](000-handbook/310-powershell-tests.md) | What the Pester tests of the scripts cover, how a test file is built, and the rules for its names, examples, assertions, mocks and skipped tests. |
| [PowerShell pitfalls](000-handbook/320-powershell-pitfalls.md) | Where PowerShell gives a wrong result without an error, in values, lists, hashtables, errors, programs and files, and what to write instead. |
| [Shell scripts](000-handbook/330-shell.md) | How a Bash script and a Git hook are written - the version, strict mode, failures, exit codes, tests, variables, file names, output, comments, form and the checks. |
| [Workflows](000-handbook/340-workflows.md) | Rules for GitHub Actions - what starts a workflow, names, limits and waiting, the pins, permissions and secrets, values and scripts, caches, the runner and the choice of an action. |
| [Security in C#](000-handbook/460-csharp-security.md) | The types and calls with which C# code keeps the security rules - secrets in memory and in records, encryption, comparisons, named pipes, paths, sizes, enums, patterns, strict decoding and metrics. |
| [MAUI rules](000-handbook/480-maui.md) | How a MAUI application for Windows and the Mac is built, binds and starts, and how it handles themes, emphasis, screen readers, dialogues, controls and the form of a Mac application. |
| [Interface rules](000-handbook/490-interface-rules.md) | The rules for every application with a window, on Windows and the Mac, about views, colours, text, dialogues, controls, settings, where it writes and how a change is validated. |
| [Unsafe code and native functions in C#](000-handbook/500-csharp-native-code.md) | When unsafe code is allowed, the limit for stackalloc, how long a method may use borrowed memory, and how a native function is declared and its error code read. |

## Architecture

| Document | Summary |
|---|---|
| [How TF3-DRPC works](100-architecture/005-overview.md) | How the mod and the companion app work together, why there are two parts, and the sources. |

## Development

| Document | Summary |
|---|---|
| [Set up a development machine](200-development/005-setup.md) | Set up a machine for work on the companion app and the mod. |
| [Set up a Mac](200-development/015-setup-macos.md) | The extra steps of the set-up on a Mac. |
| [Build and publish](200-development/025-build-and-publish.md) | Build, test and publish the companion app, and build the release zip. |
| [Work on the mod](200-development/035-mod-development.md) | Run the mod from the checkout and see what it writes. |
| [Testing strategy](200-development/045-test-strategy.md) | What is tested automatically, what needs a person, and how the tests of the companion app are built. |

## Guides

| Document | Summary |
|---|---|
| [Privacy](300-guides/privacy.md) | See what your Discord status tells others, what the app reads and writes on your computer, and what never leaves it. |
| [Settings](300-guides/settings.md) | Open the settings window and choose the look of your status, the language, the theme and the button to the Steam store. |
| [Troubleshooting](300-guides/troubleshooting.md) | What to do when Discord shows nothing or too little, when the app does not start or cannot save its settings, and how to report a problem. |
| [Update and remove](300-guides/update-and-remove.md) | Bring the companion app to a new version without losing your settings, or remove the app and the mod completely. |
| [Your own status text](300-guides/your-own-status-text.md) | Write the two lines of your Discord status and the tooltip of the image yourself, with placeholders for the values of your game. |

## Reference

| Document | Summary |
|---|---|
| [Glossary](400-reference/005-glossary.md) | The terms that the documents use, in one sentence each. |
| [Project status](400-reference/015-status.md) | Where the project stands, and the known limits that are accepted. |
| [The game log](400-reference/025-game-log.md) | Where the game log is, how the app reads it, the lines that matter, and the samples. |
| [Windows and macOS parity](400-reference/035-platform-parity.md) | What differs between Windows and the Mac, and what holds for each difference. |
| [Dependency review](400-reference/055-dependency-review.md) | The facts of this project for the review of a dependency release, namely what it covers, where versions are pinned, what the project lacks and the known workarounds. |
| [The companion app](400-reference/companion/005-overview.md) | What the companion app is, and the outside documentation that its parts rest on. |
| [Companion app architecture](400-reference/companion/015-architecture.md) | The builder, the services, the messages and the source generators of the companion app. |
| [Companion app platform](400-reference/companion/025-platform.md) | The targets, the release zip, the icons, the project settings of the Mac and the check of the game process. |
| [Projects and build setup](400-reference/companion/035-projects-and-build.md) | The projects, their folders, the build settings and the size of the published app. |
| [Portable operation](400-reference/companion/045-portable-operation.md) | The data folder of each system, what the app never writes, the take-over of the old folder on the Mac and the log files. |
| [Single instance](400-reference/companion/055-single-instance.md) | How a second start of the app hands over to the one that runs. |
| [Settings window](400-reference/companion/065-settings-window.md) | The settings window, namely its placement, layout, theme, colours, pickers, accessibility and its look on the Mac. |
| [Settings file](400-reference/companion/075-settings-file.md) | The keys of settings.json, their values and their defaults. |
| [Game states](400-reference/companion/085-states.md) | The states of the game that the app knows, and what Discord shows in each. |
| [Discord connection](400-reference/companion/095-discord-connection.md) | The Discord application, the transport, the limits of an update and the reconnects. |
| [The mod](400-reference/mod/005-mod.md) | How the mod works, its files, and the facts from the runs with the game. |
| [The status line](400-reference/mod/015-status-line.md) | The line that the mod writes to the game log, which is the interface to the companion app. |
| [Presets and templates](400-reference/presence/005-presets-and-templates.md) | What Discord shows, namely the presets, the templates with their placeholders and the store button. |
| [Texts and languages](400-reference/presence/015-texts-and-languages.md) | The texts of the game and of the app in 13 languages, and how each is chosen. |

## Operations

| Document | Summary |
|---|---|
| [CI and the workflows](500-operations/005-ci.md) | The checks that gate main, what this project adds to the local check, and every workflow with its trigger, its jobs, its permissions and its runners, and Dependabot. |
| [The checks of the texts](500-operations/010-text-checks.md) | The rules, parameters and exit codes of the conventions check and of the checks of the pull request text, and the configuration of a project for every check. |
| [Test by hand on Windows](500-operations/015-manual-test.md) | Test the app by hand with the game and Discord on Windows, and where to look when something is wrong. |
| [The check of the PowerShell scripts](500-operations/020-powershell-check.md) | What Test-PowerShell.ps1 checks and formats, its parameters and exit codes, our own rules, the pinned modules and the rules that are off. |
| [Releases](500-operations/025-releases.md) | The version scheme, and how a release of the app and the mod is prepared, published and checked, and how a failed run is repeated. |
| [The local check](500-operations/030-local-check.md) | The parameters, parts and steps of Invoke-LocalCheck.ps1, the project module, the choice of the parts, the stamp, the push, the commit status and the folders. |
| [Review a dependency bump](500-operations/035-review-a-dependency-bump.md) | The commands and steps of this repository for the review of a release of a dependency, from the release notes to the validation beyond the local check. |
| [The .NET steps of the local check](500-operations/040-dotnet-local-check.md) | The ready-made steps that restore, build, test and measure the coverage of a .NET solution in the local check, their parameters, and how a script reads a property of MSBuild. |
| [Test by hand on macOS](500-operations/045-manual-test-macos.md) | What differs on the Mac when the app is tested by hand. |
| [The hooks](500-operations/050-hooks.md) | What the Git hooks pre-commit and commit-msg and the hook of a coding agent refuse, what a computer needs for them, how they are switched on, and where the checks of a project go. |
| [Calibrate the test-run scripts](500-operations/055-calibration.md) | Measure the click points and the screen areas that the test scripts use, for a new screen size or after a game update moves the menus. |
| [CodeQL](500-operations/060-codeql.md) | The workflow and the local step that analyse the C# code and the workflows with CodeQL, the pinned packs, and the filter for results that are no findings. |
| [Scripted test runs](500-operations/065-scripted-runs.md) | Drive the game and the app by script for a test run, from the preparation to the restore of the game's settings. |
| [Third-party notices](500-operations/070-third-party-notices.md) | When New-ThirdPartyNotice.ps1 runs, its parameters and exit codes, where the licence text of a package comes from and how to add a missing one. |
| [The test-run scripts](500-operations/075-test-run-scripts.md) | The scripts that drive the game and the app, how they work, the languages, the screen checks and their limits, the click points and the values to replace. |
| [The script tests on Linux](500-operations/080-script-tests-on-linux.md) | What the step Script tests on Linux runs in its container, what it needs, sees and keeps, and how Invoke-ScriptTest.ps1 runs the script tests by hand. |
| [The choice of the script tests](500-operations/090-choice-of-the-script-tests.md) | Which folders of tests/scripts a run of the local check takes, what the test graph reads, and how the tests run. |
| [The repeat of the local check](500-operations/100-repeat-of-the-local-check.md) | Which results of earlier runs the local check keeps on a branch, what runs again, when everything runs, and the file that holds the results. |
| [The form of a workflow](500-operations/110-form-of-a-workflow.md) | What the step Workflow form of the local check refuses in a workflow and in an action of the repository, each with its reason, and how a comment waives a rule. |
| [The pins of the actions](500-operations/120-pins-of-the-actions.md) | What the local check and Test-WorkflowPin.ps1 ask GitHub about each pinned action, what each finding means, and the exception for an advisory without a fix. |
| [The documentation check](500-operations/160-documentation-check.md) | The parameters, rules and notices of Test-Documentation.ps1, the links into neighbouring repositories, the files that it treats differently, the waiver for a line and the markers of the index. |
| [The pinned tools](500-operations/170-pinned-tools.md) | What the pin of a tool holds, in which file it stands, where the local check takes the tool from, and what to look at when a pin moves. |
| [The spelling check](500-operations/200-spelling-check.md) | What Test-BritishSpelling.ps1 reads, its parameters and its word list, the names that it leaves out, and how a file, a word or a line gets an exception. |

## Knowledge

| Document | Summary |
|---|---|
| [Build pitfalls](600-knowledge/005-build-pitfalls.md) | Traps of the build and the publish of the companion app, each with its cause and the way around it. |
| [Known traps in test runs](600-knowledge/015-known-traps.md) | Traps of the test runs with the game, by hand or by script, and what to do about each. |

## Records

| Document | Summary |
|---|---|
| [2026-10-24 The first release](700-records/005-first-release.md) | The first release of 2026-10-24, with its steps and checks. |
| [2026-12-24 Release 0.1.1](700-records/015-release-0-1-1.md) | What was checked for release 0.1.1 of 2026-12-24 on Windows and the Mac, and the published files. |

## Templates

| Document | Summary |
|---|---|
| [Architecture](900-templates/architecture.md) | Template for a new architecture page. |
| [Guide](900-templates/guide.md) | Template for a new guide page. |
| [Knowledge](900-templates/knowledge.md) | Template for a new knowledge page. |
| [Record](900-templates/record.md) | The template for a record of a test run, a release or another event of one date. |
| [Reference](900-templates/reference.md) | Template for a new reference page. |
| [<Area> review of <YYYY-MM-DD>: findings](900-templates/review-findings.md) | The template for the list of findings of a review of the code, each with its outcome. |
| [Review](900-templates/review.md) | The template for a review of the code with its scope, its reproductions and its result. |
| [Rules](900-templates/rules.md) | Template for a new rules page. |
| [Runbook](900-templates/runbook.md) | Template for a new runbook page. |
<!-- docs-index:end -->
