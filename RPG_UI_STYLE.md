# StepQuest portrait UI

The village, overworld, service menus, and battle scene share warm wood surfaces and beveled brass edges. Primary actions use bright gold, secondary actions use copper, and navigation uses parchment. Dark type pairs with the light buttons, and ivory type pairs with the wood and copper surfaces. Pixel lettering identifies locations and screen headings. A larger body font carries buttons, stats, and instructions. Existing terrain, buildings, sprites, and item art provide the illustrations.

## Village and menus

Bramble Village uses a point-filtered map with broad pixel clusters for the forest, creek, and five tappable buildings. Flat roof colors and square window lights separate the buildings at phone size. Copper ribbons with amber pointers identify each destination and stay attached to its building as the viewport crops the scenery. Footprints mark the step bank and entry costs. The coin marks gold balances, crafting costs, and map rewards. The village header, artwork, and bottom navigation share one safe area. Explore, Dungeons, Heroes, and Bag stay in reach below the artwork. The map keeps the next available location, regional progress, and selected encounter near the art. Its trails and scroll extent adapt to viewport changes.

Service screens share a safe-area frame, pinned heading, scrollable content, and fixed return control. The party picker keeps its entry button visible while the player chooses heroes and packs supplies. The Blacksmith uses the same item-card language for recipes and owned gear, with a visible current tab and Common recipe stat previews.

Hero profiles put ATK, DEF, SPD, HP, and XP in a brass-edged walnut panel above the artwork and use a copper ribbon for the hero name. The original full-body sprite sits in a recessed frame between four parchment equipment sockets. Their rims show rarity, and enhanced items show their current rank. Tap Weapon, Head, Body, or Feet to see the equipped item and compatible gear. Skill icons use gold checks to show equipped choices. Tapping an icon opens a compact popup over the profile for the description, MP cost, cooldown, and equip action. Long descriptions scroll inside the popup, with its controls kept in reach.

## Battle

Portrait combat keeps enemy status at the top and hero health, energy, skills, and target controls at the bottom. One opponent uses a full-width status card. Larger formations use side-by-side cards and matching letters over enemies. The turn strip shows the remaining resolution order. The selected creature appears in the arena as separate automatic support.

Choose a skill, then use a target button, enemy card, enemy sprite, or on-field letter. Opponent cards show how many heroes have already queued an attack against that target. The selected skill shows its combat preview.

Attack and block cues name the acting hero or the hero to defend. The same button position changes from Get ready to the active tap, with at least 230 ms to respond in portrait battles. Holds and sweep prompts keep their gold timing tracks. Results show earned XP, gold, drops, unlocks, and party levels. Dungeon checkpoints offer the next encounter or camp, and defeat offers a return to the map.

## Preview and validation

In Unity, **StepQuest → UI → Capture overworld previews** renders the map and encounter sheet at 1080×1920 and 720×1600. **Capture town previews** and **Capture walking guide previews** exercise the corresponding builders. The isolated Play Mode captures are in the validation project's \`Logs/PortraitUI\` folder.
