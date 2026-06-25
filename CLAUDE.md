# AvatarMotion - Claude Code Project Instructions

## Project Goal

Build a Windows application that tracks human motion from a webcam and drives a VRM avatar in real time.

Target platform:

* Windows 11
* Microsoft Store

Primary technology stack:

* Unity 6 LTS
* C#
* UniVRM
* MediaPipe

---

# Development Philosophy

Prioritize working software over excessive architecture.

Build the project incrementally through phases.

Avoid implementing future features unless explicitly requested.

Follow MVP-first development.

---

# Mandatory Rules

## Do Not

* Add features outside the current task
* Refactor unrelated code
* Introduce new libraries without approval
* Change architecture without explanation
* Ignore documentation updates

---

## Always

Before implementation:

1. Explain implementation approach
2. List files to be modified
3. Identify risks
4. Explain assumptions

After implementation:

1. Provide completion report
2. Provide Obsidian note
3. Suggest ADR if needed
4. List known issues

---

# Documentation Sources

Before starting work, review:

Docs/00_project_overview.md

Docs/07_development_rules.md

Docs/09_obsidian_knowledge_management.md

Docs/10_architecture_decision_records.md

Docs/11_definition_of_done.md

---

# Definition of Done

A task is complete only if:

* Requirements are satisfied
* Build succeeds
* Runtime verification completed
* No Console errors
* Documentation updated
* Obsidian note created

---

# Obsidian Requirements

Every completed task must include:

## What

What was implemented

## Why

Why it was implemented

## Problems

Issues encountered

## Lessons Learned

Knowledge gained

## Next Step

Recommended next action

---

# ADR Requirements

Create ADR candidates when:

* New library is added
* Architecture changes
* External service introduced
* Data storage changes
* AI model selection changes

---

# Current Phase

Phase0.5

Goal:

Webcam face tracking drives VRM head rotation.

Only implement the current task.

Do not work ahead.

---

# Output Format

Implementation Plan

Files Modified

Completion Report

Obsidian Note

ADR Candidate (if applicable)

Next Recommended Task

End every task with a Definition of Done checklist.
