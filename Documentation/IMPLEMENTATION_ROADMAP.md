# StepQuest implementation roadmap

Core Design v1.0 is the design reference. [Audit](REWORK_AUDIT.md) records the active entry points and reuse decisions.

## Phase 1 — Core simplification

Phase 1 passed the Unity Play Mode smoke test. The player confirmed it was working and authorized Phase 2. Physical Android coverage remains on the release checklist.

- **Objective and reuse:** Bank walking increments once, start with the Knight, simplify Bramble Village and keep the existing portrait battle, inventory and equipment paths.
- **Code:** Centralize bank, spending and fresh walking credit. Persist sensor cursor and balance together. Resolve party IDs against the saved roster. Disconnect legacy step and stamina consumers.
- **Scene, prefab and UI:** Retain the town art and battle prefabs. Wire Guild Hall to the existing combat entry, Blacksmith to recipes, and provide direct Heroes and Bag access. Retire prototype menus and block the legacy dungeon route.
- **Dependencies:** Existing Android motion permission and sensor, hero definitions, authored stage config, item master list and recipe references.
- **Acceptance and tests:** Verify migration, repeat readings, reboot, pause, spending, relaunch and no daily cap. Play a fresh Knight battle. Check victory, defeat, rewards, hero saves and gear in the bag. Run editor validation and repeat sensor checks on Android.

**Implementation checkpoints**

- Step banking is centralized in `PlayerData` and `StepLedger`. `StepQuest.Steps.v1` stores the spendable balance, lifetime total and hardware cursor. The legacy bank carries forward and lifetime tracking starts at migration. Android permission and sensor registration live in `StepCounterController` and `WalkingSensor.java`. Future goals must flush available device steps and snapshot `LifetimeSteps` when activated, then persist their own consumed cursor.
- `CharacterInfoPage` opens Bramble Village. Its Guild Hall uses the existing Forest Road stage and Goblin-only pool as the Phase 1 combat entry. Village Gate is closed, and Heroes, Bag and Blacksmith are reachable directly. Legacy systems remain serialized with inactive scene roots or disabled components.
- The Blacksmith uses the existing immediate recipe and Goblin material drop. Crafting pays gold and materials, equips through the existing manager, and preserves rolled instances. Inventory writes use file replacement with a backup. Phase 2 makes hunt reward delivery recoverable across the existing save stores. Crafting and equipment changes still use separate saves.
- Existing or permanently unlocked heroes retain their saves. The fresh active party is the Knight, and the Buffmage definition's development override is off. Standalone battle results save recovered vitals and are guarded against duplicate processing.
- 18 step-ledger and 40 combat logic checks passed. The project compiled in Unity 6000.2.8f1, the Android sensor compiled against the installed SDK, and Unity validated the Android plug-in import and Buffmage assets. Village and Guild Hall previews rendered at 1080×1920 and 720×1600.
- The isolated Unity Play Mode smoke test passed for the Knight start, legacy step balance, repeated entry guard, Knight Slash through the timing flow, victory and defeat, one-time drops and gold, crafting, equipping and save reload. Its victory and defeat checks drove final HP states to exercise the result handlers. Manual defense timing and physical Android step checks remain.
- Unity's enabled-scene scan reported six missing-script slots, all on inactive prototype objects. The Phase 1 scene bindings need no additional Inspector setup.

**Phase 1 acceptance playtest**

1. In Unity 6000.2.8f1, open `Assets/Scripts/Scenes/CharacterInfoPage.unity` and enter Play Mode. For a fresh Editor profile, copy `Assets`, `Packages` and `ProjectSettings` to a separate project folder, then set a unique **Product Name** in **Edit → Project Settings → Player** before entering Play Mode in the copy. Verify Knight is the only available hero. On an upgraded profile, verify the existing bank, gold, equipment and eligible roster.
2. Use **Tools → Step Debug → Add 100 Steps** twice. Open **Guild Hall → Forest Road → Enter Battle**, then tap **Start Battle**. Verify one entry charge. Test skill selection, target selection, attack timing and defense timing. Win and return to town. Lose a later attempt and verify full HP and energy back in town.
3. Win two Goblin encounters. Open the Blacksmith and craft the Wooden Sword with the Monster Cores and gold. Open Heroes, equip it, then enter a battle again. Stop and restart Play Mode to verify the step balance, gold, gear and character progression.
4. On Android, use a device with a step counter. Grant Physical Activity permission, wait for the first sensor sample, then walk in the foreground, walk while backgrounded, relaunch, and test across a reboot. Compare the bank after each pause and resume. Force-stop coverage depends on whether Android kept a step-counter client registered while StepQuest was closed.

