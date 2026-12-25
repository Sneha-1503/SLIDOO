# SLIDOO leaderboard rollout

1. In the Firebase project used by the Android build, open Firestore Database → Indexes → Composite → Create index. Use collection ID **starLeaderboard** and query scope **Collection**. Add the fields below in this order. This one index covers global and weekly queries. Wait until it is enabled.

| Field | Order |
| --- | --- |
| lp | Descending |
| stars | Descending |
| moves | Ascending |
| millis | Ascending |
| achievedAt | Ascending |

2. In Firestore Database → Rules, compare the published rules with [firestore.rules](firestore.rules). Preserve any independent production changes. Publish the updated rules, including validLP, improved and the global and weekly matches. Keep the earlier star-only rule for old accounts. The [index definition](firestore.indexes.json) describes the new index only.
3. Install the updated Android build. Open Leaderboard with a signed-in account and join or refresh. Existing members migrate on their next sync. A migrated account needs the updated build to post future scores. Old star-only documents are excluded from the LP query until migration. Existing friend IDs are unchanged.
4. With two test accounts, verify Top 15, personal rank, and accepted friends. Complete a level, refresh, replay with a weaker result, and check that the LP did not stack. Confirm that a weekly entry appears after a verified win. The Monday boundary is 00:00 UTC. Unverified wins count for lifetime only.

## Scoring

Each level retains its highest single run LP. Equal scores keep fewer moves, then lower elapsed time. The stars tie-break uses the best star rating for each level. The final tie-break uses the first server publication of the current score and tie-break values. A name or avatar edit keeps that timestamp.

Normal base LP per star is 10, 20, 30 or 50 by mode. The move target is the three-star budget for the current control. The time target is two seconds per target move with a 15 second minimum. Bonuses are 15 for moves, 10 for time, 10 for no power-up and 15 more for achieving all three. Legacy progress gets base LP only.

Time Rush and Move Master award 20, 40, 60 or 100. Memory Master awards 25, 50, 75 or 120. A full marathon awards 200. Each challenge difficulty counts once per board. Total maximum is 16,810 LP.

Firestore enforces ownership, field types, score bounds, monotonic updates, server timestamps and the current week. Gameplay results are client-computed. Independent validation of each move would require a trusted backend before offering prizes.

## Local tests

Run the Economy and CloudSave projects under Tests with dotnet run. For the Firestore emulator test, place the official cloud-firestore-emulator-v1.19.8.jar in RecoveryEvidence and run python Tests/Leaderboard/firestore_check.py from the repository root. The emulator uses a disposable demo project on loopback.
