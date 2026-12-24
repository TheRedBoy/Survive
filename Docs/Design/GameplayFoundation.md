# YALDA: Gameplay Foundation

**Status:** Proposal v0.1 (2026-12-17). Nothing here is approved until it is recorded in [PROJECT_LOG.md](../../PROJECT_LOG.md). All numbers are provisional tuning values.

> **Partly superseded (2026-12-17).** The owner approved generator power for abilities during a night, moving defenders between floors by the stairwell, and replacing the police station with a neighborhood relief and radio base. The relocation and progression model is still open. Version 0.2 will merge these changes.
**Purpose:** Define the overall game logic so the technical design can start. Story details live in a separate story bible.

---

## 1. Design pillars

1. **Every night is a decision, not a spectacle.** Heroes fire automatically, but the player makes three or four meaningful decisions during each wave and several before it.
2. **Hope has a price.** Saving more people makes the shelter more dangerous. This is the core tension of the game.
3. **Mechanics carry the story.** Rules such as light, sound, seats at the table, and old habits are both story facts and gameplay rules.
4. **Short sessions, a long arc.** One night is a 6–10 minute session. The full campaign spans one autumn and ends on Shab-e Yalda.

## 2. Three unifying rules

These rules explain the world and drive most systems.

| Rule | Story meaning | Gameplay effect |
|---|---|---|
| **The infected follow sound and fear light.** | The Khabgard walk toward voices. Their fungus withers in light. | The broadcast creates waves. Dawn ends the night. The spotlight is a weapon. The finale is lighting Milad Tower. |
| **Each infected keeps the habit of its old job.** | They are sleepwalkers repeating their lives. | Each enemy type has one rule that demands a specific response. For example, the infected medic heals other infected. |
| **Every person is either at a window or at a job.** | The shelter is a community, not an army. | A recruited person can defend a post or staff a room, but not both. This is the main management trade-off. |

## 3. Campaign structure

The outbreak starts on **1 Mehr**, the first day of school, and the campaign ends on **30 Azar, Shab-e Yalda**. Not every calendar night is playable. Time skips between nights ("three days later").

| Act | Month | Shelter | New twist | Playable nights (target) |
|---|---|---|---|---|
| 1 | Mehr | Kalantari (police station) | Core loop and one street lane | 10 |
| 2 | Aban | Metro station | A second approach from the tunnel (two-front defense) | 10 |
| 3 | Azar | Grand Bazaar | Several narrow lanes and limited sightlines | 10 |
| Finale | Shab-e Yalda | Milad Tower | The longest and hardest night: survive until dawn and light the tower | 1 (plus 2 or 3 short prelude nights) |

**Night length follows the real calendar.** A Tehran night lasts about 12 hours at the start of autumn and more than 14 hours on Yalda.
`waveDurationSeconds = nightHours × secondsPerNightHour`. The provisional `secondsPerNightHour` is 12–15.
The HUD shows the Persian date and a countdown ("47 nights until Yalda").

## 4. The night loop

```mermaid
flowchart LR
    Day["Day: story card, build, assign, upgrade"] --> Dusk["Dusk: choose broadcast level"]
    Dusk --> Night["Night: defend until dawn"]
    Night -->|"Barricade holds"| Dawn["Dawn: results, recruits, radio cliffhanger, save"]
    Night -->|"Barricade breaks"| Retry["Night lost: keep earned supplies, retry the night"]
    Retry --> Dusk
    Dawn --> Day
```

1. **Day (management, no timer).**
   - One story card, such as a knock at the door or a radio caller, with two or three choices.
   - Spend supplies to clear rooms, assign functions, hire and upgrade people, and upgrade the barricade.
   - Assign each person to a post, a job, or rest.
2. **Dusk (broadcast).** Choose the broadcast level. See §5.5.
3. **Night (wave).** Enemies spawn over the night's duration. Heroes fire automatically, and the player uses Mina's skills and hero skills. See §5.6.
4. **Dawn (results).** At dawn, any remaining infected retreat from the light. The game shows the supplies earned, injuries, and new arrivals from the broadcast, then plays a short radio message that ends on a cliffhanger. Progress is saved.

## 5. Systems

### 5.1 Resources

- **Supplies** is the only currency in the MVP. It replaces "coins" and is backed by the existing `SupplyWallet`. Supplies come from kills, dawn rewards, storage workers, and story choices. They are spent on everything.
- **Hope (0–100)** is planned for after the MVP. Broadcasting, saving callers, and kind choices raise it. Silent nights, losses, and harsh choices lower it. Thresholds change global fire rate (±10%) and recruit chance. At very low Hope, people leave.
- **No food upkeep** for now. Revisit only if the economy needs a long-term pressure.

### 5.2 Shelter and rooms

- Each shelter is a side-view cutaway with floors. At the start, every floor except the first is blocked by rubble. Clearing a floor costs supplies.
- Each cleared floor provides **one street-facing post** and **one function slot**. The ground floor's post is the front door behind the barricade.
- Room functions:

