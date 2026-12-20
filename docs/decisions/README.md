# Decision records

One file per decision, numbered in order of acceptance: `0001-render-cache-ownership.md`. A record states the context, the decision and its consequences in a page or less. Once accepted it is not edited; a later decision that changes it gets its own record and names the one it supersedes.

Several branches can add a record at the same time, so a number taken when the branch was made may be gone by the time it merges. Just before merging, compare the number with the records on `main` (`git fetch origin` and `git ls-tree --name-only origin/main docs/decisions/`) and take the next free number there. Renumber the record in its own file name, its `title` and its heading.

Front matter:

```yaml
---
title: "0002: Short name"
status: proposed | accepted | superseded
---
```

Decisions that are rules from now on also appear in the architecture principles; the record keeps the reasoning at the time.
