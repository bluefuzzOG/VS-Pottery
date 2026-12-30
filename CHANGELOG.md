# The Potter’s Craft revision history

## Unreleased

- Fixed height and rim values in inventory tooltips. The empty wheel points to Pottery — Start here, and the kiln guide makes glaze optional for the second firing. No save changes.

- The revised 0.14.0 Survival Handbook opens the wheel guide with **Pottery — Start here**. Follow a plain jug from clay to water, jump straight to the kiln, or branch into optional techniques. All ten pottery guides have linked navigation. Workshop shortcuts remain in the README. Existing page codes, saves and gameplay are unchanged.

- The 0.14.0 test build adds a reusable flax glaze brush, half dips, brushed rims and belly bands. Display empty wheel-thrown pottery to see the exposed clay. All four finishes line the inside and use one dose. Existing glazes remain full dips. Creative JSON samples also accept 64-bit profile and pattern codes. Partial coats require the regular kiln. Update clients and server together.

- The 0.13.0 test build sizes fired wheel pottery by interior volume. Bowls hold up to 1.5 L, jugs 4.5 L and crocks six servings. Bowl meals stay at one serving. Existing 0.12 profiles qualify automatically. Pots without profiles keep vanilla limits. Empty oversized vessels before downgrading. Update clients and server together.

- The 0.12.0 test build preserves wheel profiles through drying, kiln and Raku firing. Empty displayed pottery shows its rim, belly, throwing rings and turned foot. Both rack shelves fit the largest pots on bats. Existing finished and hand-built pottery keeps its usual model. No capacity changes. Update clients and server together.

- Sealing the crown now changes the placed name from “Potter’s kiln base” to “Potter’s kiln”. Already assembled kilns use the new name on load. Recipes and firing times are unchanged.

- Restored the original bright polish on leather-hard clay and increased the sheen on unglazed fired pottery. Dry and bisque pieces retain their softer finish. Existing pieces update without save conversion.

- The 0.11.1 test build adds optional clear-quartz burnishing on the wheel and drying rack. Rib-smoothed pieces take two passes instead of three. Bare pottery gains a sheen. Glaze and Raku cover it without removing the craftsmanship label. Old pieces start with no passes. No capacity or preservation changes. Update clients and server together.

- The 0.11.0 test build reduces spoilage by 10% in sealed, glaze-fired crocks compared with ordinary sealed crocks in the same storage. Opening disables the benefit. Serving and refilling preserve the crock’s glaze and signature. Existing crocks with a matching glaze attribute qualify without conversion. Color alone grants no bonus. Update the server and clients together.

- The 0.10.1 test build lets you cut a leather-hard vessel free from a bare wheel before turning it over. Remount it for loop trimming or keep trimming in place without the wire. Existing resting pots work without conversion. Update clients and server together.

- The 0.10.0 test build adds single-piece Raku firing, offhand vanilla tongs, a covered reduction chamber and nine decorative finishes across bowls, jugs and crocks. Maker’s marks survive transfer and display. Existing kiln saves need no migration. Use the same build on server and clients. Back up before downgrading because older builds cannot load Raku stations or ware.

- The 0.9.1 test build adds glaze test tiles. Cut four blanks with a knife and fire clay, fire them twice and compare finishes on the ground. Tiles can share kiln space with vessels at the same stage. Existing vessel batches need no conversion. Install the same build on clients and server. Back up before downgrading because older versions do not recognize tiles.

- Glaze icons show the colored surface of each dish in the inventory and Survival Handbook.

- The 0.9.0 test build adds Ivory cream, Iron red and Iron brown glazes. Mix four doses with water and minerals. Coat the last bisque piece in a cold, unfueled Potter’s kiln. Bare and glazed pieces can share a final firing. Finished vessels use vanilla colors and retain maker’s marks.
- Existing kiln saves load with bare pieces. Install 0.9.0 on clients and server together. Back up before downgrading because previous builds cannot read coatings or glaze items. No change to capacity or food preservation.

- Fixed clipping of the Sun and Moon presets and custom designs in the stamp editor. The grid and impression preview now draw within their own panels.

- Hold a maker’s stamp and press Ctrl+I with a chisel in the hotbar to carve a permanent 9×9 design. Preview it, start from Sun or Moon, or draw from scratch. Carved stamps can be traded and always use the signer’s initials.
- Existing stamps keep their Sun and Moon options until carved. Older signatures remain readable. Update server and clients together for the new carving message and custom marks. Earlier builds cannot display custom designs.

- In the 0.8.0 test build, sneak and right-click a placed dry raw or fired bowl, jug or crock with an empty hand to turn it over. Look for the maker’s symbol and initials on its foot. Repeat to turn it upright. Existing placements start upright.
- Install the same build on server and clients. This build targets Vintage Story 1.22.8 and uses its bundled Harmony and Survival assemblies. Placement orientation is stored separately from the item signature. Back up worlds before downgrading.
- Creative server operators can place an inverted vessel with `/pottery display` and aim at placed pottery with the workshop panel.

