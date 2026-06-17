# Agents Guide for WhereDidItEnd

Purpose
-------
This document explains how to use autonomous agents (subagents) and recommended agent roles for contributors working on `WhereDidItEnd`. It describes when to delegate work to an agent, how to structure agent tasks, safety and verification steps, and provides examples and troubleshooting tips.

Quick checklist (what I'll do next when using an agent)
----------------------------------------------------
- Identify the task and whether it can be safely automated.
- Pick or create a focused agent (see recommended roles below).
- Provide a concise, deterministic prompt that specifies inputs and expected outputs.
- Run the agent and capture its outputs/artifacts.
- Verify outputs locally: run `dotnet build`, `dotnet test`, and `get_errors` where applicable.
- Review agent changes manually and do NOT commit, push, or apply changes automatically without explicit user approval.

When to use an agent
---------------------
- Repetitive or mechanical tasks: refactoring patterns, generating boilerplate code, tests, or changelogs.
- Bulk analysis or search across the repository (e.g., find usage of a symbol across many files).
- Running or orchestrating multi-step workflows that are well-specified (e.g., regenerate plugin registration and run tests).

When NOT to use an agent
------------------------
- Tasks that require sensitive credentials, private keys, or access to production data.
- Decisions that need domain expertise or non-trivial design trade-offs without human oversight.

Recommended agent roles and responsibilities
-------------------------------------------
The following agent roles are suggestions. Name and implement agents to match your environment and available tooling.

- CodeGen / Refactor Agent
  - Generate or modify source code from a clear specification.
  - Produce a single, minimal patch and a short test plan.

- Test Runner / CI Agent
  - Restore packages, build the solution, run unit/integration tests, and report failures.
  - Commands (run locally or via an agent):

  ```bash
  dotnet restore WhereDidItEnd.slnx
  dotnet build WhereDidItEnd.slnx -c Debug
  dotnet test WhereDidItEnd.Tests/WhereDidItEnd.Tests.csproj -c Debug
  ```

- Linter / Analyzer Agent
  - Run static analysis, identify common style or correctness issues, and optionally suggest fixes.

- Dependency & Security Agent
  - Check dependencies for known vulnerabilities (CVE checks), and suggest minimum safe version upgrades.

- Documentation Agent
  - Generate or update README, API docs, changelogs, or in-repo help files such as this `AGENTS.md`.

- Research / Info-Gathering Agent
  - Collect references, reproduce reported issues, and summarize findings for a human reviewer.

How to craft agent tasks (best practices)
----------------------------------------
- Be small and deterministic: one agent task should do one clear thing.
- Provide exact inputs (file paths, commands to run) and define expected outputs (files changed, tests passing).
- Require the agent to produce a checklist of verification steps and a brief summary of changes.
- Ask the agent to avoid touching unrelated files and to minimize diffs.

Example run_subagent usage (pseudocode)
-------------------------------------
The actual agent names available in your environment may differ. Replace `AgentName` with an agent that exists in your toolset.

```text
run_subagent(task: "Run unit tests and produce failing test summary", agentName: "TestRunnerAgent")
```

Agent outputs and verification
------------------------------
- Always require the agent to output:
  - A short human-readable summary of what it did.
  - The exact patch/diff it proposes (or the list of files created/modified).
  - A reproducible command sequence to validate the changes locally.

- After an agent proposes code changes, do the following locally before accepting the patch:
  1. Inspect the patch manually.
  2. Run `dotnet build` for the affected projects.
  3. Run `dotnet test` for the test projects.
  4. Run the project's linter/static analyzer if available.
  5. Run `git status` / `git diff` to confirm only intended files changed.

Security and privacy
--------------------
- Never send secrets, credentials, or private data to an external agent.
- Agents should be treated as untrusted helpers: always review their output before merging.

Agent commit & push policy
--------------------------
- Agents MUST NOT commit, push, or modify the repository history (git operations) on their own.
- Agents should produce one of the following instead of performing VCS operations:
  - A patch/diff (unified diff or applyable patch file)
  - A list of files created/modified with the exact content or suggested changes
  - A step-by-step reproducible command sequence that a human can run to apply changes
- If a user explicitly requests an agent to apply changes and commit/push them, the request must be explicit and unambiguous. In that case the agent must also:
  1. Output the exact commands it will run (e.g., git add, git commit -m "...", git push) and wait for final confirmation.
  2. Run build and test verification (`dotnet build` / `dotnet test`) and report the results before committing.
  3. Include a short human-readable summary describing the rationale for the change.
- Agents that produce scripts to apply changes should ensure those scripts are idempotent and safe to run locally, and must not contain secrets or credentials.


How to add a new agent (template)
---------------------------------
When adding a new agent type to your environment, document it in `AGENTS.md` with:
- Agent name and short description.
- Intended inputs and outputs.
- Example tasks and commands.
- Expected resource limits (time, CPU, memory) and permissions.

Troubleshooting
---------------
- Agent produced a large or unclear patch: ask it to re-run with stricter constraints (single-file, single-responsibility).
- Tests fail after agent changes: run `dotnet test` and inspect failing test stack traces; revert the agent changes if necessary and iterate.
- Agent couldn't find files: ensure paths are relative to repository root and pass absolute paths when required.

Lessons learned from executable-format work
-------------------------------------------
- Prefer a real sample file plus source-backed references before adding a new executable parser; extension names are not enough.
- Confirm the parser can explain the sample's actual on-disk structure, then backfill richer metadata such as segments, overlays, imports, exports, and strings.
- Keep executable plugins ordered so specific parsers run before generic fallbacks, and document the UniqueId alongside the plugin entry.
- Add one parser-focused test against a real sample and one rejection test for a non-matching file.
- If a plugin is synchronous in practice, return `Task.FromResult(...)` instead of adding fake async flow.
- When a format-specific import/export story is heuristic, keep the code conservative and make the information output explicit about what was actually found.
- For volume icons, separate storage from presentation: populate `Volume.Icon` during scan/import, then make the volume tree render that bitmap first and only fall back to the generic volume glyph when the bitmap is missing.
- If a scan-time icon source has precedence rules, encode them in one resolver so the UI does not need to guess which source won. `.VolumeIcon.icns` should win over `AUTORUN.INF`, and `AUTORUN.INF` should only be consulted when the ICNS file is absent or unusable.

Contacts and escalation
-----------------------
For design or policy decisions, open an issue or contact the repository maintainers in the usual channels. Treat agent suggestions as draft proposals until reviewed by a human maintainer.

Appendix: useful local commands
------------------------------
- Restore packages: `dotnet restore WhereDidItEnd.slnx`
- Build solution: `dotnet build WhereDidItEnd.slnx -c Debug`
- Run all tests: `dotnet test -c Debug`
- Show repository status: `git status --porcelain`

---
This file is intended to evolve with the project — please update `AGENTS.md` when you add new agent tooling or change workflows.