## Phase 2 — Monster hunting

Phase 2 passed the isolated Unity Play Mode smoke test. The player confirmed it was working and authorized Phase 3.

- **Objective and reuse:** Turn the existing standalone battle path and enemy pools into selectable repeatable hunts.
- **Code:** Add stable hunt definitions and saved completion IDs. Use one guarded charge per launch, register rewards once, and keep earlier hunts selectable. Link material drops to recipes.
- **Scene, prefab and UI:** Build Guild Hall hunt cards with enemies, difficulty, cost and rewards. Retain portrait battle and show results with a village return.
- **Dependencies:** Validated Phase 1 step bank, battle handoff and inventory. Requirements for species familiarity and farm unlocks must have stable IDs.
- **Acceptance and tests:** Repeat a completed hunt, reject an unaffordable launch, prevent double charge and repeated rewards, and verify materials, XP, gold, healing and recipe access after reopening.

**Implementation checkpoints**

- `TownHub.asset` defines the Forest Road, Creek Bank and Mushroom Grove hunts. The entries reference authored stage IDs and the existing Goblin, Slime and Mushroom pools in the portrait battle scene. Forest Road is always open and its first clear unlocks the other two. Phase 1 saves carry their balances and gear forward. They earn the first recorded Forest Road clear by winning it in Phase 2.
- The Guild Hall shows encounter details, difficulty, step cost, guaranteed XP, gold and material rewards, and permanent clear status. A paid attempt ends on defeat or application closure. Starting a hunt whose material has no stack in the bag requires one free slot. Hunts stay repeatable after their first clear.
- `StepQuest.Hunts.v1` stores clear IDs and pending victory delivery. The pending record saves absolute reward destinations before touching the bag, player gold or hero saves. Reopen the hub to retry an interrupted delivery. The Wooden Sword uses Monster Cores. The Leather Cap uses Slime Gel and Mushroom. Species IDs are available for Phase 5 familiarity and Phase 4 can read completed hunt IDs.
- The player can verify the loop from the hub by clearing Forest Road, repeating it, then winning the other two hunts and crafting both recipes. Review the three fights and their rewards before starting Phase 3.
- Unity 6000.2.8f1 validated all three scene, pool, enemy portrait and material references. Play Mode covered locked and unaffordable entry, one charge, repeat clearing, all three enemies, XP, victory and defeat, both recipes, and reloading hunt clears and equipment. The recovery check blocked the inventory write, reloaded the persisted journal, retried delivery twice, and verified one reward. The 18 step-ledger and 40 combat-logic checks also passed, and hunt details rendered at both portrait preview sizes. See `Logs/Phase2-Validation.log`.

## Phase 3 — Hero training

Phase 3 passed isolated Unity 6000.2.8f1 Play Mode validation. The player confirmed it was working and authorized Phase 4.

- **Objective and reuse:** Add one roster-wide training slot, using the lifetime walking total and existing hero stat paths.
- **Code:** Persist hero/category assignments, earned-total cursors, retained progress, claims, ranks and capped bonuses. Synchronize available walking before switching. Separate permanent bonuses from equipment and runtime effects.
- **Scene, prefab and UI:** Add Training Grounds, hero/category selection, progress, rank claim and clear stat previews.
- **Dependencies:** Stable hero IDs, step ledger and save-compatible stat composition.
- **Acceptance and tests:** Banked steps never backfill new training. Switching and relaunch retain progress, completing a rank requires a claim, and spam, level-up and equip/load never duplicate bonuses.

**Implementation checkpoints**

