# The Potter’s Craft • 0.14.0 test build

## Start here

**[Download the Potter’s Craft 0.14.0 playtest pack](https://github.com/bluefuzzOG/VS-Pottery/raw/main/playtests/PottersCraft-Multiplayer-0.14.0.zip)** for **Vintage Story 1.22.8**. This one download includes the mod, two optional test worlds and the host instructions. You can skip the green **Code** button and the source files.

If you see **404**, sign in with the GitHub account invited to this private repository and accept the invitation. If the download still doesn’t start, [open the pack’s file page](playtests/PottersCraft-Multiplayer-0.14.0.zip) and select **Download raw file**.

### Install the mod

**Already have 0.14.0?** Download the refreshed pack and replace the old mod on both clients and the server. The filename is unchanged. In the updated build, an empty completed wheel points to **Pottery — Start here**.

1. Open your **Downloads** folder. On Windows, right-click **PottersCraft-Multiplayer-0.14.0.zip** and choose **Extract All**.
2. In the extracted folder, find **PottersCraft-0.14.0.zip**. **Keep this second ZIP closed.** It’s the only file you need to join a server.
3. Start Vintage Story. From the main menu, select **Mod Manager → Open Mods Folder**. Leave that folder open and quit the game completely.
4. Move any older Potter’s Craft ZIP out of the Mods folder. Copy **PottersCraft-0.14.0.zip** into it. Keep just one copy.
5. Restart Vintage Story. In **Mod Manager**, check that **The Potter’s Craft 0.14.0** is enabled before opening a world.

### Choose how to play

- **Joining a friend?** Select **Multiplayer** and join the server your host shared. The host provides the world.
- **Playing solo?** Start a new test world, or select **Singleplayer → Open Saves Folder** and copy **Workshop.vcdbs** there. Reopen Singleplayer and choose **Potter’s Craft - Multiplayer Workshop 0.14**. Press **H** in game and search for **Pottery — Start here**.
- **Hosting a dedicated server?** Install the same unopened mod ZIP on the server. Follow the [host guide](MULTIPLAYER-WORKSHOP.md) to load **Workshop.vcdbs** with supplies for two players. Use **OpenRecipes.vcdbs** only for test 12.

**Updating an existing world?** Back it up first. Quit to desktop and stop the server before replacing the mod. If you see “Assembly with same name is already loaded”, exit completely and check for duplicate copies. Saving with the mod missing can discard wheel data.

[Multiplayer checklist](MULTIPLAYER-TESTS.md) · [Solo playtest and feedback](PLAYTEST.md) · [Roadmap and design principles](ROADMAP.md)

## Build and balance a wheel

1. Craft the frame with three boards across the top and bottom and stick, firewood, stick in the middle. Place it on the ground.
2. Craft a granite flywheel in a 2×2 grid. Put a hammer and chisel across the top and a granite rock block below the hammer. Right-click the frame with the flywheel.
3. Right-click with a wooden axle, then with one lump of fat to grease the bearing.
4. Craft a wheelhead with a saw at the top left and boards in the other three squares. Fit it by right-clicking the frame.
5. Empty your hand and right-click the lower frame to spin. Right-click the top at each red mark in turn (north, east, south). The wobble settles with each tap. Kick again if it stops. Misses cost nothing.

Assembly progress survives a reload. Breaking the frame in Survival returns the frame and installed hardware. The fat is spent.

## Throw your first jug

1. Right-click the wheel with at least two pieces of blue, red or fire clay. Switch to an empty hand.
2. Right-click the lower frame to kick. A kick lasts 12 seconds. Kick again whenever needed.
3. Right-click the wood on top beside the wobbling clay to center it. Look down and right-click the middle to open it.
4. Right-click the top three times to pull the walls to height 4. Height stops at 5. Hold Sneak and Sprint together and right-click the top to compress one level.
5. Hold Sneak and right-click the top once to narrow the rim to 2. Sprint + right-click widens it again.
6. With an empty hand, hold Sneak and right-click the lower frame to start drying. This locks the shape and stops the wheel. Leave the piece on the wheel for four game hours. It stays leather-hard until you return. To free the bare wheel before trimming, right-click the top with a cutting wire before turning the pot over. Remount the piece on an empty bare wheel and follow workshop steps 4 and 5 below with a loop tool and drying rack. To trim in place instead, continue empty-handed.

## Trim the foot
Right-click the top to turn the leather-hard pot upside down. Keep your hand empty. Kick the lower frame, then right-click the wood just outside the foot to skim the shoulder. While spinning, right-click the very center from above to hollow the foot. Kick again if needed. The pot turns upright automatically.

## Dry and fire
Wait eight more game hours. When the wheel reads Bone dry, Sneak and right-click low with an empty hand to lift your raw jug. Lifting before the first pull returns both pieces of clay. Use the usual vanilla firing process.

Height 1–2 produces bowls. Height 4–5 with rim 1–2 produces jugs. Other profiles produce crocks. The wheel preserves unfinished work, but lifted pieces use vanilla shapes and capacities. Spin is temporary and stops on server reload.

## Set up a pottery workshop

Fit a throwing bat before loading clay to free the wheel during drying. Without a bat, you can trim in place or cut the pot free after four game hours. Tools are reusable.

- Throwing bat — Three boards in a row with a saw above the middle board.
- Pottery drying rack — Put sticks in the four corners, three boards across the middle and a board in the bottom center.
- Cutting wire — Place flax twine between two sticks with beeswax above the twine.
- Copper loop tool — Place a hammer beside a copper bit and a stick under the bit.
- Wooden rib — Put a saw directly above a board.

## Move a pot between stations

1. Right-click an empty wheel with the bat. Sneak and right-click the empty wheel to remove it. Load two clay and throw as usual. For a smoother curve, right-click spinning wet walls with the rib.
2. Empty your hand. Sneak and right-click low to carry the loaded bat. Right-click the upper or lower half of the rack from the side. Each shelf holds one pot. Drying starts on placement.
3. After four game hours, right-click that shelf with the cutting wire. The bat returns to you. Empty your hand and right-click the same shelf to take the leather-hard piece.
4. Right-click a bare wheel with the piece. It mounts upside down. Hold the loop tool, kick low and right-click the top outside the foot, then the center. You receive the trimmed pot and matching clay trimmings.
5. Place the trimmed pot on either empty shelf. After eight game hours collect it empty-handed and fire normally. Breaking a rack returns its contents but restarts drying on placement.
6. Fill two rows of three with matching trimmings to reclaim one lump of clay.

In Creative with controlserver permission, Sneak and right-click a drying shelf empty-handed to finish its current wait. In the wheel panel, use Fit bat / pot with the item selected, Smooth with the rib and Start drying to carry the loaded bat. Use Kick, Skim outside and Hollow foot with the loop tool selected.

## Workshop admin panel

In Creative with `controlserver`, enter `/pottery admin` from anywhere. The nearest wheel, frame, rack or kiln within five blocks comes into view. Next station cycles in coordinate order. Aim upper and Aim lower adjust the view. Look buttons release the lock. Select Nearest to lock again.

Compass and vertical buttons move your own player half a block. They require `tp`, an unmounted player in the main world and clear space. Use Creative flight to stay above ground. Slot buttons cycle the hotbar. Wheel panel opens the controls for the selected completed wheel. Use upper and Use lower interact with the selected rack shelf. Use kiln applies the held item to the kiln. These actions use real inventory and respect claims. Closing the panel releases the camera. Use `/pottery off` to disable testing.

## Creative wheel panel

Aim at a completed wheel within five blocks and enter `/pottery panel` as a Creative player with `controlserver` permission. The panel locks onto that wheel and enables testing. Load clay from the selected slot, then use an empty hand. Auto spin kicks every eight seconds. Closing the panel stops automatic kicks and lets the last spin run down. Actions affect the actual wheel and inventory. Use `/pottery off` to turn testing off.

With a stamp selected, use **Stamp** on a stationary inverted vessel. For a bare wheel, use Start drying, Skip wait, Turn over, Kick, Skim outside, Hollow foot, Skip wait and Lift. Skip wait affects only the selected wheel.

## Testing without held keys

Creative players with server control can hold an empty dry raw or fired vessel and run `/pottery display` on level ground. This places the pot upside down in the clear space one block ahead. Use `/pottery admin` to aim at it. The normal claim checks still apply.

In Creative mode with the `controlserver` privilege, type `/pottery on` in chat. Testing starts disabled for each player and resets on disconnect. Load two clay normally, select an empty slot and point at the wheel frame. Keep aiming at it for each command.

| Command | Expected result |
| --- | --- |
| `/pottery kick` | Start a 12-second spin. Repeat if it stops. |
| `/pottery center` | Center the spinning lump. |
| `/pottery open` | Open the centered lump. |
| `/pottery compress` | Lower pulled walls one level. |
| `/pottery raise` | Raise one level. Three pulls from the starting shape reach height 4. |
| `/pottery narrow` | At height 4, change the starting rim from 3 to 2 for a jug. |
| `/pottery widen` | Return the rim to 3 for a crock. |
| `/pottery dry` | Lock the shape and start firming. |
| `/pottery advance` | Skip one wait on this wheel only. |
| `/pottery turn` | Invert leather-hard clay. Kick again. |
| `/pottery skim` | Trim the outside while spinning. |
| `/pottery hollow` | Cut the foot and start final drying. |
| `/pottery lift` | Collect the bone-dry vessel or reclaim clay before pulling. |
| `/pottery off` | Disable testing for yourself. |

Commands exercise the server's wheel logic. Check actual key bindings and upper versus lower targeting separately.

## Automated wheel checks

Run `dotnet run --project tests/WheelTests.csproj -c Release` with the same game installation as the mod build. The test uses the mod's command handler, wheel, and Vintage Story item slots. It simulates the server clock, inventory delivery, claim access and block lookup. It checks all nine raw vessel codes, refunds, repeated pickup, spin expiry and player isolation. Chat parsing, actual asset availability, rendering and multiplayer still need in-game checks.

## Playtest checklist

Start with the [handbook-only jug test](PLAYTEST.md). Use the [multiplayer checklist](MULTIPLAYER-TESTS.md) for shared workshop tests. Record manual results separately from [automated checks](toolkit/README.md).

## Survival Handbook

Search for **Pottery — Start here** to build and balance a wheel, throw a jug and trim it. For a dry wheel-thrown or hand-built vessel, open **Pottery kilns and bisque firing**. A plain jug needs two firings in the Potter’s kiln. The bat, rack, stamp, burnishing and glaze are optional.

Follow the guide links to **Wheel shapes and pottery capacity** before drying, or **Potter class and maker’s marks** before trimming. At bisque, choose plain, glazed or decorative Raku. Every pottery guide links back to **Pottery — Start here**. Earlier 0.14.0 packages call the first guide **Pottery on a kick wheel**.

## Build and fire a pottery kiln

**Build a small updraft kiln**
Gather 13 fired fireclay bricks and two lumps of fire clay. In the crafting grid, sandwich one lump between two bricks and put three bricks across the row below. Place the kiln base.

Right-click with four bricks to build the firebox. Add another four for the chamber. Right-click with the last lump of fire clay to seal the crown.

**Pack the chamber**
Right-click once per raw bowl, crock or jug. Load one to four pieces. You can mix shapes and clay colors. Hand-built pots and bone-dry pots from the wheel or drying rack work equally well. Wet and leather-hard pots need more work. Open **Pottery — Start here** for the bare wheel or **Drying racks, trimming and burnishing** for work moved off the wheel.

**Light and cool**
Right-click four times with firewood, then once with a lit torch. Before lighting, right-click empty-handed to remove the fuel and then the last pot loaded.

Each batch preheats for two game hours, fires for six and cools for four. The firebox darkens during cooling. Wait for Ready, then right-click with an empty hand for each piece. Clear the batch before reloading.

**Finish your bisque**
The first firing makes porous bisque. Keep raw and bisque batches separate. For direct firing, vanilla methods still work.

## Raku firing

Search the Survival Handbook for **Raku firing and reduction**. Finish one bisque vessel at a time in a Raku kiln. Leave it bare for smoke-black or apply Ivory cream for crackle. Add a copper bit to the grass-lined reduction chamber for copper luster on ivory. Lift with vanilla tongs in the offhand and close the chamber within 30 game minutes of lifting. Late transfers still produce a smoke-black piece. All three finishes are decorative and support inspection and flipping.

## Burnishing

Hold clear quartz and right-click a stopped wheel top or a rack shelf with leather-hard pottery. Complete three passes before hollowing the foot. Smoothing wet clay with the wooden rib reduces this to two. Wire cutting and remounting preserve progress. To show the sheen, fire twice in a Potter’s kiln without glazing and display the empty vessel. Glaze and Raku cover the polish. Burnishing has no effect on food storage.

## Food preservation in glazed crocks

Fill and seal a glaze-fired crock with beeswax or rendered fat. Its food ages at 90% of the rate in a plain sealed crock under the same conditions. All three glazes qualify, including on hand-built crocks. Serving breaks the seal. Resealing restores the benefit once and keeps existing food age. Look for **Food preservation in glazed crocks** in the Survival Handbook.

## Glaze test tiles

Place a knife directly above one fire clay in the crafting grid. Bisque-fire the four tiles together. Reload them one by one, applying one dose each of Ivory cream, Iron red and Iron brown before loading the next tile. Leave the fourth bare. Fire again and compare the exposed clay strips with the glazed surfaces. Sneak and right-click near each corner of a solid floor block to display the samples. Search for **Glaze test tiles** in the Survival Handbook.

## Glaze techniques

Load wheel-thrown bisque into a cold, unfueled kiln. Right-click with glaze for a full dip or sneak and right-click for an upper half dip. For brushwork, craft flax fibers above flax twine above a stick. Equip the reusable brush in the offhand and right-click with glaze for a rim or sneak and right-click for a belly band. One dose lines the inside and finishes the outside. Place the empty fired pot to see the exposed clay. Held and filled models retain their usual glaze color. Partial finishes need a saved wheel shape and a regular Potter’s kiln.

## Glaze preparation and application

Search the Survival Handbook for **Pottery glaze preparation and application**. Each batch makes four doses. Use a wooden bucket containing at least one litre of fresh water. Each powder slot takes one portion.

| Finish | Top row, left to right | Second row, left to right |
| --- | --- | --- |
| Ivory cream | Water bucket, powdered flint, powdered borax | Fire clay, empty, empty |
| Iron red | Water bucket, powdered flint, powdered borax | Fire clay, iron oxide powder, empty |
| Iron brown | Water bucket, powdered flint, powdered borax | Fire clay, iron oxide powder, iron oxide powder |

Unload the first firing. Right-click the cold kiln with a bisque piece, then right-click with glaze to coat it before adding the next piece. The last loaded piece is the target. Each coat is permanent. Unload empty-handed to check a coating or change the order. Mix bare and coated pieces, add four firewood, light and wait 12 game hours. The second firing produces functional vanilla vessels in the selected colors with their signatures. Glazing does not change capacity.

Breaking the kiln returns the base in Survival, installed bricks and unused fuel. Mortar is spent. Breaking before Ready returns the original pieces and loses any burning fuel. Once cool, the finished pieces drop instead.

## Potter class and maker’s marks

Place a dry raw or fired vessel on the ground. With an empty hand, aim at it and **sneak + right-click**. The bottom faces up so nearby players can see the symbol and initials. Repeat before filling it. Pickup ends that placement. Long names and initials outside the miniature Latin alphabet and digits are best read in the inspection view.

Select an empty bowl, crock or jug and press **Ctrl+I** to inspect the foot. This works with dry raw, bisque and finished ware, including gifts. Press Esc to close. Remap **Inspect pottery underside** in Controls if needed.

Potters get 15 seconds per kick. Other classes get 12 seconds. With class-exclusive recipes enabled, only Potters can craft a maker’s stamp. Anyone can use one. Search the Survival Handbook for “Potter class” to find the recipe and instructions.

Keep a chisel in the hotbar, select the stamp and press Ctrl+I. Sketch the impression on the 9×9 grid or edit Sun or Moon. Carving permanently locks the design and costs one point of chisel durability in Survival. Ctrl+I on a carved stamp opens a read-only preview.

Turn leather-hard ware upside down on a stationary wheel. Right-click with the stamp to sign once before trimming. Uncarved stamps give Sun or, while sneaking, Moon. Carved stamps give the same design even when sneaking. The initials and name belong to whoever signs. Use the Potter’s kiln for both firings to preserve the mark. Vanilla pit firing may lose it.

## Earlier Creative playtests

In Dark Superflat Place on 1.22.7, the Potter character used Creative supplies and skipped drying waits. The signed raw blue clay bowl retained its Sun label, initials and name after restarting. Automated tests cover a borrowed Moon stamp, rejected overwrites, rack drying and mixed signatures through two firings.

On 2026-12-17, v0.6.1 passed the single-player kiln test in Pottery Test (Vintage Story 1.22.7). Searching the Survival Handbook for “bisque” found “Pottery kilns and bisque firing”. Following that guide, we placed a Creative kiln base, added eight fireclay bricks and one fire clay, then fired a raw blue clay bowl to bisque and reloaded it for final firing. Each firing used four firewood and a lit torch. Advancing the Creative clock by 12 hours per firing yielded an Earthy brown ceramic bowl after the second cycle. Separately, **Use kiln** in `/pottery admin` loaded and returned a second raw bowl without fuel.

## Vessel shape and capacity

Wheel-thrown pieces retain their height, rim and rib smoothing through pickup and workshop firings. Both rack shelves fit all profiles on bats. Display an empty vessel to see its form. Inventory icons, held models, and filled vessels keep vanilla models. Older finished pieces keep their existing model. Vanilla pit firing may discard custom data.

Capacity uses thirds of the interior volume range for each form before smoothing. Fired bowls hold 1/1.25/1.5 L (one meal), jugs 3/3.75/4.5 L and crocks 4/5/6 servings. Open **Wheel shapes and pottery capacity** in the handbook.

## Build

Run `dotnet build -c Release` with .NET 10. The project defaults to the VSL installation under AppData. Override GameDir for other locations.

On Windows, run `./toolkit/Dev.ps1 Build` in PowerShell 7.4+ to run the offline tests and package the player zip under `dist`. The optional [Potter’s Craft Development Toolkit](toolkit/README.md) builds separately and adds Creative test commands only when launched with the toolkit.
