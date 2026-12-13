# The Potter’s Craft • 0.1.2

Prototype for Vintage Story 1.22.7. Install the zip in the active profile’s Mods folder on both server and clients. Use a test world. Search Creative for “Potter’s kick wheel” or craft it with three planks across the top and bottom and stick, firewood, stick in the middle.

## Throw your first jug

1. Right-click the wheel with at least two pieces of blue, red or fire clay. Switch to an empty hand.
2. Right-click the lower frame to kick. A kick lasts 12 seconds. Kick again whenever needed.
3. Right-click the top three times to reach height 4. Height cycles from 5 back to 1.
4. Hold Sneak and right-click the top once to narrow the rim to 2. Sprint + right-click widens it again.
5. Sneak + right-click the lower frame to lift the raw jug. Lifting untouched clay returns it. Use the usual vanilla firing process.

Height 1–2 produces bowls. Height 4–5 with rim 1–2 produces jugs. Other profiles produce crocks. The wheel preserves unfinished work, but lifted pieces use vanilla shapes and capacities. Spin is temporary and stops on server reload.

## Testing without held keys

In Creative mode with the `controlserver` privilege, type `/pottery on` in chat. Testing starts disabled for each player and resets on disconnect. Load two clay normally, select an empty slot and point at the wheel frame. Keep aiming at it for each command.

| Command | Expected result |
| --- | --- |
| `/pottery kick` | Start a 12-second spin. Repeat if it stops. |
| `/pottery raise` | Raise one level. Three pulls from the starting shape reach height 4. |
| `/pottery narrow` | At height 4, change the starting rim from 3 to 2 for a jug. |
| `/pottery widen` | Return the rim to 3 for a crock. |
| `/pottery lift` | Collect the vessel or reclaim untouched clay. |
| `/pottery off` | Disable testing for yourself. |

Commands exercise the server's wheel logic. Check actual key bindings and upper versus lower targeting separately.

## Automated wheel checks

Run `dotnet run --project tests/WheelTests.csproj -c Release` with the same game installation as the mod build. The test uses the mod's command handler, wheel, and Vintage Story item slots. It simulates the server clock, inventory delivery, claim access and block lookup. It checks all nine raw vessel codes, refunds, repeated pickup, spin expiry and player isolation. Chat parsing, actual asset availability, rendering and multiplayer still need in-game checks.

## Playtest checklist

Check all three clay colors, rim and height limits, lifting untouched clay, breaking a loaded wheel, inventory overflow and saving mid-throw. With two clients, check that both see shape changes and simultaneous lifting awards only one item. Verify raw pieces fire normally. These are pending in-game checks.

## Design direction

Keep hand building viable. Replace the single recipe with a frame, stone flywheel, axle and wheelhead assembled in place. For a first-use interaction, spin the wheel and tap the high edge until the wobble settles. Give early players a generous tolerance and unlimited retries.

Preserve the profile after lifting, then derive capacity from the inside volume within bounds for each vessel type. Let potters brush or dip bisque pieces and preview glaze colors on small test tiles.

For a Western-style Raku game mechanic, use a dedicated kiln, tongs and a covered reduction vessel. Have the player transfer a glowing piece and choose when to cover it. Use glaze and timing to vary crackle, smoke marks and copper luster. Start with decorative pieces and keep every outcome usable as decoration. These features are planned.

## Build

Run dotnet build -c Release with .NET 10. The project defaults to the VSL installation under AppData. Override GameDir for other locations. Package PottersCraft.dll, modinfo.json and assets from bin/Release/net10.0 at the zip root.
