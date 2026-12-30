# Potter’s Craft session handoff

## Resume here

Dark Superflat Place is the local Creative workshop on Vintage Story 1.22.8. The first-jug walkthrough ended near the wheel, kiln and water at (-23, 3, 0). Slot 4 holds the finished jug. We used Creative supplies and time skips. The player balanced the wheel manually.

The installed 0.14.0 ZIP and [multiplayer pack](playtests/PottersCraft-Multiplayer-0.14.0.zip) include the fixes in `9d5487e`. The previous build is in PotteryBackups. Fully quit before swapping builds. Next, run 01–08 with two players on a private dedicated server using a working copy of Workshop.vcdbs. Save a copy of RESULTS.txt for each session.

## Last verification

- Release builds and offline checks passed. Toolkit 0.5.0 passed 28/28 against the updated ZIP. Its temporary jug retained its shape through both firings and held 3.75 L. The text view reported both kiln and wheel prompts.
- Four checks in `/pctest pair` passed with each simulated player going first. They cover parts of 03, 04, 06, 09 and 35 using private inventories. Keep those tests open for two connected players.
- In Dark Superflat Place the empty wheel points to **Pottery — Start here**, the first result for “pottery”. **Go to firing** opens the kiln guide and the return link works. The guide explains how to fire bare bisque with fresh fuel. The saved jug tooltip showed height 4/5 and rim 2/6 once, with 3.75 L of water.
- Camera shortcuts during balancing and supply kits on a spare hotbar still need manual checks. Multiplayer remains open in [the playtest checklist](MULTIPLAYER-TESTS.md).

## Keep playtests short

Run `./toolkit/Dev.ps1 Check` during edits. With the game closed, run `./toolkit/Dev.ps1 Build`, confirm the intended player ZIP is installed, then run `./toolkit/Dev.ps1 Launch -Once -Watch`. Join the Creative workshop once.

Use `./toolkit/Dev.ps1 Report` for totals and failures and `./toolkit/Dev.ps1 View` for the last target and held item. Check timestamps. Rerun only the affected suite in chat, such as `/pctest firstjug`. Save screenshots for visual comparisons, handbook navigation and unexpected behavior. See [toolkit controls](toolkit/README.md).
