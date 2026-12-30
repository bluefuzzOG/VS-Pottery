# The Potter’s Craft multiplayer playtest

Use a fresh copy of this checklist for each build. An unchecked box means untested. Record **pass**, **fail** or **blocked** against each ID in your session notes. Keep this file as the reusable plan.

## Set up

[Download the v0.14.0 multiplayer pack](https://github.com/bluefuzzOG/VS-Pottery/raw/main/playtests/PottersCraft-Multiplayer-0.14.0.zip) and read the [workshop map, supplies and host instructions](MULTIPLAYER-WORKSHOP.md).

- Use a disposable Survival world on a dedicated server. Install the same mod zip on the server and both clients. Record the game version, mod version, commit or zip hash, other mods and class recipe setting.
- A chooses Potter. B chooses a different class. Start both without admin rights in a shared workshop. Ask the host to prepare a separate claimed area and handle restarts.
- Start with **Class exclusive recipes** enabled. Use the in-game handbook for recipes. Keep one unsigned bowl and make two more in the same clay, one signed by each player. Repeat the inspection tests with a crock and jug.
- If time is short, run 01–08 first. Stop and record a crash, lost item or duplicate before changing the affected station.

## First session

- [ ] **01 Join and learn.** Join separately, then reconnect together. Both players press H and search for “pottery”. Check that **Pottery — Start here** appears first. Follow **Go to firing** and return to the guide. Can each player explain how to finish a plain jug and find the class, wheel and rack instructions without coaching? After assembly, confirm the empty wheel points to the guide.
- [ ] **02 Craft and trade.** Both try the stamp recipe. Only A can craft one. A gives B a stamp. B can use it and both can use the workshop.
- [ ] **03 Share a wheel.** Alternate assembly and balancing steps. Both see the same parts and wobble. Take turns kicking a completed wheel from rest. Expect about 15 seconds for A and 12 for B. Throw a vessel while the other player watches its shape.
- [ ] **04 Sign.** Turn stationary leather-hard ware upside down. A right-clicks for Sun. On another piece B sneaks and right-clicks for Moon. Try to stamp each other’s work again. The first mark stays and both stamps remain reusable.
- [ ] **05 Dry and exchange.** Use a bare wheel for one piece and a bat, rack and remount for another. Trade the dry pots through a chest. Select each in the hotbar and press Ctrl+I. Check symbol, initials and full maker name against the original signer. The unsigned foot is blank. Esc closes the view.
- [ ] **06 Fire together.** Both players should see Potter’s kiln base before sealing and Potter’s kiln after sealing, including after reconnecting. Mix the three dry bowls in one Potter’s kiln. Add four firewood and light with a lit torch. After 12 game hours let B unload and inspect each bisque piece. Repeat with fresh fuel for final firing. Expect exactly three finished bowls with the same three identities. Differently marked bowls must never merge.
- [ ] **07 Carry and use.** Swap finished vessels, drop and pick them up, store them, reconnect and inspect again. Fill a jug and bowl with liquid and put food in a crock. Try Ctrl+I while full, partly full and sealed where possible. No inspection or spills. Empty and unseal each, then verify the original mark. Record the exact action if a vanilla item changes identity.
- [ ] **08 Local view.** A inspects while B observes. B’s controls, inventory and camera stay unchanged. Rebind Inspect pottery underside on B’s client and verify A’s key still works. Check for clipped initials at different UI scales.

## Placed pottery · 0.8.0

- [ ] **14 Shared display.** Place two signed, empty fired bowls of the same color and an unsigned one on the same floor block. A aims at just one with an empty hand and sneaks while right-clicking. Both clients see the same bowl upside down and the others upright. Compare its initials and symbol with Ctrl+I after pickup. Repeat for a Moon, an unsigned pot, a jug, a crock and a dry raw piece.
- [ ] **15 Save and replace.** Leave two different quadrants inverted. Reconnect B, restart the server and compare the display again. Pick one pot up normally, place another in its spot and confirm it starts upright. The other pot stays flipped. Repeat on a block facing a different direction.
- [ ] **16 Protect contents.** Try flipping a full jug, a partially served crock and a sealed crock. Each stays upright with the same contents. Empty and unseal one, flip it and attempt to fill it upside down. Turn it upright and confirm it works normally.
- [ ] **17 Contention and claims.** Have both players turn neighboring pots together, then have A pick up a vessel as B tries to flip it. Compare item counts, signatures and orientations on both clients after reconnecting. Repeat with B denied use in A’s claim. B cannot turn or take a protected vessel.

## Custom stamps · 0.8.0

- [ ] **18 Carving.** In Survival, try opening a fresh stamp without a chisel. Add a chisel to the hotbar. Try Cancel, Clear, both templates and a blank submission. Only a successful permanent carving spends one durability. Reopen the stamp and confirm it is read-only. Repeat in Creative with no tool wear.
- [ ] **19 Trade.** A draws an asymmetric letter F and signs one piece. B receives the stamp, previews it and signs another while sneaking. Check that each piece has the same F and its own signer’s initials after drying, both firings and a restart. Compare Ctrl+I with the flipped pots on both clients.

## Glazes · 0.9.0

- [ ] **20 Mixing.** Both classes follow the glaze handbook. Verify each recipe yields four doses and consumes one litre while returning the bucket. Try insufficient water and a different liquid. Neither should work.
- [ ] **21 Shared chamber.** A and B try coating the same bare bisque at once with different colors. Only one dose is spent. Both see the same finish. Try again with a raw piece, fuel present, a burning kiln and a denied claim. Check unchanged counts.
- [ ] **22 Glaze firing.** Load four signed pieces with three different glazes and one bare. Unload and reload the last piece cold. Restart mid-firing. Check each finish and signature on pickup, trade, Ctrl+I and flipping. Verify normal filling and serving. Repeat with a kiln broken before Ready and check for coated bisque.

## Test tiles · 0.9.1

- [ ] **23 Shared samples.** A cuts four blanks and bisque-fires them. B coats three different samples and leaves one bare. Restart during the final firing. Check that both players see the same finishes after trading and displaying the tiles in four corners. Pick them up in a different order and count them.
- [ ] **24 Mixed loads.** Share a kiln between a tile and signed ware at the same stage. Reject a piece at the wrong stage. Check that the coat goes only to the most recent piece and that the vessel keeps its signature.

## Raku · 0.10.0

- [ ] **25 Shared firing.** A loads a signed ivory jug. Restart while heating. A and B try lifting simultaneously with offhand tongs. Exactly one hot jug appears. Check that a claim without Use access prevents extraction.
- [ ] **26 Shared chamber.** Trade the hot jug, add it to a copper-lined chamber and have the other player cover it. Reconnect while covered. Collect only once, compare the copper finish, flip it and check the original mark on both clients.
- [ ] **27 Late cover.** Wait 30 game minutes after lifting before covering. Expect a smoke-black piece. Confirm no food or liquid can be added and that neither set of tongs changed.

## Bare wheel · 0.10.1

- [ ] **28 Shared wire cut.** Try cutting a wet pot, then a firm one without claim access. Neither should move. After four hours let two authorized players cut together. Expect one leather-hard pot, two retained wires and no extra bat or scraps. Reconnect, trade, remount and check the profile before trimming.

## Glazed crock preservation · 0.11.0

- [ ] **29 Cellar comparison.** Fill a plain and a glazed crock with equal portions of one meal. Seal both. Store together on the same cellar shelf for a day. Compare elapsed freshness, allowing for tooltip rounding. The glazed crock should age at 90% of the control rate. Repeat with an unsealed pair at equal rates.
- [ ] **30 Trade and serve.** Trade a signed glazed crock, move it between inventory, floor and shelf, then restart. Check both clients see the same age, mark and seal. Serve a portion, reseal twice across two servings and confirm no age reset or compounded bonus. Empty and refill. Neither mark nor glaze should transfer to the serving bowl.

## Burnishing · 0.11.1

- [ ] **31 Shared polishing.** Put two leather-hard pieces on a rack. A polishes one, B cuts and remounts it. Reconnect and finish together. Check the correct pass count, no tool loss, no change on the other shelf and no polishing without claim access.
- [ ] **32 Finish isolation.** Fire a signed burnished pot beside an identical plain one. Compare empty vessels on the ground in daylight. Flip, trade, reload and check both marks and finishes. Glaze and Raku should cover the sheen. Verify burnishing adds no preservation bonus.

## Host and regression checks

- [ ] **09 Simultaneous actions.** Count inputs first. Both try to load the same wheel, stamp the same piece, collect the same shelf and take the last kiln output together. Each action succeeds once. Compare both inventories and ground drops after rejoining.
- [ ] **10 Persistence.** Leave a signed piece on a wheel, another on a rack and a mixed batch firing. Leave the area, restart the server and rejoin in reverse order. Both see matching stages, remaining game time, quantities and marks. Finish and inspect every piece.
- [ ] **11 Claims and privileges.** Deny B use in A’s claim. B cannot change the wheel, rack or kiln or lose materials. Grant use and retry. Survival players cannot open the Creative testing controls with `/pottery panel` or `/pottery admin`.
- [ ] **12 Recipe setting.** Repeat 02 in a test world with exclusive recipes disabled. Both can craft the stamp. The longer kick still belongs to the Potter.
- [ ] **13 Compatibility.** On a backup copy of a 0.6.1 world, check an existing character, unsigned ware and a loaded kiln. No forced class change, invented marks or missing outputs. Separately test ground placement and vanilla pit firing with spare signed pieces. Report any lost marks as compatibility gaps.

- [ ] **33 Persistent profiles.** Fill both shelves with maximum-height, maximum-rim pieces on bats. Check clearance from both sides. Fire two different jug profiles together, trade, place, flip and reconnect. Both players should see the correct profiles, marks and finishes. Check a hand-built jug stays unchanged.

- [ ] **34 Vessel capacity.** Trade large and plain vessels of the same color. For the first-jug guide shape, both players should see one dimensions line with height 4/5 and rim 2/6, and a 3.75 L capacity. Fill in steps up to 1.5 L per large bowl, 4.5 L per large jug and six servings per large crock. Check vanilla controls (1 L, 3 L, four servings). Try a simultaneous final pour. Reconnect, empty and refill. Compare totals, profiles and marks on both clients.

- [ ] **35 Glaze techniques.** Load four wheel-thrown bisque jugs. Alternate players applying a full dip, half dip, rim and belly band. Race two applications on one piece and confirm only one dose is spent. Reload, fire, trade, place and flip. Compare patterns, clay colors and marks. Repeat on a crock after filling and serving.

## Report a result

Copy this block for each failure or blocked test. Include both players’ perspectives. Remove private addresses, names and credentials from log excerpts.

```text
Test ID / result / date
Game and mod build / server type / other mods
Classes / recipe setting / permissions
Starting vessel, clay, contents and mark
Steps taken by A and B in order
Expected outcome / what each player saw
Item counts before and after / persists after reconnect?
Reproductions out of attempts / screenshots or relevant log lines
```