- Training Grounds uses the former inn tap target and the existing portrait village UI. It shows one shared slot, available heroes, and progress, rewards and claims for Strength, Endurance, Defense and Agility. A ready rank adds an indicator to the village sign.
- `TrainingSettings.asset` defines each category's first requirement, increase per rank, bonus and cap. The initial requirements are 500 steps for Strength and Endurance, 600 for Defense and 800 for Agility. Starting an assignment saves its current requirement and reward.
- `StepQuest.Training.v1` stores the active hero and category, its lifetime step cursor and paused progress. Activation synchronizes available device steps before changing the cursor. Any uncredited sensor history that becomes available on reopen advances the prior assignment. The spendable bank is independent. Finished ranks wait for a claim and surplus steps earn no progress toward the next rank.
- Claimed ranks and permanent bonuses save with each hero's effective stats. A stale ready record cannot award a rank the hero already owns. Knight stat rebuilds include training and equipment once, and fresh village stats now match the Knight's existing combat defaults.
- The 16 training-ledger, 18 step-ledger and 40 combat-logic checks passed. Unity Play Mode exercised the village controls, two unlocked heroes sharing a slot, paused progress, Play Mode restart with simulated walking catch-up, all four bonuses, rank caps, claim replay protection, and stat preservation through equipment, combat and leveling. The village preview passed at 1080×1920 and 720×1600. Physical Android sensor timing and closed-app capture remain device checks. See `Logs/Phase3-Final-Validation.log`.

## Phase 4 — Passive farming

Phase 4 passed isolated Unity 6000.2.8f1 Play Mode validation. The player confirmed it was working and authorized Phase 5.

- **Objective and reuse:** Add one offline assignment using conquered hunts, the step bank and existing reward types.
- **Code:** Store start, completion, reward and claim state using UTC timestamps. Charge once and make claims idempotent. Set configurable durations and rewards with lower yield per step.
- **Scene, prefab and UI:** Add duration, progress and collect views inside Guild Hall. Keep the battle route available during farming.
- **Dependencies:** Hunt completion IDs and shared reward transaction rules.
- **Acceptance and tests:** Start one affordable assignment, relaunch before and after its end, fight during it, and verify repeated collection or clock changes cannot duplicate rewards.

**Implementation checkpoints**

- Guild Hall → Passive farming lists cleared hunts. The single assignment slot stays occupied until rewards are collected. The 30-minute and two-hour options cost two and four active hunt entries and pay one and two entries' rewards respectively. Durations, costs and yields are configured in `TownHub.asset`.
- `StepQuest.Steps.v1` saves the upfront debit and assignment together. The assignment snapshots its hunt, costs, XP, gold, materials and starting party. The timer uses saved UTC timestamps and requires no background process. Device clock changes can affect when the assignment becomes ready. The farming timer leaves active hunts available.
- Player collection uses the existing guild reward journal. The journal's durable farm receipt prevents a stale assignment from paying again if delivery finishes before the slot clears. A full bag keeps a ready reward available until there is room. Phase 5 adds species familiarity to farm rewards.
- All 83 logic checks passed. The Play Mode run exercised both duration controls, eligibility, upfront payment, active combat during farming, paid assignment persistence, a restart before readiness and a restart after simulated elapsed time. It also verified explicit collection, XP for the starting party, interrupted inventory-write recovery, and replay of a stale assignment after its claim receipt had saved. See `Logs/Phase4-Validation.log`.

## Phase 5 — Creature companions

Phase 5 passed isolated Unity 6000.2.8f1 Play Mode validation. The player confirmed it was working and authorized Phase 6.

- **Objective and reuse:** Add deterministic taming and a dedicated automatic creature slot. Reuse enemy art, creature prototypes, skill execution and turn order.
- **Code:** Persist species familiarity, owned species, selection and bonding cursors. Accrue familiarity from each reward path. Give each creature one active and one passive, with automatic target and action selection.
- **Scene, prefab and UI:** Add Creature Lodge, species cards, tame and select actions, bond progress and a creature battle anchor.
- **Dependencies:** Stable species IDs, shared rewards, step spending, and cursor semantics from training.
- **Acceptance and tests:** Verify familiarity from all sources, fixed taming cost, bonding only the selected creature, and automatic action with no player planning prompt.

**Implementation checkpoints**

