---
title: Keeping a record of what happens in test runs (direction)
status: proposed
date: 2026-12-19
---

# Keeping a record of what happens in test runs

This is a direction, not a staged plan. It says what is missing and where a solution should go, and leaves the design open. It is not tied to a version: it is test tooling with no effect on the public API, so it can be done in 5.x or 6.x.

## Summary

- A test run only tells whether a test passed. It does not tell that a test needed four retries before it passed.
- Coding agents have no memory of earlier sessions, and people forget. So a test that is flaky today is found again from scratch next month.
- Direction: write down what was unexpected in a test run, in a place a later run or a later session can read. Then decide about retries from that record, not from a guess.

## The problem

- The regression test has `[Retry(5)]` (`Tests/Mapsui.Rendering.Skia.Tests/MapRegressionTests.cs`). A test that fails four times and passes the fifth time is reported as passed.
- The retries were added when the tests still used the network. Since the tests replay recorded responses, the network is no longer a reason. Whether the retries are still needed for another reason (timing, threads, rendering) is not known, because nothing counts them.
- Removing the retries on the assumption that the tests are now stable is a guess. Keeping them hides flakiness. Both are worse than knowing.

## Direction

- **Record the unexpected, not everything.** A retry that was needed, a test that came close to its time limit, an error that was logged but expected. A normal pass leaves no record.
- **Keep it where the next run can find it.** A later failure should come with what was seen before: "this test also needed retries on these dates".
- **Readable by people and by agents.** Plain text or JSON, no tool needed to read it.
- **Local runs and CI both.** Flakiness often shows on one platform or only on the build server.
- **Decide about `[Retry(5)]` from the record.** No retries seen for a period: remove them. Retries seen: investigate that test, and keep the retry only with the reason next to it.

## A first step that needs no design

Print one line per retry in the regression test, with the sample name and the attempt number, and count those lines in the CI log. That already answers whether `[Retry(5)]` is in use at all.

## Open points

- Where the record lives: files in the repository, a CI artifact, or the cache of the CI run. Files in the repository are visible to agents but cause commits from test runs.
- Whether this is tooling of this repository or a general tool. The maintainer has a tool for evaluating test runs in another project; it may fit here.
- What counts as unexpected besides retries.
- How long to keep entries.

## Related

- [Generic HTTP caching for samples and tests](../done/generic-http-caching-for-samples-and-tests.md): its step "reduce `[Retry(5)]`" waits for this record.
