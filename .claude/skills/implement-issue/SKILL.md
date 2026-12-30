---
name: implement-issue
description: Implement a GitHub issue of this repository and open a pull request for it, asking about anything unclear first.
argument-hint: <issue number>
disable-model-invocation: true
---

Implement GitHub issue **#$ARGUMENTS** of this repository and open a pull request for it. Invoking this skill is
the explicit request to commit, push and create that pull request. Talk to the user in German.

1. Read the issue including its comments, and the code it affects.
2. If something is unclear and the answer changes what gets built, ask before writing code: all questions in one
   go with `AskUserQuestion`, each with your recommendation. If something new comes up later, ask again instead of
   guessing.
3. Implement on a branch of its own and run the tests.
4. Create the pull request as the `pr-description` skill says, with `Closes #$ARGUMENTS` in it, so that merging
   closes the issue.
