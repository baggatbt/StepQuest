# StepQuest's first playable region

Goblin Frontier opens from the Guild Hall in Bramble Village. Players spend banked steps to challenge locations on the map. Victory improves the party and opens routes. Crafting, training and taming remain part of the village.

## Route and rewards

| Location | Unlock |
| --- | --- |
| Forest Road | Available from the start |
| Creek Bank, Mushroom Grove and Old Watchtower | Clear Forest Road |
| Briar Crossing | Clear Old Watchtower |
| Flooded Meadow and Spore Hollow | Clear Briar Crossing |
| Briar Captain | Clear Briar Crossing and reach Knight level 8 |
| Sunken Ruins | Clear Spore Hollow |

Creek Bank recruits Archer. Old Watchtower recruits Buff Mage and unlocks the Watchtower Shield recipe. Briar Crossing recruits Wizard. Briar Captain unlocks the Briar Mantle recipe. Mossheart, inside Sunken Ruins, unlocks the Marshwalker Boots recipe and the second shared training slot. The Frontier is complete when all nine locations are cleared.

The bottom panel lists the party size, recommended level, and any unfinished requirements. The Knight's saved level still opens Briar Captain. Any available hero can fight. In eligible solo hunts, a victory unlocks idle farming for the hero who fought. Assign an eligible hero from that node and choose a walking target. Collected steps also remain available for battles. Claim or recall from the map or roster.

Dungeons charge once at entry and preserve HP and energy between fights. Pack up to three potions at entry and use them at the paid map checkpoint between battles. The Village Gate opens the same map at the next dungeon or a paid checkpoint. Victory or defeat returns to the chosen region, encounter and scroll position. New routes receive a highlight when they open.

The Blacksmith has Craft, Enhance, and Supplies tabs. The Bag supports item locks, sorting, sales, and material source lookups. For tuning and rules, see [Equipment and walking economy](Documentation/EQUIPMENT_AND_WALKING_ECONOMY.md).

Saved mayor errands remain accessible from the Walking guide. Their dialogue still uses FirstAdventure.asset.

## Edit content in Unity

- GoblinFrontier.asset defines the landscape, node positions, paths, recommended levels and completion requirements. TownHub.asset registers the region and connects stable hunt and dungeon IDs to battle content and unlock conditions.
- Put combat pool and enemy level changes in the existing stage configuration. Keep saved encounter IDs stable when changing art, positions or display names.
- Regions can require a dungeon clear or completion of another region. The UI offers a region selector when more than one region is configured.
- StepQuest → UI → Capture overworld previews renders and checks the actual map and detail panel at 1080×1920 and 720×1600.

## Playtest

Open the Guild Hall from CharacterInfoPage. Win Forest Road and start an idle farm from the same node. Add steps with **Tools → Step Debug**, claim, and recall. Recruit Archer at Creek Bank and bring him back for his own solo win. At the Blacksmith, craft and enhance a sword, then track a material. Enter Old Watchtower with a potion and use it between fights. Follow Briar Crossing to the elite and Spore Hollow to Sunken Ruins, where up to three heroes can bring one creature.
