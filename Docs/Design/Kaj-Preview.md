# Kaj shelter design preview

Open [KajDesign.unity](../../Assets/Features/Shelter/Design/Scenes/KajDesign.unity) in Unity 2022.1.24f1 and press **Play** in landscape. The preview starts on wave 2 with 125 coins. Stop and start Play Mode to reset. It runs the existing combat simulation with an in-memory campaign. The menu and build scene list stay unchanged.

![Day management screen](Kaj-Day.png)

## Try two routes

* **Second defender** — On floor ۲, choose پاکسازی آوار (60). Open نیروها, hire the second defender (50), then drag them onto floor ۲. Alternatively, tap the defender, choose a floor and select بالکن. Check نمای دفاع to see the occupied posts’ reach along the enemy lane. Tap بازگشت به پایگاه to return.
* **Rooms** — Restart, clear floor ۲, then build either available blueprint (40). Select the other blueprint to retrofit (20). The remaining balance should be 5. Dismantling requires a second tap and gives no refund. A hero can occupy the interior once another defender covers the street.

Choose شروع موج ۲ to fight. The repair control becomes available when the barricade is damaged and the generator has enough charge. Victory advances the wave. Defeat opens management for another attempt.

## What to edit

| Change | Unity location |
| --- | --- |
| Colors, font, type scale, Mina’s tips | [KajTheme.asset](../../Assets/Features/Menus/Kaj/KajTheme.asset). Edit before entering Play Mode. |
| Layout, spacing, touch targets | Open [KajDesk.prefab](../../Assets/Features/Menus/Kaj/KajDesk.prefab) in Prefab Mode. Edit RectTransforms under **Safe area → Management**, **Status** or **Combat**. Activate Combat temporarily to edit the meters. Preserve the component references on the root. |
| Initial money and wave | Preview scene → **First Wave → First Wave Controller**. Keep **Design Preview** on to isolate saves. |
| Camera, glide time and range colors | Preview scene → **Main Camera → Kaj Framing**. Keep Day Width aligned with the Management panel’s left anchor. |
| Floor placement | **KajDesk → Floor Heights**, ordered ground floor first. The numbered targets follow the world camera. |
| Prices and unlocks | Shared [Kaj definitions](../../Assets/Features/Shelter/Kaj). Changes affect gameplay too. |
| Dynamic labels and button actions | [KajDesk.cs](../../Assets/Features/Menus/Kaj/KajDesk.cs). Supply logical Persian text. The view shapes it for TMP. |

Use **Survive → Kaj → Refresh preview from battle scene** after changes to the live shelter or firing parameters. It replaces the preview scene, including scene-only overrides, and keeps the HUD prefab and theme. Review changes in Git before committing.

## Scope and verification

This design targets the current four floors, three roster entries and three blueprints. The drawer has three option rows. Add scrolling before expanding the catalog. Only floors ۱ and ۲ have working defender rigs. The range marks show the reachable part of the current single street lane. The original stair and rubble art remains visible. Blueprint labels stand in for furnished interiors. Room powers, skill trees, specialization effects and recorded callouts are pending.

Run **Test Runner → PlayMode** with the filter `DesignPreview`. The layout test writes day, built-room, range and combat captures to `Logs/Kaj`. Check the 1280 × 720 and 1600 × 720 day views and verify touch targets on a physical Android device before promotion.