- The Creature Lodge uses the existing village artwork and provides familiarity, fixed-cost taming, selection, active and passive ability previews, and bonding progress. `CreatureCatalog.asset` configures species thresholds, step costs, bond ranks and power. Goblin supplies attack and a strike, Mushroom supplies defense and temporary guard, and Slime supplies max HP and healing.
- Hunt victories and farming collection save familiarity with the existing guild reward journal. The encounter victory hook also awards familiarity from defeated species and is available for the Phase 6 dungeon flow. Older saves receive credit for each recorded hunt clear. Previously paid farm assignments use their saved hunt and material quantity to derive familiarity.
- `StepQuest.Steps.v1` saves tamed creatures and the one-time debit together. A separate creature selection uses the lifetime step total at selection, retains prior bonds, and advances only from later step credits. Existing hero training can advance from the same walking. The selected creature enters the portrait battle at its own anchor and auto-plans through the existing turn order. It supports from behind the heroes, and its temporary passives clear before hero progression saves.
- All 96 logic checks passed. Play Mode verified migration, hunt and farm familiarity, the encounter reward hook, exactly-once farming recovery, taming, switching, saved ownership and bonds, concurrent training, and all three creature actions and passives with two heroes. Village previews passed at 1080×1920 and 720×1600. The final run verified clean battle unload after fixing a destroyed-hero check. The full dungeon route will be exercised in Phase 6. See `Logs/Phase5-Final-Validation.log`.

## Phase 6 — Dungeons and party expansion

Phase 6 passed isolated Unity 6000.2.8f1 Play Mode validation. The player confirmed it was working and authorized Phase 7.

- **Objective and reuse:** Add authored multi-fight runs and milestone unlocks using stage configs, BattleManager and the hero registry.
- **Code:** Persist run entry and progress, carry party HP, preserve ordinary rewards on losses and guard final boss rewards. Unlock the second hero and subsequent content by stable IDs.
- **Scene, prefab and UI:** Add Village Gate dungeon cards, progress and boss encounters. Verify layouts with two heroes plus the dedicated creature.
- **Dependencies:** Hunt reward handling, creature turn integration, validated steps and hero saves.
- **Acceptance and tests:** Pay only at entry, verify HP carryover, defeat and restart rules, one-time hero/recipe unlocks and full-party targeting and timing.

**Implementation checkpoints**

- The Village Gate opens the Old Watchtower after a Forest Road clear. `TownHub.asset` configures the 400-step entry and the three encounters: Goblin Patrol, a Mushroom on the Overgrown Stair, and the Elite Goblin boss. All three use the existing portrait battle scene.
- `StepQuest.Steps.v1` saves the entry charge and party checkpoint together. HP and energy carry over, including knocked-out heroes. Leaving between fights or reopening the game lets the party resume the current encounter from the Village Gate for free. Defeat or abandonment ends the run and keeps earned rewards.
- The guild reward journal settles each encounter's XP, gold, materials and eligible familiarity. The first boss clear permanently recruits Buff Mage and unlocks the Watchtower Shield recipe. Choose Buff Mage from Heroes to fill the second controlled slot. The selected creature keeps its own automatic slot.
- All 104 logic checks and 39 Unity Play Mode assertions passed. Play Mode verified the Gate controls, one charge per entry, saved vitals with an active max-HP passive, defeat, reward recovery after a blocked boss save, crafting, and a full Elite Goblin round and return to town with Knight, Buff Mage and the Goblin companion. Runtime and Editor assemblies compiled. Physical Android playtesting remains open. See `Logs/Phase6-Validation.log`.

## Phase 7 — Content, balance and release polish

Phase 7 is implemented and validated in Unity 6000.2.8f1. Android packaging and physical-device checks are deferred.

- **Objective and reuse:** Complete the launch content set and polish onboarding, battle feedback and the pixel-art hub.
- **Code:** Tune costs, rewards, stats, offline behavior and migration. Fix bugs from extended playtests.
- **Scene, prefab and UI:** Finish early hunts, tameable creatures, equipment, two dungeons and bosses. Validate touch targets, safe areas and readability across portrait devices.
- **Dependencies:** Phases 1–6 accepted and Android builds available.
- **Acceptance and tests:** Run a fresh install and upgraded save through onboarding, crafting, offline sessions, all release content and the Android release checklist.

**Implementation checkpoints**

