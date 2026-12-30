# Potter’s Craft Development Toolkit

This optional code mod runs checks against the installed player mod in a local Creative world. It requires server control and skips dedicated servers. The player project excludes toolkit sources. The toolkit resolves the loaded kiln type at runtime so it never ships or loads a second copy of PottersCraft.dll.

## Windows workflow

Use PowerShell 7.4+, Git, .NET 10 and Vintage Story 1.22.8. Run from the repository root. Pass `-GameDir` to override the default VSL game directory. The script assumes the standard roaming VintagestoryData folder.

1. Run `./toolkit/Dev.ps1 Check` during edits. This builds the player project in Release and runs the offline tests. Read `obj/offline-tests.log` for details.
2. Run `./toolkit/Dev.ps1 Build` before a playtest. This includes Check, builds the toolkit, stages it under `toolkit/bin/devmods` and packages the player DLL, manifest and assets in `dist`. Review new assets with Git before distribution. Only distribute the player zip.
3. Fully exit the game before replacing either mod. Back up the previous player zip outside Mods. Keep one matching `PottersCraft-<version>.zip` in Mods. The script leaves that installation alone. A DLL mismatch warning means the installed build differs from dist. The comparison covers the DLL only.
4. Run `./toolkit/Dev.ps1 Launch -Once` and open a Creative test world. This adds the development folder for that process and runs all checks on the first eligible join. Omit `-Once` for manual commands only. A normal launch leaves the toolkit out.
5. Run `./toolkit/Dev.ps1 Report` to see the latest run. Check the timestamp and suite before interpreting a pass. Each command writes its own UTC JSON file under `%APPDATA%/VintagestoryData/PotteryToolkit`. A failed check makes Report fail. Look for `[PotteryToolkit]` in server-main.log for exception details.

Report prints totals and failures by default. Use `./toolkit/Dev.ps1 Report -Details` for individual timings and results.

## Workshop controls

Use `./toolkit/Dev.ps1 Launch -Once -Watch` to run the suite and record the selected slot, held stack and targeted pottery station info. Toggle recording with `.pcview` in local Creative chat. Run `./toolkit/Dev.ps1 View` to read the last snapshot. Its UTC timestamp changes only when the sampled text changes (checked twice a second). The file remains after exit.

While targeting a pottery block within five blocks in local Creative, use Alt+K for the low kick point, Alt+N/E/S for the north, east and south marks or Alt+C for center. These only aim the camera. Click manually.

With server control in a Creative test world, `/pcstock wheel` needs seven empty hotbar slots and `/pcstock kiln` needs six. Each adds parts and supplies, preserves occupied slots and leaves one empty hand. Skip these commands when testing recipe discovery.

## Rerun in chat

| Command | Coverage |
| --- | --- |
| `/pctest recipes` | Wheel frame, kiln base recipe and ingredient consumption, empty buckets, water consumption, four doses of each glaze, glaze brush, knife and four tile blanks |
| `/pctest firstjug` | Throw a blue jug on a temporary balanced wheel, dry and trim it, fire twice without glaze and check a 3.75 L fill |
| `/pctest vessels` | Signed blue bowls, jugs and crocks with distinct profiles and a legacy control through both firings, plus a serving of stew in an unglazed fired bowl |
| `/pctest tiles` | Four tiles through both firings with three glazes and one bare control |
| `/pctest mixed` | A signed bowl, unsigned tile, signed jug and signed crock. Reject wrong-stage inputs before the kiln fills and verify marks after each firing. |
| `/pctest raku` | Both station recipes, wooden and copper tongs, three shapes, timed reduction, profiles and signed finishes |
| `/pctest wire` | Bare-wheel cut timing, retained tool, duplicate rejection and jug remount |
| `/pctest food` | Compare eight simulated hours of meal aging for three glazes against same-color controls. Check vessel capacity, opening, resealing and serving between signed crocks. |
| `/pctest burnish` | Check quartz passes across a wire cut and remount. The vessel and Raku suites also check finish retention. |
| `/pctest pair` | Twelve simulations covering shared stations in both player orders |
| `/pctest stress` | Repeat rack collection across 64 pieces with 256 extra pickup attempts |
| `/pctest all` | All 37 checks in one report |

## Two-player simulations

In local Creative, run `/pctest pair` and read `./toolkit/Dev.ps1 Report -Details`. Each scenario uses two private inventories and calls the installed mod's station methods in sequence. A is a Potter using the sun stamp and B is a non-Potter using the moon. Repeat with B going first.

- **Wheel (03, 04, 09, 10)** checks contested clay loading, both kick durations, shared shaping and trimming, competing stamps and collection by the other player. Reload after signing, during final drying and after pickup.
- **Kiln (06, 09, 10, 21, 35)** checks two signed bowls and an unsigned control through both firings, alternating fuel contributions, rejection during cooling, competing glaze doses and collection of the last piece. Reload while firing and after each pickup.
- **Wire and rack (05, 09, 10, 28, 31)** check wet cuts, competing wire cuts, a bat return, separate pot pickup, remounting, shared polishing and trimming. Both shelf positions are tested against a differently marked control.
- **Raku (25–27)** checks competing extraction, a hot jug handoff, copper and expired-window smoke finishes, tool retention and collection after restoring a covered chamber.

The paired checks serialize temporary stations to bytes and restore fresh instances in memory. Only private timers are accelerated. The separate stress check uses seed 600 to vary shelves, players and the point of reload during repeated pickup attempts. Rerun `/pctest stress` to reproduce a failing round.

Keep the [multiplayer checklist](../MULTIPLAYER-TESTS.md) open for real clients. These checks supply class and identity directly. They cannot verify login, claims, network timing, client views, reconnects, disk saves or real server restarts. Test the four glaze patterns traded in 35 with players too.

The mixed check covers the kiln rules in [multiplayer check 24](../MULTIPLAYER-TESTS.md). Two players still need to verify synchronization and shared access.

Batch checks per launch. Rerun a suite to reproduce a failure in the loaded build. Restart after changing DLLs or assets. Keep manual testing for aiming, visuals, handbook discovery, Survival progression, natural firing time, actual save reloads and multiplayer.

The firing checks use a temporary kiln, dummy hand and captured outputs. They adjust only the serialized kiln deadline and reconstruct the entity in memory. They leave the world clock alone. If the kiln method or save keys change, update the fixture alongside them.