| Function | Effect | Phase |
|---|---|---|
| Radio Room | Required. Mina works here. Upgrades raise the maximum broadcast level and unlock callers. | MVP (fixed, ground floor) |
| Workshop | Barricade upgrades and cheaper Emergency Repair | Act 1 |
| Infirmary | Injured people recover twice as fast | Act 1 |
| Storage | Each worker adds supplies at dawn | Act 1 |
| Roof | Spotlight and antenna upgrades | MVP (Spotlight only) |

### 5.3 People (heroes)

There is a single entity type. Every recruit is a **person** with:
- A **combat role** (Rifleman, Shotgunner, Marksman, or Support), base stats (damage, fire rate, range, HP), and one weapon slot.
- A **work skill** that makes them better in one room function.
- **One active skill** that the player taps during a night, with a cooldown, and **one passive**.
- **Levels** bought with supplies. Levels 2, 4, and 6 unlock chapters of that person's story.
- An **assignment**: post, job, or resting.

**Injury, not death.** Enemies that reach the posts, such as Spitters and Leapers, damage people. At 0 HP, a person is injured and out for one or two nights. Permanent losses happen only through authored story events.

**Recruitment.** New people arrive at dawn based on the broadcast level. Each arrival is a small story card: let them in or not. Hiring costs supplies to equip them. There is no gacha.

### 5.4 Weapons

A weapon defines damage, fire rate, range, and projectile presentation. In the MVP, each hero has a fixed weapon. Later, weapons come from story rewards and expeditions and can be swapped within the hero's role.

### 5.5 Broadcast

| Level | Name | Threat budget | Special enemies | Arrivals at dawn | Story |
|---|---|---|---|---|---|
| 0 | Silent | ×0.6 | None | None | No callers. Hope −5 (after MVP) |
| 1 | Low | ×1.0 | Rare | 30% chance of one | Some callers |
| 2 | Normal | ×1.3 | Normal | One | Most callers |
| 3 | Loud | ×1.7 | Frequent, with Screamers | One or two, sometimes a rare recruit | All callers, including the rival frequency |

- The radio room's level caps the maximum broadcast level.
- Some story beats require a minimum broadcast level, so playing safe means missing parts of the story.
- Silence never wins by default. It yields fewer kills, so fewer supplies, and no new people.

### 5.6 Night combat

- **Spawning.** Each night has a threat budget. The broadcast multiplier scales it, and the budget is spent on enemies by their threat cost, following the night's allowed enemy list and any scripted spawns. Generation is deterministic from the night definition, the broadcast level, and a seed.
- **Victory.** The barricade holds until dawn. Infected still alive at dawn retreat. This changes the current rule, which requires killing every enemy.
- **Defeat.** The barricade reaches 0. The night is lost, earned supplies are kept (the current rule), and the night is retried. The day's story choices stay locked so retrying cannot change them.
- **Player actions during a night:**

| Action | Source | Cost model | Phase |
|---|---|---|---|
| Spotlight | Roof | Cooldown. Slows everything in a cone and stuns fungal variants. | MVP |
| Emergency Repair | Existing | 20 supplies for up to 25 HP | Exists |
| Siren | Police car | Cooldown. Lures enemies to a point for a few seconds. | Act 1 |
| Hero skills | Each assigned hero | Cooldown. Example: Arash's "Steady Aim" makes his next five shots critical hits. | Act 1 |

- **Breach (after MVP).** Instead of instant defeat, a broken barricade could let infected into the ground floor while the upper posts keep fighting. This is a layered defense. For the MVP, a broken barricade is defeat.

### 5.7 Enemies

Each enemy gets exactly one rule that demands a specific response. Introduce a new type every two or three nights.

| Enemy | Habit | Rule | Answer | Act |
|---|---|---|---|---|
| Walker | — | Baseline | Any fire | 1 |
| Runner | A jogger | Fast and fragile | Early fire, range | 1 |
| Screamer | — | If alive for N seconds, calls an extra group | Priority target, Spotlight | 1 |
| Worker | Construction worker | Barricade damage ×2 (tools) | Kill before contact | 1 |
| Brute | — | High HP and heavy barricade damage | Focus fire, repair | 1 (boss) |
| Spitter | — | Ranged attack on upper posts that injures people | Upper-floor marksmen, Infirmary | 2 |
| Medic | Doctor | Heals nearby infected | Priority target | 2 |
| Riot | Riot unit | A front shield blocks ground-level shots | Fire from the upper floors | 2 |
| Dog | — | Fast packs | Shotguns, Siren | 2 |
| Crawler | — | Low profile, ignores barbed wire | Ground-post shotgun | 2 |
| Crawler Behemoth | — | Boss | — | 2 (boss) |
| Exploder | — | Explodes at the barricade. Shooting it early also hurts nearby infected. | Kill at range | 3 |
| Soldier | Conscript | Reduced damage from small arms | Heavy weapons, skills | 3 |
| Leaper | — | Jumps over the barricade to attack the ground post | Ground-post support | 3 |
| Variant / Screecher Hive | Fungal | Spreads spores. The Hive spawns more infected. | Spotlight | 3 (boss) |

