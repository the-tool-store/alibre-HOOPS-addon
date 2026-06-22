# alibre-HOOPS-addon — Code Review (Correctness)

**Date:** 2026-06-20
**Scope:** Second-opinion review, code only (correctness bugs). 13 C# source files reviewed.

**Summary: 9 bugs — 7 High, 2 Medium**

The dominant issue is a recurring explicit-interface-implementation mismatch: most command classes define their real input-handler logic in `public void On*` methods, but the `IAlibreAddOnCommand` interface actually declares those handlers as `bool`-returning. The host therefore dispatches through the explicit `bool IAlibreAddOnCommand.On*` members, which either throw or no-op, leaving the public logic dead code.

## High

- **cmd1.cs:63-98** — All explicit interface members (`IAlibreAddOnCommand.OnClick/OnDoubleClick/OnMouseDown/OnMouseMove/OnMouseUp/OnKeyDown/OnKeyUp/OnEscape/OnMouseWheel`) `throw new NotImplementedException()`. These are what the host invokes via the interface (the `public void On*` overloads have a different return type and are not interface implementations), so any mouse/keyboard event — including Escape — throws instead of running the intended no-op / terminate logic.

- **cmd3.cs:100-135** — Same defect: the real handlers are `public void` (e.g. right-arrow logic at lines 66-73, `OnEscape` at 81-85 that stops the timer and terminates), but the host calls the explicit `bool` versions which all throw `NotImplementedException`. The arrow-key motion and Escape termination never run; events throw.

- **cmd4.cs:102-137** — Identical pattern; explicit interface handlers throw, so the public arrow-key (67-75) and `OnEscape` (76-80) logic is unreachable and input throws.

- **cmd5.cs:108-143** — Identical pattern; explicit interface handlers throw, shadowing the public arrow-key and Escape logic.

- **cmd6.cs:91-126** — Identical pattern; explicit interface handlers throw, shadowing the public arrow-key and Escape logic.

- **cmd7.cs:81-116** — Explicit interface handlers throw `NotImplementedException`; notably the public `OnDoubleClick` (lines 58-61) is meant to terminate the command via `OnEscape`, and the public `OnEscape` (68-73) does cleanup, but the host calls the throwing explicit versions instead, so double-click and Escape throw rather than terminating.

- **cmd8.cs:117-152** — Explicit interface handlers throw. The meaningful `public OnDoubleClick` (54-66) prompts the user and generates the STL is never invoked by the host (the explicit `IAlibreAddOnCommand.OnDoubleClick` at 121 throws), so the command's primary feature is dead and double-click throws.

## Medium

- **cmd9.cs:128-139** — The explicit interface handlers `return false` (no throw), but they shadow the real `public void OnKeyDown` (right-arrow motion, 73-81) and `public void OnEscape` (stops timer + terminates, 82-86). Because the host calls the explicit versions, the arrow key does nothing and Escape neither stops the `System.Windows.Forms.Timer` nor terminates the command — the timer keeps firing `InvalidateCanvas` after the user tries to exit (resource/lifetime leak).

- **cmd12.cs:64-67** — `OnTerminate()` calls `commandSite.Terminate()`. `OnTerminate` is the framework's notification that the command is already being torn down; calling `Terminate()` from within it risks reentrant termination, and combined with `OnEscape` (59-63) and `OnComplete` (46-51) also calling `Terminate()`, the command can invoke `Terminate` multiple times on one teardown.

## Notes

- **cmd2.cs** correctly declares its handlers as `public bool On*` matching the interface (no throwing/shadowing variants) and is the only command file free of this defect.
- **cmd10.cs** and **cmd11.cs** use non-throwing `return false` explicit/public handlers with no meaningful shadowed logic lost, so they are functionally acceptable (no bug reported).
- **AlibreAddOn.cs** — `WpfOverlay.BuildRibbon` only wires the single hard-coded "Draw" button to `Subs[0]`; not a correctness bug, just incomplete UI.

---

## Fixes applied — 2026-06-20

- **[High] cmd1/cmd3/cmd4/cmd5/cmd6/cmd7/cmd8.cs** — each explicit `IAlibreAddOnCommand.On*` member now calls the corresponding public handler and returns the bool per cmd2's conventions (OnClick/OnDoubleClick → `false`; mouse/key/Escape/wheel → `true`), instead of `throw new NotImplementedException()`. Public methods unchanged.
- **[Medium] cmd9.cs** — explicit interface handlers now delegate to the public logic (arrow-key motion and Escape stop-timer/terminate now actually run).
- **[Medium] cmd12.cs** — `OnTerminate()` no longer calls `commandSite.Terminate()` (avoids reentrant termination); it is now a no-op with no other cleanup to retain.
- **Open item:** `OnRender` in cmd1/cmd7/cmd8 still throws `NotImplementedException` — out of the reviewed handler scope; flag if you want it made a no-op to match cmd2.

*Caveat: changes applied to source; not verified by build.*