- The launch route has six hunts, three tameable creatures, two playable heroes, and two handcrafted dungeons. Clearing Old Watchtower opens Briar Crossing, which leads to Flooded Meadow and Spore Hollow. Spore Hollow opens Sunken Ruins. Its Mossheart boss unlocks the Marshwalker Boots recipe and a second shared training slot.
- The opening hunts cost 80, 110 and 140 steps. Early XP awards keep the first Forest Road win at one level-up and pace later skills across the opening route. Old Watchtower costs 400 steps, and Sunken Ruins costs 620. The two-hour farming option now charges three hunt costs for two hunts' rewards. Previously paid assignments keep their saved terms.
- The Walking guide explains the step bank, leads players to the first hunt, and offers Android's Physical activity permission from within the guide. The Guild Hall sign marks claimable farming rewards. Combat movement and animation-event waits have fallback paths that let the current turn finish if movement stalls or a timing event is missed.
- All 111 logic checks and 66 Unity Play Mode assertions passed across the clean-profile, launch-route and representative Phase 6 save runs. Unity verified the first Goblin win, all six hunts, both dungeons, a full Mossheart fight, crafting, both training slots, and preservation of paid steps, equipment, party, XP, training, farming and dungeon checkpoints. The village, Walking guide and hunt screens rendered at 1080×1920 and 720×1600. See `Logs/Phase7-FreshSave.log`, `Logs/Phase7-LaunchRoute.log` and `Logs/Phase7-ExistingSave.log`.
- When Android validation resumes, verify permission grant, denial and re-enable, screen-off steps and relaunch catch-up on a supported phone. Check touch timing and safe areas, then verify a signed upgrade and an offline farm claim on-device before release.

## Overworld adventure follow-up

Goblin Frontier is implemented in the existing home scene. The Guild Hall opens the map, and the Village Gate focuses a dungeon on that same map. Regional paths, node positions, milestones and requirements are authored in `GoblinFrontier.asset` and `TownHub.asset`. The map uses existing hunt and dungeon IDs and their reward journal. Briar Captain adds a Knight-level gate and unlocks the Briar Mantle recipe on first clear. The current play and authoring instructions are in `FIRST_PLAYABLE_SLICE.md`.

Unity 6000.2.8f1 compiled the runtime and editor assemblies. All 111 logic checks and 39 isolated Play Mode assertions passed. The runs covered challenge payments, victory and defeat returns, scroll restoration, farming and collection, dungeon continuity, the elite and finale unlocks, crafting, training, taming, a full Unity restart, and a representative older save with a paid expedition. The map and detail sheet were rendered and checked at 1080×1920 and 720×1600. Logs are `Logs/Overworld-Validation.log`, `Logs/Overworld-Reload.log`, `Logs/Overworld-Legacy.log` and `Logs/Overworld-LockedRoute.log`. Touch scrolling and safe areas on physical Android devices remain open.

## Blacksmith, hero roster, and walking farms

These changes supersede the original Blacksmith recipes and the elapsed-time farming described in Phases 4 and 7. Use fresh profiles for this iteration. Old timed assignments have no conversion into walking assignments.

- **Blacksmith and bag.** `Blacksmith.asset` authors the ten levels, rarity odds, stat bonuses, prices, and supply recipes. Crafted gear uses independent instances. The bag stores rank and locking. Equip, enhance, inherit, and sell use an inventory receipt that can recover gold, hero, and checkpoint changes. Material sources are read from `TownHub.asset`. The Blacksmith and map share one tracked gear goal.
- **Roster and party.** Knight starts alone. Creek Bank recruits Archer, Old Watchtower recruits Buff Mage, and Briar Crossing recruits Wizard. The encounter definitions set minimum and maximum party sizes up to three. The existing battle planner and separate creature slot remain in use. The Archer and Wizard use the existing sprites and skills with bounded timing waits.
- **Walking farms.** Each eligible hero unlocks farming with a solo win. An assignment starts at the current lifetime step checkpoint and uses 2,000, 5,000, or 10,000 new steps, with configurable rates and bonuses. It reserves the hero, leaves the step bank intact, and settles a cycle through the existing reward journal on claim or recall.
- **Expedition supplies.** Pack up to three Health or Energy Potions at entry. The victory panel's **Camp & supplies** action returns to the paid map checkpoint. Use a packed potion there to update carried vitals and decrement the bag together. Unused potions stay in the bag.

The current rules, authoring locations, walking scenarios, and playtest path are in [Equipment and walking economy](EQUIPMENT_AND_WALKING_ECONOMY.md) and [First playable region](../FIRST_PLAYABLE_SLICE.md).