- Hold a dry raw, bisque or finished bowl, crock or jug and press Ctrl+I to see its underside. The inspection view draws the Sun or Moon and initials from existing signatures. Inspection is local and requires no save conversion. Filled or sealed vessels stay upright.

- Fixed a test build crash while joining a world. Maker tooltips load on the client after item synchronization. Sun and Moon labels replace missing font symbols.

- Choose Potter for 15-second wheel kicks. The maker’s stamp recipe follows Class exclusive recipes. All players can use a stamp.
- Sign inverted leather-hard ware with a sun or moon, initials and player name. Inspect signatures on the wheel, rack and in inventory through both Potter’s kiln firings. Added a Survival Handbook guide and Creative Stamp button.
- Update server and clients together. Existing characters, unsigned pottery and kiln batches remain valid. Vanilla placement and pit firing may discard signatures. Back up worlds before downgrading, especially with Potter characters.

## 0.6.1 — 2026-12-14

- Open `/pottery admin` in Creative to aim at nearby workshop stations, adjust the view, step half a block, select tools and test stations without pointing first.
- Requires controlserver and, for stepping, tp. Update client and server together for the panel network channel. No save format changes.

## 0.6.0 — 2026-12-14

- Build a fireclay kiln in stages. Fire up to four raw bowls, crocks or jugs into bisque, then fire again for functional vanilla vessels. Search the Survival Handbook for “bisque”.
- Existing wheels, racks, hand building and vanilla firing are unchanged. Update server and clients together. Older versions cannot read kilns or bisque items.

## 0.5.0 — 2026-12-13

- Add optional throwing bats, two independent drying shelves, cutting wire, loop tool, smoothing rib and same-color scrap reclamation. See Pottery on a kick wheel in the Survival Handbook.
- Existing wheels keep the on-wheel workflow. Rack drying restarts if the rack is broken. Update clients and servers together. Older versions cannot load workshop blocks, items or mounted profiles safely.

## 0.4.0 — 2026-12-13

- Dry wheel-thrown pots on the wheel, turn leather-hard pieces over and trim the foot in two spinning passes. The handbook and Creative panel cover the new steps.
- Previously pulled pieces can still be shaped and now require drying and trimming before lifting. Existing raw items, hand building and vanilla firing are unchanged. Update clients and server together. Older builds ignore finishing progress.

## 0.3.1 — 2026-12-13

- Creative players with controlserver permission can open /pottery panel for wheel controls, live status and automatic kicks. Test commands now require a wheel within five blocks.
- No save changes. Update the server and clients together.

- Show the loading hint only when the wheel is empty.

## 0.3.0 — 2026-12-13

- Center the spinning lump, open the middle and pull the walls. Lift before the first pull to reclaim clay. Height stops at 5. Sneak and Sprint together compress the walls.
- Updated wheel prompts, clay animation and Survival Handbook instructions. Creative testing adds center, open and compress.
- Existing shaped pieces remain ready to lift. Unshaped clay starts off-center. Update clients and server together. Older builds lose preparation progress.

## 0.2.1 — 2026-12-13

- Search the Survival Handbook for “Pottery on a kick wheel” to build, balance and throw a first jug.
- Completed frames display “Potter’s kick wheel”. Chalk borders highlight balancing marks. Wheel parts have adjusted inventory views and fitting, kicking and balancing have distinct sounds.
- Existing frames, balances and clay profiles use the same save format. Update clients and server together.

## 0.2.0 — 2026-12-12

- The wheel recipe now makes a frame. Install a granite flywheel, wooden axle, bearing grease and wooden wheelhead in the world.
- Spin and level the wheel with three marked taps. Assembly progress is saved. Breaking a frame recovers installed hardware except grease.
- Existing wheels and their clay stay usable. Creative still offers a prebuilt wheel. Update both clients and server together.

## 0.1.2 — 2026-12-12

- Added optional wheel testing commands for Creative players with server-control privileges. Use `/pottery on` to enable them for the current session and `/pottery off` to disable them.
- Shared inventory, spin and shaping rules between commands and physical interactions. Existing wheel saves require no conversion.

## 0.1.1 — 2026-12-12

- Removed duplicate wheel instructions. The tooltip now shows when lifting will refund clay and names the raw vessel after shaping.
- Tested the 0.1.0 wheel on Vintage Story 1.22.7 in Creative Building. Placement, rotation, blue clay consumption, changing a bowl profile to a crock and lifting the crock worked. The revised tooltip, kiln firing and multiplayer still need live checks.

- Documented multiplayer ownership, spin timing, vessel recognition and clay mesh geometry.
- Added Git history and project maintenance guidelines. Gameplay is unchanged.

## 0.1.0 — 2026-12-12

- Added the craftable kick wheel and interactive shaping for blue, red and fire clay.
- Added profile recognition for vanilla raw bowls, crocks and jugs.
- Added server-side interactions, saved workpieces and client-side rotation.

Built for Vintage Story 1.22.7. In-game and multiplayer checks are pending.
