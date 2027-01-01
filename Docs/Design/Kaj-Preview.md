# Kaj shelter design preview

Open [KajDesign.unity](../../Assets/Features/Shelter/Design/Scenes/KajDesign.unity) in Unity 2022.1.24f1 and press **Play** in landscape. The preview starts on wave 2 with 125 coins. Stop and start Play Mode to reset. It runs the existing combat simulation with an in-memory campaign. The menu and build scene list stay unchanged.

![Day management screen](Kaj-Day.png)

## Day controls

Tap a cream room outline or its number to open the right drawer. Gold marks the selection. A blocked room shows its clearing cost and any wave requirement. Clearing opens the list of available blueprints and their prices. Selecting a room never spends coins.

Tap the mint balcony outline to see its defender. If any room on the floor is blocked, **مشاهده اتاق** selects the obstruction with the earliest unlock wave. Clearing the whole floor opens the balcony even before construction.

Choose a hired defender to place or replace them. Two posted defenders swap balconies. When a reserve or indoor specialist replaces a defender, the outgoing hero returns to the roster. Mina stays at her fixed post. Dragging a hero onto the room interior does not assign them to the balcony.

## Try two routes

* **Second defender** — On floor ۲, choose پاکسازی آوار (60). Open نیروها, hire the second defender (50), then drag them onto the balcony on floor ۲. Alternatively, tap the balcony and select the defender. Check نمای دفاع to see the occupied posts’ reach along the enemy lane. Tap بازگشت به پایگاه to return.
* **Rooms** — Restart, clear floor ۲, then build either available blueprint (40). Select the other blueprint to retrofit (20). The remaining balance should be 5. Scroll down for dismantling. It requires a second tap and gives no refund. You can move the last defender indoors during the day. Assign at least one defender to an operational balcony before starting the wave.

Choose شروع موج ۲ to fight. The repair control becomes available when the barricade is damaged and the generator has enough charge. Victory advances the wave. Defeat opens management for another attempt.

## Live campaign controls

[ShelterDefense.unity](../../Assets/Scenes/ShelterDefense.unity) shares the Day drawer with the preview. Day purchases and assignments here update the campaign save. Use KajDesign for experiments.

During a live wave, tap an occupied floor to slow combat to 40%. A green line means a clear shot. A red line marks a blocked shot and the yellow diamond shows the first impact.

* Tap a Walker to lock on. Select the defender again to inspect the shot. Tap the selected floor again to clear the lock.
* Tap another highlighted floor to move, or swap if occupied. Each floor takes 1.5 seconds of game time. Defenders hold fire in transit. The Day formation returns after the wave.
* Tap the sky, انصراف, or Back/Escape to cancel.
* Drag نورافکن onto the street, or tap the button and then the street. For 30 power it slows enemies by 65% inside the beam for 4 seconds. The 10-second cooldown starts on activation.
* تعمیر اضطراری spends 20 power to restore up to 25 barricade HP, with a 12-second cooldown. Tune both abilities on FirstWaveController.

## What to edit