**Validation.** Unity 6000.2.8f1 compiled the runtime and editor assemblies. The logic suite passed 126 assertions and checked every level-1 rarity ticket. An isolated fresh profile covered Blacksmith transactions, failed inventory writes, Knight and Archer solo wins, and independent farming. The late-route continuation used seeded prerequisites and exercised the real two- and three-hero planner, the separate creature, the camp button, and a Health Potion at a paid checkpoint. A full editor restart restored the farm, gear goal, Blacksmith level, supplies and paid checkpoint. Replay of an interrupted farm claim paid once. Using an Energy Potion from the map restored the chosen hero's MP in the resumed battle.

Logs are `Logs/Roster-Smith-PlayMode-3.log` for the opening checks, `Logs/Roster-Smith-Dungeon.log` for the late-route continuation, and `Logs/Roster-Smith-Reopen-2.log` for the restart checks. The opening run paused during the late two-hero fight because its test driver retried a skill on cooldown. The continuation used an available skill. The final map and detail panels rendered at 1080×1920 and 720×1600 after correcting clipped and corrupted text. See `Logs/Roster-Smith-PortraitPreview.log`.

### Normal-stat playtest

- The isolated Unity campaign started with the authored level-one Knight. Simulated walking added 5,600 steps across the route. Battles supplied all XP and first clears. Earned gold and materials paid for gear, enhancements, the Blacksmith upgrade, and potions. Two Forest Road wins funded a Common Wooden Sword. Archer then qualified on Forest Road with starter stats. Concurrent farms advanced from the same steps as training and helped fund the equipped sword’s +1 enhancement.
- Old Watchtower has its own level-3 patrol, with 23 HP and 6 ATK. The boss moved to level 5 and 36 HP. The tuned opening run cleared the dungeon, used a camp potion, and recruited Buff Mage with the Knight and Archer that naturally reached levels 6 and 2 at entry.
- Claims now wait until a whole reward is available, so an empty payout cannot restart a farm. The battle action stays fixed below the scrollable party and supply picker. Two-hero minimums are shown explicitly, and Heroes lets players unequip gear for another recruit. Wizard keeps hit tint and knockback without calling a trigger absent from the controller.
- The complete route took 15 fights and cleared all nine locations, including the two dungeons and Briar Captain. Sunken Ruins was cleared with Knight, Wizard, Buff Mage, and the Goblin companion. Total spending was 2,620 steps including taming. The route ended at Blacksmith level 2 with 2,980 steps banked. The shield, maul, and Blacksmith upgrade competed for materials at the expected point, so recipe prices and farm rates stayed at their existing values.

**Verification.** The tuned opening and its continuation passed in Unity 6000.2.8f1. The opening checked the fixed battle action and that a single farm step cannot trigger an empty claim. The continuation verified unequipping from Heroes, potion use between paid encounters, and two real hits on Wizard with no invalid trigger. Runtime and Editor assemblies compiled, and all 126 logic assertions and the rarity checks passed. See `Logs/NormalStats-TunedOpening.log` and `Logs/NormalStats-TunedFinale.log`.

The next playtest checks are physical touch timing, closed-app Android step capture, and whether human players make different gear choices on the opening route.

### Portrait UI overhaul

- Bramble Village, Goblin Frontier, and service menus share the same surfaces, heading treatment, body text, and button states. The village has fixed Explore, Dungeons, Heroes, and Bag shortcuts. Menus pin navigation and the party picker pins entry below the scrollable hero and supplies list.
- The portrait battle scene uses separate enemy and hero rows, an action-order strip, and a lower-screen skill, target, and timing area. Camera-relative formations cover one to three controllable heroes and one to three enemies. The creature remains visibly separate. The existing planner, skill timing grades, rewards, and dungeon checkpoints feed the new interface.
- Unity Play Mode passed 58 checks across a real solo victory and a three-on-three test encounter through multiple rounds and victory. The full party used the camp action, resumed its paid dungeon, and returned to the map after defeat. The test checked both formations at 1080×1920 and 720×1600 and exercised the return controls in the Blacksmith, Bag, Heroes, Training, Lodge, and Walking. The town, walking guide, and overworld preview commands passed at both sizes. Runtime and Editor compilation and the 126 logic checks also passed.

