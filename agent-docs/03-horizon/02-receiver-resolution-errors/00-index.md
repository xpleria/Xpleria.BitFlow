# Receiver resolution errors

- **Status:** horizon: idea
- **Note:** Waits for an error-handling policy. Receiver *callback* failures are already isolated and logged (ordered delivery, 0.2.0); resolution failures are not.

## Idea

The read-only provider has a TODO to add try/catch around receiver resolution.

## Why not staged / staging condition

Not staged: the intended error policy has not been specified. Stage when the handling policy is decided and work is committed.

## Sources

``src/Xpleria.BitFlow/Providers/ReadOnlyDataProvider`4.cs``.
