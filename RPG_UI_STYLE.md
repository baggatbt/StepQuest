# StepQuest portrait UI

Oakhold LITE supplies the wood and iron frames, recessed slots, button states, and meter artwork for the village, overworld, service menus, and battle. Dark Ages supplies the aged parchment used in the hero profile. The runtime sprites and fonts live in `Assets/Resources/PixelUi`. The original packs remain in `Assets/UIRework`.

`RpgUi` builds the reusable panels, titles, icon buttons, slots, and information rows. Reserve Righteous for screen titles, hero names, and major decorative headings. Use m5x7 for navigation, building names, statistics, counters, descriptions, and button labels, with Righteous as its glyph fallback. Both use point-filtered raster TextMeshPro atlases and regular weight with zero extra character spacing. Use the imported wood button for primary actions, iron for secondary actions, and distinct sprite states for focus, press, and disabled actions. Panel borders use authored sprite slices. Favor ivory type on recessed surfaces and keep rank badges and progress fills readable without relying on color alone.

The shared type scale is defined in `RpgUiTheme` for the 480-unit portrait canvas.

| Role | Size |
| --- | --- |
| Screen title | 34 |
| Section heading | 28 |
| Building label | 26 |
| Button and navigation label | 24 |
| Numerical value | 30 |
| Body text | 24 |
| Secondary information | 21 |

## Village and menus

Bramble Village uses a point-filtered terrain slice from the supplied art. Seven ribbon controls sit over the buildings and portal. The ribbons fit their text and stay inside the visible artwork when tall screens crop the sides. Footprints mark the step bank and entry costs. The coin marks gold balances, crafting costs, and map rewards. The village and hero profile share a compact resource bar. Header controls align to the top safe-area edge, and a wood backdrop fills the area above them around cutouts. Explore, Dungeons, Heroes, and Bag stay in reach below the village artwork. The map keeps the next available location, regional progress, and selected encounter near the art. Its trails and scroll extent adapt to viewport changes.

Service screens share a safe-area frame, pinned title plate, scrollable content, and fixed return control. The party picker keeps its entry button visible while the player chooses heroes and packs supplies. The roster, Bag, and Blacksmith use recessed portrait and item sockets. The Blacksmith keeps the current tab and Common recipe stats visible.

Hero profiles put ATK, DEF, and SPD in walnut stat cells above a copper name ribbon. The full-body sprite sits in a recessed frame between the four supported equipment slots. Equipped gear displays its rarity and enhancement rank. Green HP and amber XP meters sit beneath the display. The Skills button reveals an icon tray. Tapping an icon opens a persistent-profile popup for the description, MP cost, cooldown, and equip or unequip action. Long descriptions scroll inside the popup.

## Battle

Portrait combat keeps enemy status at the top and hero health, energy, skills, and target controls at the bottom. One opponent uses a full-width status card. Larger formations use side-by-side cards and matching letters over enemies. The turn strip shows the remaining resolution order. The selected creature appears in the arena as separate automatic support.

Choose a skill, then use a target button, enemy card, enemy sprite, or on-field letter. Opponent cards show how many heroes have already queued an attack against that target. The selected skill shows its combat preview.

Attack and block cues name the acting hero or the hero to defend. The same button position changes from Get ready to the active tap, with at least 230 ms to respond in portrait battles. Holds and sweep prompts keep their gold timing tracks. Results show earned XP, gold, drops, unlocks, and party levels. Dungeon checkpoints offer the next encounter or camp, and defeat offers a return to the map.

## Preview and validation

In Unity, **StepQuest → UI → Capture overworld previews** renders the map and encounter sheet at 1080×1920 and 720×1600. **Capture town previews** and **Capture walking guide previews** exercise the corresponding builders. The isolated Play Mode readability captures are under `Logs/SmithValidation/Logs/` in `UiReadabilityVillage`, `UiReadability`, and `UiReadabilityBattle`.
