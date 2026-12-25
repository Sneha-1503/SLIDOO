# Challenge popup validation — 16 December 2026

**PASS: 109 Unity runtime checks.** Final log: `unity-validation-final.log`. No runtime errors, missing-reference warnings, or exceptions occurred in this run.

Tested in Unity 6000.1.17f1 using an isolated project copy and a separate product-name preference store. The actual user's saves were not modified by testing.

| Flow | Result |
| --- | --- |
| All six serialized prefab-instance references | Resolved |
| Visible dynamic button labels and separate hit areas | Passed |
| Time Rush win, Play again, timeout loss and retry | Passed |
| Move Master move-limit loss, retry, and win | Passed |
| Memory Master preview and win | Passed |
| Marathon rounds 1–5, next round, same-round retry | Passed |
| Marathon completion, fresh run and all lives exhausted | Passed |
| Continue/Menu pointer raycasts and click callbacks | Passed |
| Duplicate Continue, completion and failure events | No skipped rounds, duplicate rewards or duplicate life deduction |
| Coins and Marathon completion after disk save reload | Preserved |
| Challenge results versus normal-level meta credits | No meta credit granted |

Regression: **269 economy/collection checks and 2,500 challenge-rule checks passed.** Unity runtime and editor compilation passed with existing unrelated compiler/font warnings.

The test solves generated puzzles through real BoardManager tile taps. It shortens visual animation delays in the disposable test scene. Timeout and move-limit tests force the relevant boundary through the existing runtime fields/callbacks. Pointer taps are simulated through Unity's EventSystem after popup layout, not physical Android input.

Inspected captures: `challenge-win.png`, `challenge-lose.png`, `marathon-next-round.png`, `marathon-retry.png`, `marathon-complete.png`. Android hardware touch/performance QA was not performed. No build was published.
