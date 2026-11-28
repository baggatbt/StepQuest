# StepQuest rework audit

## Hero roster and walking-farm follow-up

Hero definitions already register additional heroes, and combat planning already iterates the party. The two-hero limit also appears in the saved party filter, two spawn/bar bindings, and turn resolution's companion equality checks. Keep the existing planner, timing, camera, creature actor and reward journal. Add per-encounter selection and a third ally presentation using the existing battle assets. Dungeon checkpoints already snapshot hero IDs.

PlayerData owns validated lifetime step credits. Each walking assignment can measure progress from its own lifetime baseline, just as training and bonding do. The old timer slot and duration UI are retired. Fresh validation profiles are used for this rework.

## Blacksmith follow-up

The active Blacksmith already crafts independent equipment instances. `inventory.json` and the equipped-gear records in `CharacterData` store rolled stats, while hero saves already include the effective equipment bonuses. Extend both instance records and keep stat changes incremental. Equipment definition IDs are existing item IDs. Positive rarity gains and enhancement should be deterministic after crafting.

The current crafting manager writes inventory before gold. Use the atomic inventory write as a commit point and record recoverable gold, hero and expedition changes alongside it. Reuse existing item templates, recipe unlocks, equipment slots, the reward journal, and the authored hunt and dungeon rewards for material sources. Legacy consumables and timer-based crafting remain outside the active Blacksmith route.

## Overworld follow-up

The Phase 7 Guild Hall, Gate and farming windows are separate menus over the same content. Replace those entry points with a single authored map and reuse `AdventureProgress`, `HuntProgress`, `FarmingProgress` and `DungeonProgress` for entries, rewards and checkpoints. The prototype `Node` computes distance-based prices and hands off to the older selection menu. Its scene references and story records can stay in place while the shipping hub uses stable encounter IDs and `MainMap` artwork.

Keep both enabled scenes, the existing step ledger, battle stages and timing, Knight XP, saved parties, training, gear and creature records. Existing hunt and dungeon IDs are the map's completion records. The new elite can use a level gate without changing the requirements of any Phase 7 encounter.

Reviewed against all 19 sections of Core Design v1.0. The enabled Unity 6000.2.8f1 scenes are `CharacterInfoPage` and `TestPortraitBattle`. The home scene serializes most of the prototype systems alongside the current village. Scripts in `Assetsold`, demo scenes, and recovery scenes are outside the shipping scene path.

| System | Decision | Findings |
| --- | --- | --- |
| Step tracking and bank | Modify | Persistent `PlayerData` polls `StepCounterController`. The Android AAR exposes a boot-cumulative sensor value and initially returns zero before a callback. Live and startup accounting use different cursors, the Town Core caps the bank, and the Editor cheat alters the live cursor. The enabled home scene also contains `RealWorldStepCounter`, which targets the inactive prototype `PlayerManager`. Use one saved bank, cumulative earned total and hardware cursor. |
| Hub and scene flow | Modify | `AdventureScreen` builds the pixel-art town over existing controls. The Guild Hall currently manages heroes, the Blacksmith sells equipment, the Inn restores HP and stamina, and the Gate opens an exploration screen. Preserve the scene, artwork, theme, overlays and portrait layout. Route the active village through the existing configured encounter, party, inventory and equipment crafting. |
| Actors and combat | Keep core | `CompanionSpawnController` resolves saved party IDs through `GameManager`, then populates `BattleManager`. `Character`, `Companion`, `Enemy`, `Skill`, timing code and presentation already support planning, speed and priority, targeting, timed actions, defense, HP and energy. Battle completion is latched before rewards. Enemy death has a separate material-drop path. Preserve these paths and recover standalone participants without a recovery task. |
| Hero and account data | Modify | Knight is the only hero in the home scene's base roster. `PlayableHeroDefinition` discovers Buffmage with a development bypass. Party IDs and old live-companion snapshots coexist. Save keys store hero data, party IDs and unlocks separately. Duplicate scene callbacks and mutable hero assets complicate startup and scene reload. Keep saved permanent unlocks and use runtime copies of authored hero defaults. |
| Equipment, crafting and bag | Modify | `GameManager` owns an item master list and `inventory.json`. `EquipmentManager` and `CharacterData` persist equipped instances and effective stats. Load reconstructs rolls without reapplying bonuses. There are both timer-based crafting and immediate recipe systems. The latter currently charges steps and can consume inputs before checking output space. Reuse immediate recipes and existing equipment for the Blacksmith. |
| Stages and dungeons | Disable legacy route, implement new in Phase 6 | Home `GameManager.allStagesData` is embedded inspector data with battle pools and linked stage IDs. Old map nodes and additive travel use run-scoped unlocks and unsecured loot. The current standalone bridge uses a single scene load and a separate victory path. Reuse battle configuration and pools for handcrafted sequences later. |
| Creatures | Implement new in Phase 5 | Tamed Goblin and slime prototype scripts, prefabs and abilities exist. Tamed Goblin is represented as a playable-style companion. No progression-linked species familiarity, bonding, or dedicated automatic party slot was found on the active scene path. |
| Training and farming | Implement new in Phases 3 and 4 | Legacy research advances from step events, and background missions use the spendable balance as a progress counter. Neither is a suitable persistent assignment model. Reuse skill, stat, material and timer UI pieces where applicable. |
| Prototype progression | Disable | Worker/gold producer panels, Town Core, mission systems, research, merge requests/objectives and recovery are coupled to older UI and saves. Some subscribe in `OnEnable` or initialize in `Awake`, so hiding a button alone leaves active dependencies. Preserve scripts, assets and legacy save records while disconnecting these roots from the shipping path. |

**Save compatibility.** Prefer the last saved live sensor cursor over the older startup baseline and carry forward the existing bank. Keep player gold, hero IDs and stats, equipped instances, inventory and legacy quest/map data in their current formats. Legacy saves cannot reconstruct historical lifetime steps. Reward and equipment writes span separate records, so interrupting their commits can leave a partial result. Keep that boundary visible when adding transactional rewards and progression in later phases.

The Unity scene scan found six existing missing-script slots. All belong to inactive prototype logging, minigame, dungeon map or timing-aid objects. The active village and battle routes passed Play Mode validation with those objects inactive.