| Change | Unity location |
| --- | --- |
| Colors, font, type scale, Mina’s tips | [KajTheme.asset](../../Assets/Features/Menus/Kaj/KajTheme.asset). Edit before entering Play Mode. |
| Layout, spacing, touch targets | Open [KajDesk.prefab](../../Assets/Features/Menus/Kaj/KajDesk.prefab) in Prefab Mode. Edit RectTransforms under **Safe area → Management**, **Status** or **Combat**. Activate Combat temporarily to edit the meters. Preserve the component references on the root. |
| Initial money and wave | Preview scene → **First Wave → First Wave Controller**. Keep **Design Preview** on to isolate saves. |
| Camera, glide time and range colors | Preview scene → **Main Camera → Kaj Framing**. Keep Day Width aligned with the Management panel’s left anchor. |
| Floor placement | Each **Room Slot View** needs an ID matching its definition. Its bounds cover the whole slot. **Shelter Shell View → Balcony Width** sets the right edge reserved for balconies in shell units. See [KajShell.prefab](../../Assets/Features/Shelter/Kaj/KajShell.prefab). |
| Balcony access | On each **Shelter Definition**, give all rooms on one floor the same positive **Floor Number**, including rear rooms. Enable **Has Balcony** only on slots with a balcony. Enable **Combat Post Ready** when the firing rig is present. Zero preserves legacy independent slots. |
| Touch styling | Edit **Day room targets** and **Day balconies** in KajTheme. The HUD copies its selected-room border for each touch area. Edit the four edge thicknesses on the prefab to change every outline. |
| Header art | **KajTheme → Management artwork** selects the clearing, defense and construction crops from `DayBanners.png`. Each rectangle uses normalized UV coordinates from the bottom left. Keep the subject on the left so the Persian title remains legible. |
| Button artwork | **Tab Icons** follows the tab order. **Icon Regions** maps each `DayIcon` to a crop of `DayIcons.png`. Add a **Blueprint Icons** entry for a new blueprint or use the tools fallback. Adjust **Steel**, **Rim**, **Brass**, **Corner** and **Border** to retheme the buttons. |
| Hero portraits | Assign a hero definition and a square region of `DayRoster.png` under **Portraits**. A new recruit uses the team icon until a portrait is assigned. Both the roster and the balcony picker read this mapping. |
| Prices and unlocks | Shared [Kaj definitions](../../Assets/Features/Shelter/Kaj). Changes affect gameplay too. |
| Hero and blueprint names | Edit **Display Name** on the hero or blueprint definition. Enter logical Persian text. The view shapes it for TMP. Keep published IDs stable. |
| Drawer rows | Edit **Management → Options → Content → Option template** on the HUD prefab. The hidden template is cloned and reused as the list grows. The content layout controls spacing. |
| Gameplay art | Assign prefab and icon links on [KajPresentation.asset](../../Assets/Features/Shelter/Kaj/KajPresentation.asset). Keep battle art out of the rule definitions used by the main menu. |
| Defender | Map a hero definition to a prefab with an `IDefenderPresentation` component on its root. Place the root at the soles. The fallback covers heroes without their own rig. |
| Rubble, muzzle flash and commander | Open the shell prefab. Assign each overlay, muzzle flash and post anchor on its **Room Slot View**. Edit Mina’s frames and playback speeds on **Commander Presentation**. |
| Firing and melee | In ShelterDefense, adjust **First Wave Combat** for range, aim height, steep-angle threshold, interval multiplier and enemy stats. The first attack anchor defines the central lane. Move the anchors under the barricade to stagger arrivals. |
| Barricade tiers | Follow **Barricade Root** on [KajStreetReliefBase](../../Assets/Features/Shelter/Kaj/KajStreetReliefBase.asset). Each **Next** link leads to one purchase. An empty link disables the button. |
| Adding a level | In the Kaj folder choose **Create → Survive → Barricade Tier**. Set a unique stable ID, a positive cost and a higher **Health Bonus** (total extra HP above level 1). For example, use 125 for another +25 after level 5. Drag the new asset into the previous tier’s **Next** field. Append levels to preserve existing saves. |
| Barricade art | In **KajPresentation → Barricades**, add the tier, sprite and cable shackle position in pixels from the sprite’s bottom left. Omit the entry to keep the previous artwork. |
| Walker frames | Edit [WalkerAnimationSet.asset](../../Assets/Features/Enemies/Walker/WalkerAnimationSet.asset) and its atlas. Keep the 16-pixel bottom margin, custom pivot and pixels per unit consistent. |

To add a blueprint, give it a unique ID, name and prices and add the definition to **Blueprints** on the shelter. Enable **Unlocked By Default** for rooms that all campaigns receive, including existing saves. For earned rooms, leave it off and grant the ID through `RunProgression.TryUnlockBlueprint` when the reward is earned. Include the resulting snapshot in the reward save. The preview has no reward screen. Assign an entry in the presentation catalog when art is available.

Use **Survive → Kaj → Refresh preview from battle scene** after changes to the live shelter or firing parameters. It replaces the preview scene, including scene-only overrides, and keeps the HUD prefab and theme. Review changes in Git before committing.

## Scope and verification

This design targets the current four floors, three roster entries and three blueprints. The drawer scrolls vertically when options exceed the visible area. Drag a hired hero horizontally toward a balcony to move them. All four balconies support combat after clearance. The range marks project each occupied post’s range onto the central attack lane. Each upper room owns a distinct rubble overlay. Blueprint labels stand in for furnished interiors. Room powers, skill trees, specialization effects and recorded callouts are pending.

Run **Test Runner → PlayMode** with the filter `DesignPreview`. The layout test writes day, built-room, range and combat captures to `Logs/Kaj`. Check the 1280 × 720 and 1600 × 720 day views and verify touch targets on a physical Android device before promotion.
