# SLIDOO weekly leagues

## Local preview and editing

Open SampleScene. Under [ POPUPS ] → [ Popup_Profile ] → LeaderboardPopup → FirebaseRankings → Panel, edit Tab_League and League. The hidden League Row Template under Group Scroll → Content controls all live rows. Edit the badge list and zone colours on [ POPUPS ] → League Hub. League Rewards and Weekly Result are separate editable objects there. The profile shortcut is under LeaderboardPopup → Your Stats → League Stats.

In Play Mode, turn on Show Sample Rankings on PlayerProfileUI and open Leaderboard → League. The sample group only runs in the Editor. On the League Hub component use Preview weekly result in Play Mode to review confetti and the badge entrance. The preview cannot credit the wallet. The installation menu only creates a missing layout. The saved scene already includes the layout.

## Week and scoring

A player who has joined Global enters a group after posting positive weekly LP. A group holds up to 30 players of one tier. No score means no group or demotion that week. The leaderboard uses weekly LP descending, stars descending, moves ascending, milliseconds ascending, first achieved timestamp, then UID for deterministic exact ties. Only verified weekly slots count. The first 120 slots are normal levels, one per mode and level. Replays and challenge slots do not increase the three-level eligibility count. Both weekly scores and cloud progress must sync before Monday 00:00 UTC.

Full groups promote the first five eligible positions and demote the last five. A top-five player with fewer than three distinct levels stays in place without a prize. Small groups use the nearest sixth, minimum one per side for groups of two or more. A solo player can earn a prize but cannot advance. Bronze has no demotion and Legend has no promotion.

The server calculates amounts in functions/rules.js. Update the corresponding League Hub display values and power-up descriptions when changing the server table. A weekly result remains pending until claimed or acknowledged. Firestore transactions record cumulative grants by account and each save records its applied totals. An interrupted response is reconciled on a later sync. Test a fresh install and a second device using the same account before release.

## Activation

The local firestore.rules file begins partway through a rule. Do not publish that file. This deployment configuration contains only the leagues functions codebase. Keep the existing published rules and compare them with the intended permissions before release. Client reads and writes to leagueProfiles (including eligibility and results), leaguePools and leagueGroups must already be denied. Only the server service account should access them. Verify that the published weekly board already enforces the server week. Server settlement trusts the existing client-reported LP and cloud progress. It does not validate individual moves.

Use the Firebase project tied to the Android app, slidoo-36f2e. Verify access, billing, default database location and functions region before the production rollout. The Android bridge currently targets us-central1. Use a signed-in Firebase CLI from the project root after these checks.

```powershell
npm.cmd ci --prefix functions
firebase deploy --only functions:leagues --project slidoo-36f2e
```

The four exports are league (authenticated HTTPS API), leagueEntry (new weekly scores), leagueEligibility (cloud progress updates) and leagueMonday (scheduled settlement). No new composite indexes are used by the league code. Existing weekly rankings still require the LP index. Accounts with a weekly score from before deployment should open the updated game in that week to enroll.

## Verification

Run the Node rules tests with npm.cmd test --prefix functions. To include transactional tests, set FIRESTORE_EMULATOR_HOST to a fresh local emulator for demo-slidoo-league. The tests skip database writes when the emulator variable is absent. Run dotnet run --project Tests/CloudSave/CloudSave.Tests.csproj for the Unity wallet adapter checks.

Before release, test Android login with two accounts, a completed online week, missed claims, interrupted network, sign-out during a request and a second-device restore. Confirm the result in the app and the corresponding server records. No production deployment is performed by the Unity editor menu.