See `Logs/PortraitUI-FullRoute.log` and `Logs/PortraitUI-EditorPreviews-2.log`. UI guidelines and capture commands are in [Portrait UI](../RPG_UI_STYLE.md). Physical touch and device safe areas remain release checks.

### Dungeon UI playtest

- Started from Bramble Village with the authored level-one Knight. Recruited the party and earned its equipment, training, and supplies in play. Completed Old Watchtower and Sunken Ruins through the map, party picker, skill controls, camp, and result screens. Both Sunken Ruins checkpoints resumed without charging steps again. The three-on-three check added a third level-5 Mushroom at Spore Gallery in the isolated test.
- On-field enemy letters now act as touch targets and match the enemy cards and lower target buttons. Enemy cards also show queued attacks so the next hero can see where the party is already committed. Back from targeting leaves the hero available to choose again.
- Strike and block cues show Get ready in the same place as the active button and name the acting or defending character. Portrait reaction taps have a 230 ms minimum window. A hold tracks the pointer device that began the gesture.

**Verification.** The fresh-profile route completed 14 battles, including Mossheart, using scripted pointer input and simulated walking. The Sunken Ruins replay completed all three battles and verified target selection by letter, enemy card, sprite, and lower button. In the 3v3 check, strikes and blocks accepted scripted taps delayed by 190 ms, early taps were rejected, and a hold released in the visible gold zone reported perfect timing. Editor and runtime compilation and all 126 logic checks passed. See `Logs/DungeonUi-Tuned.log` for the fresh route and `Logs/DungeonUi-FinalReplay.log` for the input checks. Physical touch timing remains a device check.

### Compact phone UI

- Corrected the village's scene offsets and aligned its header, artwork, and navigation inside one safe area. Footprints and coins now carry balances, encounter prices, and relevant gold rewards or costs. The village coin balance refreshes when gold is saved.
- Hero details show a portrait, HP and XP meters, one stat line, four equipment slots, and a compact skill list. Gear slots open the matching bag items and equip or unequip actions. Skill selections update without resetting the scroll position.
- Unity compiled and passed 54 Play Mode checks at 360×640 and 390×844 with simulated safe-area insets. Checks covered village touch targets, skill selection, equipment stat updates, and an 80-step solo battle entry. The town, walking guide, and overworld preview commands passed at 720×1600 and 1080×1920. All 126 gameplay logic checks and the rarity checks passed. See `Logs/PhoneUI-Final.log` and `Logs/PhoneUI-EditorPreviews.log`. Physical device fit and touch remain release checks.

### Fantasy palette

- Applied a shared plum and walnut palette with copper trim, ivory type, and teal primary actions to the village, overworld, service menus, and portrait battle HUD. Health, gold, and energy keep distinct colors.
- Gave hero portraits a warm pixel-art alcove and resized Buff Mage skill rows to fit their descriptions and cooldowns.
- Unity compiled and passed 83 Play Mode checks at 360×640 and 390×844, including checks for all three Buff Mage skill rows, scrolling to the final spell, equipment changes, and the 80-step solo battle entry. Both combatants fit in the captured solo battle view. The 126 gameplay checks and rarity checks passed. See `Logs/FantasyUI-Verified.log`.

### Full-body hero layout

- Centered the four heroes' existing full-body sprites between four tappable gear slots. The display fits the visible sprite mesh to account for transparent margins. HP, XP, and core stats sit below the artwork.
- Replaced skill rows with tappable icons. Gold checks mark equipped skills, and the detail view shows descriptions, costs, cooldowns, and the equip action. Slash and Heavy Slash have distinct icons. Knight keeps the selected loadout on battle entry and still auto-equips newly unlocked skills when space is available.
- Unity compiled and passed 136 Play Mode checks at 320×568, 360×640, and 390×844. Checks covered all four hero silhouettes, gear access, skill descriptions, equip and unequip limits, save reload, and the active loadout after entering a solo battle. The 126 gameplay checks and rarity checks passed. See `Logs/HeroStage-Final.log`.

### Hero skill popup

- Skill icons open a compact panel near the bottom of the existing profile, leaving the hero visible above it. The description scrolls when needed. Equip and Unequip update the loadout and its check mark in place. Close or an outside tap returns control to the same profile.
- Unity compiled and passed 149 Play Mode checks across 320×568, 360×640, and 390×844. The run verified popup fit, long-description scrolling, the minimum equipped-skill rule, dismissal, and the saved loadout on solo battle entry. The 126 gameplay checks also passed. See `Logs/HeroSkillPopup-Verified.log`.

