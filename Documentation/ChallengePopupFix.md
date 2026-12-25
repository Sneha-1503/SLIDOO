# Challenge result popup repair

The SampleScene result popup uses an existing Panel prefab. Its six references in ChallengeRuntime were empty after the prefab replacement, causing a startup exception and a further exception when showing a win/loss result.

## Changes

- Reconnected the existing panel, title, details, action label, action button and menu button using serialized prefab-instance references.
- Retained the authored panel artwork. Reused the existing blank golden button sprite so Play again, Retry round and Next round can appear as live text instead of a baked Continue image. Enabled both labels and separated button hit areas.
- Continue is accepted only while a result is waiting. Repeated event delivery cannot skip a Marathon round or start a second retry. A failed progression transaction leaves the result open.
- Setup Challenges now repairs missing result references even when the hub is already installed; it does not recreate the existing hub.

## Runtime validation

`ChallengePopupValidation.Run` is an editor batch entry point restricted to the disposable project copy with `WorldMetaValidation` in its product name. It never runs against the real game's PlayerPrefs. Runtime errors fail the run.

The test starts real challenges, regenerates each puzzle's authored solution from its seed, and sends tile taps through BoardManager through to the completion animation and GameManager result callback. Visual animation delays are shortened in the test only. Time expiry is triggered by advancing the runtime deadline; move-limit failure uses the normal move counter and callback.

Covered flows:

- Time Rush win, reward persistence, Play again, timer loss, retry and return to the hub.
- Move Master move-limit loss, retry with reset moves and a subsequent win.
- Memory Master preview followed by a completed puzzle.
- All five Marathon rounds, Next round, retry on the same round with one fewer life, final completion, a fresh run with three lives, and exhaustion of all lives.
- Duplicate Continue, completion and failure delivery; button pointer hit testing; no normal-level meta credits from challenge results; disk save reload.

Final result: **109 Unity runtime checks passed with no runtime errors or missing-reference warnings**. Offline rules regression: 269 economy/collection and 2,500 challenge checks pass. Captures and the detailed desktop runtime result are in `output/challenge-popup/validation-summary.md`. Android device testing remains separate.
