# The Potter’s Craft roadmap

**Current build · 0.14.0** for Vintage Story 1.22.8. Players can build a workshop, throw, trim, sign, decorate and fire pottery, then use the finished ware. Our next decision is which parts of that process need attention before we add anything else.

## Design principles

1. **Depth over complexity.** Every extra interaction should give the player a meaningful choice or useful feedback. If we can remove a step without losing either, try it.
2. **Vanilla-friendly.** Keep hand building viable. A player who needs a basic bowl should have a good reason to make one by hand.
3. **Respect the player’s time.** Give players something useful to do while clay dries or a kiln cools. Watch for repeated clicks, wasted materials and waits that stall a session.
4. **Reward craftsmanship.** Let players see or feel what their skill changed. A distinctive silhouette, a personal mark or a useful capacity increase can be a reward.
5. **Authenticity over simulation.** Keep the decisions a potter recognizes. Simplify the parts that add chores without improving the experience.
6. **Learnable through the Survival Handbook.** Players should be able to discover each mechanic, recognize success and recover from mistakes without outside instructions.

## Before the next feature

Run the [first-time Survival playtest](PLAYTEST.md) and start the [two-player checks](MULTIPLAYER-TESTS.md) on 0.14.0. Fix lost work, confusing controls and missing handbook steps first. For each proposed addition, name the player problem it solves and the simplest way to solve it. A milestone can get smaller or be skipped.

### Handbook priority · One clear starting point

Rework the existing wheel guide into **Pottery — Start here**. Keep the ten current entries searchable. Use the game’s built-in handbook links instead of asking players to search again. Put Creative and admin shortcuts in the developer documentation. Keep recovery tips beside the step where a player can get stuck.

#### Proposed opening for the wheel guide

**Your first jug** · You need a kick wheel and a Potter’s kiln. You can leave the jug plain. Already have a dry hand-built vessel? Skip to firing.

1. **Build and balance** the wheel. The wheelhead should spin without wobbling.
2. **Throw a jug** from two lumps of clay. Pull the walls high and narrow the rim.
3. **Dry and trim.** Wait for leather-hard clay, turn the jug over and trim the foot. Let it dry until the wheel says Bone dry.
4. **Fire twice.** Fire the dry jug in the Potter’s kiln. Unload the bisque and fire it again. Fill your finished jug with water.

**Optional choices** · Link to capacity while shaping, and the bat and rack instructions when starting to dry. Offer a mark or burnishing before trimming the foot. At bisque, link to glaze preparation, tiles and brushwork, or decorative Raku. Explain that Raku cannot hold water. Link to food preservation when a glazed crock is ready.

**Check the change** · Compare the current and proposed guide with first-time players. Record the page each opens first, searches after the first one, wrong turns and any help needed. A player starting with bisque should be able to find the next step without rereading wheel assembly.

## Proposed milestones

| Version | Focus | How we’ll judge it |
| --- | --- | --- |
| 0.14.1 | Maker’s mark ownership and registration | Only the carver can apply a custom stamp. Another player cannot register the exact design in that world. Its owner can make a replacement. Anyone can trade and inspect it. |
| 0.15.0 | Mineral glaze palette | Add a small selection of distinguishable colors using materials players can reasonably obtain. Compare fired test tiles before expanding the palette. |
| 0.16.0 | Consistent appearance | Follow one pot from hand to shelf, through filling and emptying. Its shape and finish should stay recognizable across views. |
| 0.17.0 | Potter class and Survival balance | Compare a Potter, a non-Potter and hand building. Adjust costs or perks only where playtests show a problem. |
| 0.18.0 | Multiplayer, compatibility and fixes | Resolve shared access and persistence issues. Retest saves, claims, class settings and reported mod conflicts. |
| 1.0.0 | Public release | A new player can finish the workshop loop unaided. The core loop passes with two players. Document known limitations, upgrade steps and tested versions. |

**Stamp decision before 0.14.1** — Today, a borrowed carved stamp works for the recipient. Older stamps store the design without the carver’s ID. Decide how to handle those stamps and existing duplicates before enforcing ownership. Keep uncarved Sun and Moon impressions shared. Preserve marks already on vessels. Update the handbook and multiplayer checks 02, 04, 18 and 19 when the rules change.

## Parked until playtests justify them

- Extra clay preparation, environmental drying, advanced kiln controls and random firing defects.
- Powered wheels, larger kilns, more vessel types and additional decoration systems.
- New class penalties, an artisan economy, commissions and a gallery system.

These ideas have no target version. Revisit them when players describe a recurring need that the existing workshop cannot meet.