### Brass and parchment theme

- Restyled the shared UI with beveled brass frames, gold primary buttons, copper secondary actions, and tan navigation. Village signs and the illustration border use the same palette. Button text and step-price icons use foreground colors selected for each surface.
- Hero profiles now place full-body artwork on textured parchment with a ground shadow and a contrasting stat strip. Occupied gear sockets show rarity colors and enhancement ranks. Skill popups use the shared palette.
- Unity compiled and passed 160 Play Mode checks across 320×568, 360×640, and 390×844. Captures covered the village, hero profile, skill popup, Blacksmith, party picker, and solo battle planning. Checks included readable button metadata, the Common rim and +1 rank marker, and skill popup interactions. All 126 gameplay checks passed. See `Logs/BrassTheme-Final.log`.

### Bramble Village artwork

- Replaced the placeholder panorama in the village hub with an original overhead woodland map. The new point-filtered sprite includes a bell hall, blacksmith forge, inn, lodge, practice yard, and creek crossing. Copper ribbons and amber pointers mark the five existing building destinations.
- Unity compiled and passed 79 Play Mode checks across 320×568, 360×640, and 390×844. All five signs remained legible, their taps opened the intended screens, and the four shortcuts and resource amounts stayed visible. All 126 gameplay checks passed. See `Logs/BrambleVillage-Validation.log`.

The active village illustration is now `BrambleVillagePixel.png`. This version uses broad foliage and stone shapes, flat roof bands, and square window lights. A point-filtered import keeps the step edges crisp at phone size. The follow-up passed 79 Unity Play Mode checks across the same three portrait sizes, including all five destinations. See `Logs/BrambleVillagePixel-Final.log`.

### Framed hero profiles

- Moved ATK, DEF, SPD, HP, and XP above the artwork. The hero stands centered in a walnut recess between the four equipment sockets. The profile uses parchment, layered brass trim, and a copper name ribbon. The village uses matching brass frames around the step and gold counters.
- Unity compiled and passed 166 Play Mode checks across 320×568, 360×640, and 390×844. Checks covered all four hero sprites, displayed stat values, gear taps and rank badges, skill popups, and solo battle entry. All 126 gameplay checks passed. See `Logs/HeroProfileBoard-Final.log`.

### Oakhold pixel-art UI overhaul

- The village now shows the supplied terrain slice with the original header and footer cropped out. Seven in-world ribbons open the existing destinations. The safe-area bars use live steps and gold and the existing navigation.
- Hero profiles share the village resource bar. The upper stat board and name ribbon sit above the full-body sprite and four equipment sockets. Green HP and gold XP meters sit below. A bottom skill tray opens over the profile and leaves the artwork in place when inspecting or changing skills.
- Oakhold LITE supplies the shared frames, button states, slots, and meters. Dark Ages supplies the parchment. Righteous and m5x7 serve as the display and body fonts. The active service screens, map, party picker, battle HUD, timing prompts, and results share those components.
- Unity compiled and passed 328 Play Mode checks. The 320×568, 360×640, and 390×844 runs covered the seven village destinations, gear and skill changes, loadout persistence, and paid solo entry. Combat checks at 720×1600 and 1080×1920 covered 1v1 and 3v3 formation, targeting, timed attack and block, victory rewards, camping, and defeat return. All 126 gameplay regression checks passed. See `Logs/PixelUiOverhaul-Final.log`, `Logs/PixelUiOverhaul-Village.log`, and `Logs/PixelUiOverhaul-Battle.log`.
- The Unity Editor’s town, walking guide, overworld, and encounter previews passed at 720×1600 and 1080×1920. See `Logs/PixelUiOverhaul-Previews.log`. Physical-device review remains open.

### Safe-area headers and typography

- Portrait header controls align with the device safe-area edge. The matching wood backdrop extends to the top of the screen around cutouts.
- Righteous is reserved for titles and major headings. Navigation, building names, counters, stats, and working text use regular m5x7 and the shared type scale. Village ribbons fit larger labels even with a narrow crop. Hero levels stay on one line.
