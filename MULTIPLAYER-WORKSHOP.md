# Potter’s Craft multiplayer workshop

Use Vintage Story 1.22.8 and Potter’s Craft 0.14.0. Start with **Workshop.vcdbs**. Player A picks Potter and takes chest 01. Player B picks another class and takes chest 02. Equip the four backpacks first. Keep the other player's tools in their chest.

Follow [the multiplayer checklist](MULTIPLAYER-TESTS.md), starting with 01–08. Use the Survival Handbook for crafting and workshop instructions. Record any step that needed coaching.

## Find your supplies

Both saves start at the center of the stone floor. Face north toward the covered row of chests. The numbers run west to east, from left to right.

| Chest | Contents |
| --- | --- |
| 01 and 02 | Backpacks, copper tools, flint knife, wooden and copper tongs, clear quartz, firestarter and lit torches |
| 03 | Oak boards and logs, sticks, axles, granite rock blocks and fat |
| 04 | Blue, red and fire clay |
| 05 | Flax fibers, twine, beeswax, copper bits, clear quartz and spare tools |
| 06 | Fired fireclay bricks, fire clay, dry grass, copper bits and spare tongs |
| 07 | Firewood, grass, torches and firestarters |
| 08 | Two querns, calcined flint, borax, crushed iron, prepared powders and fire clay |
| 09 | Empty buckets, four full water buckets, half a litre of water, milk and spare firewood |
| 10 | Cooking pots, spelt, rye, carrots, bread, bowls, beeswax, fat and firepit supplies |
| 11 | Plain raw and fired bowls, jugs and crocks, plus shelves, chests and stone |
| 12 | Empty trade chest. Count inputs and outputs before swapping signed work. |

## Use the work areas

- **Center** — Build the shared stations inside the sandstone outlines. Keep the pale center path and spawn clear. Leave hand-built controls unsigned.
- **South** — Refill buckets at the pool. Use the earth strip east of the pool for pit firing. Keep fires away from the wooden supply wall. Use the 0.5 L bucket or milk for the rejected glaze recipes in test 20.
- **Southwest** — Dig out the two soil blocks on the north face of the stone cellar. Put matched crocks on the same shelf. Replace both blocks between readings. Use spelt and rye for porridge if the fresh food has aged. For a six-serving crock, make enough of the same meal for a second pour.
- **East** — The separate 9×9 pad is for claim tests. Have A claim the pad including the floor and enough height to cover the stations. Leave the main workshop unclaimed. Test B without use permission, then grant use and repeat. Claims need a real player identity and start unassigned.

## Host a session

1. Keep the original pack untouched. Use a fresh dedicated server data folder and a working copy of one save per run. Stop the server before changing files. Avoid overwriting any existing world.
2. Put the **unopened** PottersCraft-0.14.0.zip in the server and both clients’ Mods folders. Use one copy per installation. No toolkit or setup mod is needed. Only the host needs the save.
3. In the fresh server data folder, copy the selected save into Saves and point `WorldConfig.SaveFileLocation` in serverconfig.json at that file's absolute path. Use `superflat` for WorldType and `surviveandbuild` for PlayStyle. Keep normal Survival permissions, authenticated players and a private invite list. Invite A and B using the host's usual server controls.
4. Check `/worldconfig spawnRadius` and `/worldconfig classExclusiveRecipes` in the server console. Expect zero and true for Workshop. Both saves use passive creatures, keep-inventory deaths and disabled temporal storms and stability. Use natural game time for timing and preservation checks.
5. Run **OpenRecipes.vcdbs** separately for test 12. Expect zero and false. Use a disposable Creative copy for the no-wear part of 18. Test 13 also requires an actual pre-upgrade 0.6.1 save. The new worlds cover only its pit-firing portion.
6. Keep a fresh results sheet per session. Record the world, players’ classes, build and any host changes. Stop the server cleanly between runs. Restore a new copy from the pack for fresh supplies and food.
