# Sliding World prefab verification

Unity 6000.1.17f1 passed 38 Edit Mode and Play Mode checks in the isolated project. The input SampleScene, the nine prefab files, their metadata, the six atlas textures and their metadata matched the working project. The player save used for this test belongs to the isolated project.

- The scene contains the root world prefab and both entry buttons. Each island is a nested prefab with nine slots, nine tile views, a separate empty slot and saved controls.
- A test-only scene moved Quiet Lake's centre slot by (4, -3), saved the override, then reopened it. The river tile slid into the moved slot and activated the water overlay.
- Both entry buttons opened the same scene object. Closing and reopening kept one reward per click.
- All six map buttons displayed their boards. Dropping the Festival tile into the empty slot completed the island. JSON restoration retained completion.
- Normal wins, replays and legacy star backfill passed. No device build or live network sync was performed.

The isolated Unity log is in `validate.log`. The scene shipped in the workspace uses the original slot positions.