The Yalda finale mixes everything. Insignia such as flags and "POLICE" text are removed from zombie art for store compliance.

### 5.8 Story events

- **Event:** conditions → text and portrait → two or three choices → effects.
- **Conditions:** night or date, flags, broadcast level, presence of a person, Hope range.
- **Effects:** supplies ±, recruit, injure, a person leaves, Hope ±, set a flag, unlock a caller.
- **Delayed consequences:** a choice sets a flag that a later event checks ("he remembers").
- **Delivery points:** the day card, recruit cards at dawn, the radio message at dawn, and authored mid-wave moments such as the Night 1 cell choice.

### 5.9 Relocation between acts

| Carries over | Resets |
|---|---|
| People, levels, weapons, story flags, Hope | Building, rooms, barricade level |
| Supplies up to a carry cap, chosen in a "pack the bags" scene | Anything over the cap |

The new building introduces its own twist (§3). An act-to-act upgrade tree for know-how (for example, cheaper barricade repairs) is optional.

### 5.10 Retention and monetization (after MVP)

- **Daily fāl-e Hafez:** once per real-world day, one curated verse that gives a small buff for the next night. Sharable as an image.
- **Yalda table roster:** each person has a seat. A lost person's seat stays empty.
- **Monetization candidates:** rewarded ads (double dawn supplies, an extra repair), a starter pack, cosmetics. No gacha and no energy system. In-app payments use the Cafe Bazaar (Poolakey) and Myket SDKs.
- **Post-campaign:** an endless mode, then seasonal content such as Nowruz.

## 6. Scope

### MVP vertical slice: Act 1, nights 1–3

- A prologue: Ostovar hands over the keys, and the Arash cell choice happens during Night 1.
- The day phase with one story card per day.
- Broadcast levels 0–2.
- Night victory at dawn, with Walker, Runner, and Screamer enemies.
- Two posts (ground door and Floor 2), clearing Floor 2, and one recruit arriving from the broadcast.
- The Spotlight and the existing Emergency Repair.
- A dawn summary with a radio cliffhanger.
- Save version 2, migrating version-1 saves.

This proves the full loop. Everything else is content and depth added on top of it.

### After MVP

In rough order: Hope, room functions, hero skills and levels, Siren, the rest of Act 1, injuries and the infirmary, the daily fāl, relocation, Acts 2–3, breach, expeditions, the finale, monetization.

## 7. Technical implications

- **Definitions as ScriptableObjects:** `NightDefinition` (date, night hours, threat budget, enemy weights, scripted spawns, story events, introduced enemy), `EnemyDefinition` (HP, speed, damage, reward, threat cost, behavior parameters), `HeroDefinition`, `WeaponDefinition`, `ShelterLayout` (floors, posts, function slots, clear costs), `BroadcastTable`, `StoryEvent`, `SkillDefinition`.
- **Runtime state in plain C#:** `CampaignState` (act, night, flags, Hope, locked choices), `ShelterState`, `RosterState` (level, injury, assignment), `SupplyWallet` (exists), and `NightSession` (broadcast level, spawn schedule, timer, result).
- **Flow:** a small state machine, Day → Dusk → Night → Dawn, plus Act Transition.
- **Enemy behaviors:** small composable components such as a front shield, healing aura, explode-on-death, or call-reinforcements, rather than an inheritance tree.
- **Refactoring the existing code:** `RunProgression` and `FirstWaveController` are specific to Floor 2. Generalize them to lists of rooms and posts, and split the controller into flow, HUD, and save responsibilities. Bump `ProgressSnapshot` to version 2 with migration from version 1.
- **UI:** replace the IMGUI HUD with uGUI or UI Toolkit, plus a Persian right-to-left text solution.
- **Valuable tests:** spawn-budget math and determinism, broadcast effects, dawn resolution, assignment rules, injury recovery, relocation carry-over, story condition and effect evaluation, save migration.

## 8. Open decisions

1. Victory at dawn instead of killing every enemy. *Recommended.*
2. A person can staff a post or a job, but not both. *Recommended.*
3. Hope outside the MVP, added during the full Act 1. *Recommended.*
4. Breach is instant defeat in the MVP, with a layered defense later. *Recommended.*
5. Story events built with a small custom ScriptableObject system for the MVP. Ink is an alternative and would add a dependency. *Custom recommended for now.*
6. The vertical slice is Act 1, nights 1–3. This extends the earlier one-night proposal. *Recommended.*
7. A high-resolution source for Mina is needed. The archived concept is a 256 × 511 JPEG.
