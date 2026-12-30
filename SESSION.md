# Potter’s Craft session handoff

## Resume here

Dark Superflat Place is the local Creative workshop on Vintage Story 1.22.8. The first-jug walkthrough ended near the wheel, kiln and water at (-23, 3, 0). Slot 4 holds the finished jug. We used Creative supplies and time skips. The player balanced the wheel manually.

The installed 0.14.0 ZIP predates the held dimensions and handbook fix in `9d5487e`. Fully quit before swapping builds. Next, test the rebuilt ZIP for a single dimensions line and follow **Pottery — Start here** through the revised jug instructions. Refresh the multiplayer package after verification.

## Last verification

- Release builds and offline checks passed. Toolkit 0.4.0 passed 24/24 in Dark Superflat Place against the installed mod. The temporary jug retained its shape through two firings and held 3.75 L. The text view identified the jug in slot 4.
- Still to check manually are station text, camera shortcuts during balancing and supply kits on a spare hotbar. Multiplayer remains open in [the playtest checklist](MULTIPLAYER-TESTS.md).

## Keep playtests short

Run `./toolkit/Dev.ps1 Check` during edits. With the game closed, run `./toolkit/Dev.ps1 Build`, confirm the intended player ZIP is installed, then run `./toolkit/Dev.ps1 Launch -Once -Watch`. Join the Creative workshop once.

Use `./toolkit/Dev.ps1 Report` for totals and failures and `./toolkit/Dev.ps1 View` for the last target and held item. Check timestamps. Rerun only the affected suite in chat, such as `/pctest firstjug`. Save screenshots for visual comparisons, handbook navigation and unexpected behavior. See [toolkit controls](toolkit/README.md).
