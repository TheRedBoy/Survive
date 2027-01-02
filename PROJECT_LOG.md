# Survive project log

## 2027-01-02 Game Planner guns

- Survive > Game Planner > Guns discovers WeaponDefinition assets under Assets, including imports while editing. Use Create > Survive > Weapon for new guns. The service AK and pump shotgun retain existing defaults. Art-only designs remain outside the list.
- Owner selected rounds per burst, spacing and cooldown with calculated rounds/s before reloads. Custom timings use individual shot sounds. Supply cost is stored for future purchases and accuracy is informational. Disabled guns cannot fire. On-hit damage ticks each second for the configured duration, refreshing by weapon ID without stacking or postponing the next tick.
- Isolated Unity 2022.1.24f1 runner on HEAD plus feature files, excluding local balance changes. `./Logs/GunTests.ps1 EditMode Burst` passed 379/379 including live import, save and revert. `./Logs/GunTests.ps1 PlayMode Burst "WeaponAudioSceneTests;WeaponEffectFinishesEnemyDuringGunCooldown;DefenderPostTests"` passed 24/24 including custom audio and timed kills. Both exited 0 with no skips. Android untested.

## 2027-01-02 Realistic 90-weapon arsenal spec and first 30 models

- Updated [ArtReview/Weapons/Arsenal/README.md](ArtReview/Weapons/Arsenal/README.md) to the owner-requested 9-class, 90-model realistic Tehran progression roster (folding DMRs such as SVD Nakhjir into Snipers and replacing generic placeholder names and fantasy Tier-10 ornaments with authentic salvage, NAJA/Artesh service firearms, and tactical Spec-Ops builds).
- Replaced the two rejected cartoon assault rifle drafts (`AR01-05.png`, `AR06-10.png`) and generated `SG01-05.png`, `SMG01-05.png`, `SMG06-10.png`, and `HG01-05.png` (30 right-facing 32-bit transparent PNG weapon models total, matched to `StarterRifle.png` and `PumpShotgun.png` with cleared interior trigger-guard/skeleton-stock cutouts and un-matted dark-room edges).
- Nano Banana image generation hit model capacity quota (`HTTP 429 ResourceExhausted`, ~3h50m reset) after completing 6 sheets; the remaining 12 sheets (60 models: `SG06-10`, `HG06-10`, `MG01-10`, `SR01-10`, `RL01-10`, `GR01-10`, `GL01-10`) remain queued. No runtime Unity changes.
- Extended `Tests/Art/Test-Arsenal.ps1` across all 18 9-class sheet codes with class-appropriate aspect ratios (`HG`, `GR`, `SMG`, and long guns). Both `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Art/Test-Arsenal.ps1` (`6/6`) and `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Art/Test-WeaponSourceSheets.ps1` (`6/6`) passed with exit `0`.

## 2027-01-02 Arsenal art direction

- Owner chose all-new artwork and requested the existing Arash rifle and Rahman shotgun as style references. Proposed marksman rifles as class ten in [the 100-model brief](ArtReview/Weapons/Arsenal/README.md).
- Two five-rifle concept sheets failed visual review for heavy outlines and simplified forms. ImageGen blocked both direct-reference revisions. All final artwork remains pending. No runtime changes.
- PowerShell runners pwsh -NoProfile -File Tests/Art/Test-Arsenal.ps1 and pwsh -NoProfile -File Tests/Art/Test-WeaponSourceSheets.ps1 passed 2/2 draft layouts and 6/6 archived sheets respectively, exit 0. Layout validation allows a 0.5% clear gap after checking the eight-row separation on the first draft.

## 2027-01-02 Shelter Mina radio animation

- KajShell uses Mina’s existing radio_01 artwork with an articulated mesh, planted boots, breathing, a 0.34 s lift, 0.82 s speaking hold and 0.48 s return. Repeat commands resume from the current arm position. The menu and gameplay timings are unchanged.
- Unity 2022.1.24f1 in isolated Logs/UvLiveCheck passed ./Logs/MinaCheck.ps1 EditMode E 'MinaPoseTests;ChapterAnimationTests' (12/12) and ./Logs/MinaCheck.ps1 PlayMode E 'MinaCapture;LivePostAndCommanderRespondToFourAttackers;FourthFloorCanReachTheFrontRow;NightCommandsTests' (13/13), exit 0 each. Reviewed five ShelterDefense poses in Logs/MinaCheck.png from the local capture test after correcting sleeve width and a jacket seam. No Android device run.

## 2027-01-02 Runner and Brute movement and attacks

- Articulated the existing sprites into a 16-frame Runner sprint and a 20-frame Brute walk with separate gameplay atlases. Distance per loop at scale 1 is 768/335 and 320/335 units respectively. Each 16-frame attack at 24 fps lands on pose 07 and settles into pose 16. Preserved combat tuning and spawn schedules.
- Unity 2022.1.24f1 in Logs/DuoCheck with committed wave tuning passed 13/13 Edit Mode and 11/11 Play Mode, exit 0. Play Mode includes two local ShelterDefense captures. Reviewed contact and recovery in Logs/Runner.gif and Logs/Brute.gif. No Android device run.

```powershell
./Logs/Duo.ps1 EditMode Art 'MeleeAnimationTests;EnemyRosterTests;ChapterAnimationTests'
./Logs/Duo.ps1 PlayMode Street 'StreetCapture;OnTheDamageTick;WalkerPresentationTests'
```

## 2027-01-02 UV activation

- One tap now fires immediately over the barricade. Dragging previews the beam and releasing on the street activates it. Cancellation costs nothing. Previously a tap only previewed the light. Combat values are unchanged.
- The concurrent wave warning commit 8f7d804 included the staged NightCommands and NightCommandsTests changes. Verified both files matched both test copies. Tests measure power spent, walker movement and HP lost with defender fire disabled.
- Unity 2022.1.24f1 PlayMode passed 5/5 with local 50-power tuning in Logs/BarricadeAppearancePlayMode-12fbbc (`-runTests -testPlatform PlayMode -testFilter "StreetLightSlows;SpotlightCombines;CancelSpotlight;UvLight"`) and 11/11 with committed 30-power tuning in Logs/UvLiveCheck (`-runTests -testPlatform PlayMode -testFilter "NightCommandsTests;UvLight"`). Both exited 0 with no skips. No physical Android run.

## 2027-01-02 Warn before combat

- The HUD follows the combat warning clock for two unscaled seconds on launch, automatic continuation and retry. The spawn schedule starts at zero after fade-out. Power, targeting and abilities wait. Existing immediate combat fixtures set the warning duration to zero. WaveAnnouncementTests exercises the default duration with a time-zero spawn.
- Unity 2022.1.24f1 in Logs/GaitCheck with committed tuning passed 64/70 initially. Adjusted the new assertions to observe LateUpdate and synced missing committed InfectedDog frames. The final rerun passed 13/13 including all six earlier failures, exit 0. Reviewed Logs/WaveAlertWarning.png and Logs/WaveAlertCombat.png. No Android device run.

```powershell
./Logs/Gait.ps1 PlayMode Warning 'AlertCapture;WaveAnnouncementTests;NightCommandsTests;FirstWaveCombatRestartTests;FirstWaveSceneTests;DesignPreviewSessionTests;DefenderPostTests;WeaponAudioSceneTests'
./Logs/Gait.ps1 PlayMode WarningFinal 'AlertCapture;WaveAnnouncementTests;NightCommandsTests;InfectedDogRunsAndBitesOnTheDamageTick'
```

## 2027-01-02 Opening cutscene Page 3 (Outbreak & Shock)

- Integrated the approved 3-panel RTL Opening Cutscene Page 3 (`CutscenePage3_OutbreakShock.png`, 1344x756 lossless PNG) and provisionally locked master mix (`CutscenePage3_Master.wav`, 24000 Hz mono, 18.9000s, 453,600 samples, -2.25 dBFS peak, SHA-256 `75a837eb...891e`) under `Assets/Features/Cutscenes/Pages/OpeningPage3/`.
- Added `ComicTimeline.OpeningPage3(duration)` with repeatable secondary-collapse camera shake synced to the master WAV peak at `10.92088s` (sample `262,101`, `_shakeStart = 10.20`, `_shakeRise = 0.72088`, amplitude `12`, 8 Hz), plus `PageBuilder.BuildPage3()` (`SpeechIn` helper shared with Page 2) generating four shaped Persian speech bubbles (`BystanderFlee`, `MinaShock`, `BystanderRun`, `MinaInstinct`) and saving `Assets/Features/Cutscenes/Scenes/OpeningCutscenePage3.unity` (GUID `8f724645f296fc141a0d850bd1ff9b11`).
- Registered `OpeningCutscenePage3.unity` in `ProjectSettings/EditorBuildSettings.asset` and updated `NewGameIntro.cs` to play `OpeningCutscenePage1 -> OpeningCutscenePage2 -> OpeningCutscenePage3 -> ShelterDefense` while skipping from any page jumps straight to `ShelterDefense`.
- Added `AssetTests.Page3KeepsTheFullPageMasterAndNonOverlappingShapedDialogue`, added `OpeningPage3SceneTests.ScenePlaysCollapseShakeAndFramesAllFourLinesThroughPullback`, and extended `MenuSceneTests` to traverse all 3 intro pages and skip from pages 1, 2, and 3.
- Verified zero duplicate GUIDs across `Assets/**/*.meta`. Unity `2022.1.24f1` isolated runner (`Logs/BarricadeAppearancePlayMode-12fbbc`, after syncing 252 newer repo files): **EditMode `84/84`** (`Survive.Cutscenes.Tests;Survive.Menus.EditMode.Tests;Survive.Menus.Logic.Tests`, exit `0`, zero skips) and **PlayMode `12/12`** (`OpeningPage3SceneTests;OpeningPage2SceneTests;OpeningSceneTests;MenuSceneTests`, exit `0`, zero skips). Visually reviewed all five rendered frames in `Logs/BarricadeAppearancePlayMode-12fbbc/Logs/CutscenePage3PlayMode/` (clean Persian shaping, tails, margins, zero face/crack overlap). Unrelated uncommitted changes in `Assets/Features/Enemies/Walker/Walker.asset` and `Assets/Features/Waves/Definitions/` were left untouched and excluded from commit. Physical Android playback remains unverified.

## 2027-01-02 Wave announcements

- KajDesk shows a two-second Persian warning below the status strip at each wave start. It uses WaveInNight, ignores taps, runs on unscaled time and resets during breaks and after combat. No changes to wave timing or campaign assets.
- The first captures showed an empty plate despite the correct text value. Reusing the Phase TMP label fixed rendering. Checked Logs/WaveAlert1280.png and Logs/WaveAlert1600.png at 720p. The regression checks text geometry, input passthrough, timeout, automatic wave two and defeat/retry on night two.
- Unity 2022.1.24f1 Play Mode in Logs/GaitCheck with committed tuning passed 17/17 including a local screenshot check, exit 0. Used the normal cache because the sandbox path exceeded Unity's limit. No Android device run.

```powershell
./Logs/Gait.ps1 PlayMode BannerFinal 'AlertCapture;WaveAnnouncementTests;NightCommandsTests;FirstWaveCombatRestartTests'
```

## 2027-01-02 Upright Walker impact across Kaj upgrades

- Reduced the additional forward lean from 29° to 11° in the 18-pose strike. The hand reaches (586, 217) in the source PNG at frame 05. KajPresentation stores the front edge X at hand height for each of the three slots per tier. An upgrade that reuses art inherits its contact points. The visual lunge eases toward that edge and back while the gameplay anchor stays fixed.
- Checked all 15 tier and slot combinations in Logs/WalkerTierContacts.png and the street capture in Logs/WalkerStrike.gif. The Play Mode regression uses its own Walker wave and compares the hand to the visible PNG edge on the damage tick. Unity 2022.1.24f1 in Logs/GaitCheck passed 13/13 Edit Mode and 15/15 Play Mode, exit 0. Both art checks passed. Used committed tuning. No Android device run.

```powershell
pwsh -NoProfile -File Tests/Art/Test-WalkerAttack.ps1
pwsh -NoProfile -File Tests/Art/Test-WalkerWalk.ps1
./Logs/Gait.ps1 EditMode Upright 'ChapterAnimationTests;BarricadeTierTests;EnemyRosterTests;SpawnScheduleTests'
./Logs/Gait.ps1 PlayMode Upright 'WalkerTierCapture;WalkerHandsMeetEachKajBarricadeOnTheDamageTickWithoutMovingTheAttackSlots;BarricadeTiersKeepStreetScaleCableAndWalkerClearance;WalkerWindsUpAndHitsOnTheDamageTickForConsecutiveStrikes;SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat;WalkerPresentationTests;FirstWaveCombatRestartTests;TenWalkersShareThreeAnchorsAndEachDamageTheBarricade;WalkerStrikeCapture'
```

## 2027-01-02 Infected Dog gallop and bite

- Articulated the existing InfectedDog sprite into a 16-frame gallop and 16-frame bite. The gallop covers 512 px at 335 PPU per cycle and follows distance travelled. The bite plays at 24 fps with maximum reach on frame 06, the barricade damage tick. Extended the bite by 48 source pixels after seeing a gap at the first barricade slot. The last pose doubles as rest and the procedural death sprite.
- EnemyDefinition supports an optional animation set. Wave groups snapshot it alongside the model. The Walker keeps its prefab animation and single-sprite enemies keep procedural movement. No changes to campaign, speed or damage.
- Unity 2022.1.24f1 in Logs/DogCheck passed 12/12 Edit Mode and 9/9 Play Mode including a local capture, both exit 0. Used committed tuning and an isolated dog wave in ShelterDefense. The sandbox denied a package cache rename, so verification used the regular Unity cache. No Android device run.

```powershell
pwsh -NoProfile -File Tests/Art/Test-InfectedDog.ps1
./Logs/Dog.ps1 EditMode Final 'ChapterAnimationTests;EnemyRosterTests;SpawnScheduleTests'
./Logs/Dog.ps1 PlayMode Final 'DogStreetCapture;InfectedDogRunsAndBitesOnTheDamageTick;WalkerPresentationTests;MixedGroupsFreezeHealthSpeedAndCountAtStart;WalkerWindsUpAndHitsOnTheDamageTickForConsecutiveStrikes;SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat'
```

## 2027-01-02 Walker strike

- Rebuilt the strike as 18 poses at 24 fps. Corrected the near sleeve and forearm deformation, kept both boots planted and aligned the hand with the first barricade slot. The final approach and cooldown preview the wind-up. The fifth pose marks contact on the existing damage tick, followed by recovery. The farthest slot can show a small gap. Reviewed Logs/WalkerStrike.gif and Logs/ImpactFinal.png.
- Unity 2022.1.24f1 in Logs/GaitCheck passed 10/10 Edit Mode and 29/29 Play Mode, exit 0. The first Play Mode run passed 27/29. Two PlayerPrefs failures resolved with normal Editor preference access. The scene test verified two consecutive hits on frame 05. Used committed tuning. No Android device run.

```powershell
pwsh -NoProfile -File Tests/Art/Test-WalkerAttack.ps1
pwsh -NoProfile -File Tests/Art/Test-WalkerWalk.ps1
./Logs/Gait.ps1 EditMode Strike 'ChapterAnimationTests;EnemyRosterTests;SpawnScheduleTests'
./Logs/Gait.ps1 PlayMode StrikeFinal 'WalkerStrikeCapture;WalkerWindsUpAndHitsOnTheDamageTickForConsecutiveStrikes;SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat;WalkerPresentationTests;FirstWaveCombatRestartTests;TenWalkersShareThreeAnchorsAndEachDamageTheBarricade;MixedGroupsFreezeHealthSpeedAndCountAtStart;DefenderPostTests'
```

## 2027-01-02 Walker gait

- Rebuilt the plaid Walker walk from the original artwork with 24 poses, alternating steps, rolling soles and a 360 px stride. The 335 PPU frames use the existing 16 px ground pivot. A full loop covers 1.0746269 units at scale 1 and 0.967 units in both shelter scenes. Movement advances the gait by horizontal walking distance. Queue pauses hold the pose and knockback adds no steps.
- Unity 2022.1.24f1 in Logs/GaitCheck passed 10/10 Edit Mode and 12/12 Play Mode, exit 0. Reviewed the 1600 × 720 street capture in Logs/WalkerStreet.gif. Ran with committed wave and Walker tuning. The initial isolated package import hit EPERM and succeeded with the regular Unity cache. No Android device run.

```powershell
pwsh -NoProfile -File Tests/Art/Test-WalkerWalk.ps1
./Logs/Gait.ps1 EditMode Walk 'ChapterAnimationTests;EnemyRosterTests;SpawnScheduleTests'
./Logs/Gait.ps1 PlayMode Walk 'WalkerStreetCapture;MixedGroupsFreezeHealthSpeedAndCountAtStart;SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat;WalkerPresentationTests;FirstWaveCombatRestartTests;TenWalkersShareThreeAnchorsAndEachDamageTheBarricade'
```

## 2027-01-02 Rahman's pump-action shotgun

- Rahman completes the 0.68-second pump cycle after every shot before he can fire again. His cooldown runs during the stroke. The sixth shot now plays the pump sound at 0.38 seconds and the shell sounds follow the stroke during the 2.4-second reload. The default interval is 1.2 seconds.
- The new ShelterDefense regression forces a 0.2-second interval and verifies all six strokes, audio cues and the first shot after reloading. The unstaffed post test now stops combat before unloading its scene after reproducing the damage-number exception on HEAD.
- Unity 2022.1.24f1 in Logs/RosterCheck passed 21/21 Play Mode and 18/18 Edit Mode, both exit 0. Concurrent Walker and wave edits excluded. No Android device run.

```powershell
./Logs/RosterTest.ps1 PlayMode Pump 'WeaponAudioSceneTests;DefenderPostTests;RahmanMotionTests'
./Logs/RosterTest.ps1 EditMode Pump 'RahmanMotionTests;WeaponProfileTests;WeaponPresentationTests;HeroWeaponStatsTests'
```

## 2027-01-02 Kaj backdrop import warnings

- Replaced the obsolete texture importer property in KajBuilder and ShelterBackdropTests with spritePixelsPerUnit. Day and night backdrops use 75 pixels per unit.
- Unity 2022.1.24f1 in Logs/RosterCheck passed 5/5 Edit Mode tests with exit 0 and no CS0618 warnings. Ran `./Logs/RosterTest.ps1 EditMode BackdropPpu ShelterBackdropTests`.

## 2027-01-02 First zombie sheet in Game Planner

- Imported nine sprites from ZombieSheet01 only. Survive → Game Planner → Zombies and Waves now show all ten choices. Walker retains its animation. Each other model uses procedural motion, melee strikes and death. Combat snapshots the sprite per spawn group. No wave changes or special abilities.
- Preserved Runner, Brute and Spitter tuning. New editable defaults use Brute for Armored, Runner for Infected Dog, Spitter for Screamer, Crawler and Exploder, and EnemyDefinition defaults for Variant. Reviewed Logs/roster1.png.
- Unity 2022.1.24f1 isolated Logs/RosterCheck passed 27/27 Edit Mode and 10/10 Play Mode, exit 0. Included panel selection, dropdown, mixed spawns and Walker combat. No Android device run. Excluded local Walker and Wave001 tuning. Commands from repo root follow.

```powershell
./Tests/Art/Test-ZombieRoster.ps1 # 9/9
./Logs/RosterTest.ps1 EditMode Sheet1 'Survive.Editor.Planner.Tests;SpawnScheduleTests;ChapterAnimationTests'
./Logs/RosterTest.ps1 PlayMode Sheet1 'MixedGroupsFreezeHealthSpeedAndCountAtStart;SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat;WalkerPresentationTests;FirstWaveCombatRestartTests'
```

## 2027-01-02 Linked Kaj barricade upgrades

- Both Kaj scenes follow BarricadeTier01 through 05. Purchases cost 100, 150, 200 and 250 coins and each adds 25 max HP. Existing wire saves resume at level 2. A missing Next link leaves the button visible and disabled. [Adding a level](Docs/Design/Kaj-Preview.md#what-to-edit) needs no code. KajPresentation maps nodes to optional replacement sprites and cable anchors.
- Unity 2022.1.24f1 isolated Logs/KajChain passed `./Logs/KajChain.ps1 EditMode B` (363/363) and `./Logs/KajChain.ps1 PlayMode B 'DesignPreviewUITests;BarricadeChain_;BarbedWire_FromLegacySave;BarricadeTiersKeepStreetScaleCableAndWalkerClearance;CampaignValidationSceneTests;ShelterMigrationSceneTests;RoomLifecycleSceneTests;MenuSceneTests'` (26/26), both exit 0. Covered purchases, save continuity, terminal button, cable clearance, cycles, missing art, ten levels and extension to eleven. Reran with Editor preferences available after a sandbox Visual Studio path error in PlannerWindowTests. Concurrent enemy and wave changes excluded. Android device untested.

## 2027-01-02 UV radius and cooldown

- Game Planner → UV Light now stores beam radius (2.2 world units) and cooldown (10 seconds from activation) in Campaign.asset alongside per-zombie DPS, slow, duration and power. Both scenes use the campaign for aiming, active range and the cooldown display. The range test confirms 12 DPS for 0.5 seconds removes 6 HP inside a 1.25-unit radius and none at 1.5 units, then allows reactivation after cooldown.
- Unity 2022.1.24f1 in Logs/PlannerCheck passed `./Logs/UvTest.ps1 EditMode Radius` (354/354), `./Logs/UvTest.ps1 PlayMode Radius` (19/19) and `./Logs/CrowdCheck.ps1 PlayMode RadiusMerged` (4/4 after 94a3864, including floating damage), all exit 0. Filters in the corresponding crowd logs. Reviewed Survive → Game Planner via UvCheck.Run and UvReview4.png. Walker and Wave001 tuning excluded. No physical Android run.

## 2027-01-02 Floating damage and combat display settings

- Main menu → تنظیمات → بازی independently saves zombie health bars and damage numbers on this device. Both default on and combat reads them at night start. The pass-through option stays hidden.
- Weapon hits display actual HP lost, including lethal hits. Nearby shots fan out, rise and fade over 0.68 seconds of game time. UV ticks combine per zombie for 0.34 seconds. Reuses up to 12 world-space TextMeshPro labels with the existing font.
- Unity 2022.1.24f1 isolated runner `./Logs/Step2.ps1 PlayMode 'AudioSettingsViewTests;AudioControlsFitLandscapeScreens;NightCommandsTests;TenWalkersShareThreeAnchorsAndEachDamageTheBarricade;FirstWaveCombatRestartTests;SpotlightDamage'` passed 21/21 (hitsFinal, exit 0). Reviewed burst and barricade captures in Logs/DamageNumbers and Game settings at 960, 1280 and 1600 × 720. No Android device run. Excluded concurrent planner, scene and tuning edits.

## 2027-01-01 Removed zombie pass-through from Settings

- Restored the pre-toggle menu and builder. Combat still defaults to pass-through on and honors existing saved preferences. To bring back the option, reapply the menu-only changes from `git diff ca5726c 795e60a -- Assets/Features/Menus` and replace the absence test with the toggle tests from `795e60a`.
- Unity 2022.1.24f1 in Logs/PassCheck passed `./Logs/PassCheck.ps1 PlayMode Hide` with the filter in crowdHide-PlayMode.log (16/16) and `./Logs/PassCheck.ps1 EditMode Hide` (354/354), both exit 0. Checked menu absence, mute, audio layout, queueing and ten attackers. No Android device run. Local Walker and Wave001 tuning excluded.

## 2027-01-01 UV Light gameplay and tuning

- Survive → Game Planner → UV Light edits the shared campaign for all nights. Defaults are 10 HP per second per exposed zombie, 65% movement reduction, 4 seconds and 30 power per activation. The existing beam radius and cooldown stay in the scenes. Damage accumulates fractional HP per zombie, includes stationary attackers and uses normal kill rewards.
- Unity 2022.1.24f1 in Logs/PlannerCheck passed `./Logs/UvTest.ps1 EditMode UVEditor` (354/354). `./Logs/CrowdCheck.ps1 PlayMode UV` passed 112/116 with four PlayerPrefs failures. All four passed outside the sandbox with `./Logs/UvTest.ps1 PlayMode UVPrefs`. After integrating 795e60a, `./Logs/CrowdCheck.ps1 PlayMode UVMerged` passed 17/17 including UV activation, damage, rewards, night commands and pass-through tests. Successful runs exited 0. Filters are in the corresponding crowd logs. Checked the menu via UvCheck.Run and UvReview4.png. No physical Android run. Walker and Wave001 tuning excluded.

## 2027-01-01 Zombie pass-through setting

- Main menu → تنظیمات → بازی → عبور زامبی‌ها از یکدیگر defaults on. PlayerPrefs saves the choice on the device. Combat reads it at night start and keeps it through the waves. Off keeps faster zombies behind the previous walker, reserves the three barricade positions and advances the queue after a kill.
- Updated the menu builder and MainMenuView prefab. Unity 2022.1.24f1 isolated Logs/PassCheck ran `./Logs/PassCheck.ps1 EditMode D` (352/352) and `./Logs/PassCheck.ps1 PlayMode C` with the filter in crowdC-PlayMode.log (22/22), both exit 0. Covered preferences, both combat modes, promotion and menu layout at 960, 1280 and 1600 × 720. No device run. Excluded concurrent UV and tuning edits.

## 2027-01-01 Shared barricade attacks

- Zombies can overtake one another. Each spawn heads straight to one of three shared positions and attacks independently on arrival. Deaths leave survivors in place. Removed BarricadeQueue and both scenes' queue spacing. Overlapping zombies keep separate health bars stacked above their position.
- Unity 2022.1.24f1 in Logs/PlannerCheck passed `./Logs/CrowdCheck.ps1 EditMode 2` (352/352) and `./Logs/CrowdCheck.ps1 PlayMode 2` with the filter recorded in crowd2-PlayMode.log (13/13), both exit 0. ShelterDefense verified ten attackers dealing 40 first-round damage, separated meters, knockback, overtaking, targeting, victory and retry. Local Walker and Wave001 edits excluded. No physical Android run.

## 2027-01-01 Zombie health bars

- FirstWaveCombat attaches a slim red meter above each live zombie using the existing ShelterBlockoutSquare sprite. It scales to spawn HP, briefly shows lost health in amber and disappears on lethal damage. The position matches the shared Walker art.
- Unity 2022.1.24f1 isolated runner `./Logs/Step2.ps1 PlayMode 'WalkerHealthUsesSpawnHealthAndHidesOnTheLethalShot;FirstWaveCombatRestartTests;MixedGroupsFreezeHealthSpeedAndCountAtStart;SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat;ClearAndBlockedShotsUseTheSameImpactAsCombat'` passed 8/8 (healthFinal, exit 0). Reviewed seven zombies approaching and attacking at 1280×720 and 1600×720 in Logs/HealthBars. Shortened bars to keep them distinct. No physical Android run. Local Walker and Wave001 edits excluded.

## 2027-01-01 Multi-wave nights and spawn timeline

- Game Planner → Waves now groups ordered wave tabs under nights. Add or duplicate waves within the selected night. New nights start with one wave. Test Wave isolates a wave and Test night plays the full sequence with temporary progress. The saved progress number and shelter unlock thresholds now refer to nights. Existing content remains two single-wave nights.
- Select a timeline block to edit enemy, count, start, interval and optional health and speed. Zero in either stat inherits the type default. Runner (25 HP, 4.5 u/s), Brute (150, 1.2) and Spitter (55, 1.8) are editable stat presets sharing Walker presentation and melee attacks. Reviewed the requested 17-enemy example in Logs/NightTimeline.png without changing live spawns.
- Waves continue after three seconds when all enemies are dead. Barricade damage, generator, abilities and posts carry through. Kill rewards persist. Clear bonus, unlocks and management follow the last wave. Retry starts the night again.
- Unity 2022.1.24f1 isolated Logs/PlannerCheck -batchmode -runTests -testPlatform EditMode passed 349/349. PlayMode passed 108/109 before correcting the intermission test's ability cost to fit its starting charge. Focused PlayMode rerun passed 4/4 including the corrected test. Unity menu → Test night reached Wave 2 automatically and restored Edit Mode (nightUI2.log, exit 0). Rechecked against fb492f4 with Unity -runTests in Logs/PlannerCheck. All 352 Edit Mode tests and 8 focused Play Mode tests passed (nightMerged, exit 0). Local Walker and Wave001 edits are excluded. No physical device run.

## 2027-01-01 Weapon audio, burst sync and Row-6 shotgun muzzle fire

- Imported 12 mastered mono weapon SFX WAVs under `Assets/Features/Weapons/AssaultRifle/Audio/` (`arash_ak_shot_01`, `arash_ak_shot_02_burst3`, `arash_ak_shot_03`, `arash_ak_shot_tail`, `arash_ak_mag_click`, `arash_ak_bolt_rack`) and `Assets/Features/Weapons/PumpShotgun/Audio/` (`rahman_shotgun_fire_01..02`, `rahman_shotgun_pump_01..02`, `rahman_shotgun_shell_load_01..02`) configured as mono `DecompressOnLoad` PCM with `m_Normalize: 0` to preserve mastered relative foley headroom.
- Sliced three `192x112` `360 PPU` Row-6 shotgun muzzle-fire sprites (`BrightFlash.png`, `Ember.png`, `Smoke.png`, bore-left pivot `(0.0625, 0.5)`, transparent borders) into `Assets/Features/Weapons/PumpShotgun/MuzzleFire/`.
- Added `WeaponPresentation` and extended `ShelterPresentationCatalog` (`KajPresentation.asset`) with `Menu.mixer`'s `"SFX"` `AudioMixerGroup` plus weapon presentations for `ak-service` and `pump-classic` while keeping `WeaponDefinition`, `HeroDefinition`, and `MainMenu.unity` pure-data isolated.
- Updated `DefenderPost` and `FirstWaveCombat` to create per-post 2D fire and foley `AudioSource`s routed to `Menu.mixer` `"SFX"`, play `arash_ak_shot_02_burst3` once across 3-round bursts synced to `0 / 83 / 166 ms` visual flash pulses, switch automatically to single-shot finishers (`arash_ak_shot_01/03`) on low-HP lethal hits, trigger `rahman_shotgun_pump_01/02` at `+0.38s` synced with `RahmanRig.PumpStart`, play reload start/finish cues on magazine depletion, carry weapon flash/audio across mid-wave stairwell swaps, and cancel unfired burst or scheduled foley on stairwell entry.
- Added `WeaponPresentationTests` (EditMode) and `WeaponAudioSceneTests` (PlayMode). Verified zero duplicate GUIDs across `Assets/**/*.meta`. Unity `2022.1.24f1` isolated runner (`Logs/BarricadeAppearancePlayMode-12fbbc`, stage `weaponAudioFinal`): **EditMode `341/341`** (exit `0`, `phase15-weaponAudioFinal-EditMode.xml`) and **PlayMode `109/109`** (exit `0`, `phase15-weaponAudioFinal-PlayMode.xml`) — **`450/450` total, zero skips**. Concurrent `GamePlanner` / enemy-variant edits were left untouched and excluded from commit. Physical Android device audio latency remains unverified.

## 2027-01-01 Game Planner

- Open Survive → Game Planner in Unity. The Editor-only UI Toolkit window edits draft copies, supports undo, save, revert and validation, and detects external edits before saving. Zombies have independent names, HP and speeds. All variants currently share the Walker presentation. The ETA assumes a clear 7.26-unit route.
- Wave order in Assets/Features/Waves/Definitions/Campaign.asset determines campaign numbers. Both shelter scenes use it. Groups use absolute spawn times in seconds, count and interval. Zero interval spawns together. Ties follow row order. Combat freezes the schedule at launch. Preserved 40 HP, 2.3 units/s, 5 then 6 Walkers at 1.4 s, repeating the last authored wave. Single-group scene fixture overrides are Editor-only.
- Test Wave enters ShelterDefense with temporary progress, 125 coins, the starter roster and normal night controls. Verified Survive → Game Planner → Waves → Wave 02 → Test Wave → Stop in an isolated Unity session (exit 0). Reviewed captures Logs/GamePlanner-Zombies.png and Logs/GamePlanner-Waves.png. No physical Android run.
- Unity 2022.1.24f1 staged export under Logs/PlannerCheck passed -batchmode -runTests -testPlatform EditMode (338/338) and PlayMode (106/106), both exit 0. With concurrent weapon work, ./Logs/Step2.ps1 EditMode passed 341/341. ./Logs/Step2.ps1 PlayMode passed 107/109, then the shotgun audio and home plume checks passed 2/2 on focused rerun without changes. Weapon and audio edits excluded from this commit.

## 2027-01-01 Rahman collar, sleeve and firing expression

- Raised the head 38 atlas pixels and moved it 5 pixels forward. Shaded sleeve folds now fill the vest opening. The grip, shotgun and IK targets are unchanged. A matching head sprite narrows the eyes and firms the mouth during aim and recoil. Idle restores the original expression.
- Reviewed Unity poses and expression comparison in Logs/NeckReview. Unity 2022.1.24f1 passed ./Logs/Step2.ps1 EditMode 321/321 including neck coverage, sleeve texture and expression registration and recovery. The neck and sleeve pass also cleared 14/14 via ./Logs/Step2.ps1 PlayMode "DefenderPostTests;Floor2Defender_SeparateActionsRestoreThePostAndBothDefendersFireInWaveTwo". No physical device run.

## 2027-01-01 Pure-data hero and weapon stat architecture

- Added immutable pure-C# `WeaponProfile` and `WeaponAttack` under `Survive.Domain` (`noEngineReferences: true`): deterministic burst cadence (`IntraBurstInterval` vs post-burst `FireInterval`), 1-tap finisher cancellation with proportional early-burst cooldown recovery, linear range falloff (`DamageMultiplier` / `EffectiveDamage`, clamped `>= 1`), magazine/reload support (`0` = continuous fire fallback, optional `reloadMultiplier` hook for future passives), and a `1e-6` cooldown snap to eliminate IEEE-754 float-to-double drift.
- Extended `TacticalDefender` with per-defender `TransitSecondsPerFloor` (`>= 1.15s` invariant preserving `DefenderPost.AdvanceTransit`'s `1.10s` stairwell swap window) and `WeaponAttack`, while retaining legacy constructors. Extended `HeroRules` with optional pure-data hero/weapon stat fields.
- Added pure-data `WeaponDefinition` (`Survive.Shelter`, zero visual/audio references to preserve `MainMenu.unity` RAM isolation), annotated all serialized fields on `HeroDefinition` and `WeaponDefinition` with `[Header]`/`[Tooltip]` metadata for a future centralized `Survive -> Balance Panel` `EditorWindow`, and exposed `ShelterDefinition.Heroes` / `FindHero`.
- Created `Assets/Features/Weapons/AssaultRifle/AssaultRifle_AK.asset` (`10x3` burst, `0.083s` intra, `1.40s` post-burst, `30/1.80s` mag/reload, `6.75u/6.75u/1.00`, `48 deg / 1.25x` steep penalty; `19.2` raw / `17.2` sustained DPS) and `Assets/Features/Weapons/PumpShotgun/PumpShotgun_Classic.asset` (`36x1`, `1.20s`, `6/2.40s`, `4.40u/6.35u/0.30`, `0.45u` knockback, `48 deg / 1.30x`; `30.0` raw / `22.5` sustained close DPS, dropping sharply to `18 dmg` at F4 `5.82u` and `11 dmg` at `6.35u`). Initialized `Mina.asset` (`80` endurance, `1.50s`, no weapon), `Starter.asset` (`100` endurance, `1.45s`, `AssaultRifle_AK`), and `Defender02.asset` (`75` endurance, `2.00s`, `PumpShotgun_Classic`) while preserving all existing `.meta` GUIDs and Save v2 IDs (`mina`, `starter`, `defender-02`).
- Wired `FirstWaveCombat`, `DefenderPost`, and `ZombieMovement.ApplyKnockback(distance, maxX)` (clamped `<= _spawnX`, clearing `HasArrived`) to use each assigned hero's `WeaponProfile` and `TransitSecondsPerFloor`, with backward-compatible fallback overrides when scene test fixtures modify `_defenderRange`/`_defenderAttackInterval`/`_defenderDamage` after `Awake()`.
- Added `WeaponProfileTests` (EditMode), `HeroWeaponStatsTests` (EditMode, validating authored invariants and pure-data `MainMenu` isolation), and `DefenderPostTests.ShotgunKnockbackPushesAttackerBackDelaysStrikeAndClampsToSpawnX` (PlayMode); updated `AssignedDefender_RestoresCorrectPostAfterReload` (`46 HP`), `AllFourPostsCanFireAtTheBarricadeDuringOneWave` (`66 HP`), and `BarricadeTiersKeepStreetScaleCableAndWalkerClearance` (`40 HP` through opening burst).
- Verified zero duplicate GUIDs across `Assets/**/*.meta`. Unity `2022.1.24f1` isolated runner (`Logs/BarricadeAppearancePlayMode-12fbbc`, stage `heroWeaponStats4`, direct `-batchmode -runTests` equivalent to `Logs/Step2.ps1`): **EditMode `329/329`** (exit `0`, `phase15-heroWeaponStats4-EditMode.xml`) and **PlayMode `104/104`** (exit `0`, `phase15-heroWeaponStats4-PlayMode.xml`) — **`433/433` total, zero skips**. Concurrent uncommitted edits under `Assets/Features/Heroes/Rahman/` were left untouched and excluded from commit. Physical Android device performance remains unverified.

## 2027-01-01 Rahman grip correction

- Replaced the open palm and bent trigger hand with separate hand sprites extracted from the approved firing reference. Refitted the wrists, elbow, forearms and shotgun sockets. Each model now controls the position and rotation of both hands through its sockets. A skin with matching geometry can keep those sockets. Other models need placement within arm reach.
- Added painted finger contact, wrist bend, edge and alternate socket pose regression checks. Cleared one white pixel at 1/255 alpha flagged on the first run. Reviewed enlarged idle, aim, recoil and pump poses and the upstairs scene in Logs/GripReview. Unity 2022.1.24f1 passed ./Logs/Step2.ps1 EditMode 319/319 and ./Logs/Step2.ps1 PlayMode "DefenderPostTests;Floor2Defender_SeparateActionsRestoreThePostAndBothDefendersFireInWaveTwo" 14/14, exit 0 without skips. Alternate geometry was simulated by moving and rotating the sockets. No second gun model or physical device was tested.

## 2027-01-01 Landscape-only launch

- Fixed Unity's default orientation to Landscape Left and disabled both portrait options. The game requests landscape before the splash and keeps the same side throughout play, independent of the phone's auto-rotate preference.
- Unity 2022.1.24f1 passed 2/2 startup tests via `./Logs/Step2.ps1 EditMode StartupSplashTests` (exit 0). Isolated Android Gradle export passed (exit 0). UnityPlayerActivity declares `android:screenOrientation="landscape"`. No physical device launch.

## 2027-01-01 Uncle Rahman and pump shotgun

- Kaj now uses Rahman for defender-02 (shotgun). Synthetic recruits retain Hero02. The owner-supplied 15-part body and two-part wooden shotgun use separate atlases. Rebuild both prefabs from Tools/Survive/Rahman/Rebuild Rig Prefab. BuildWithShotgun accepts a compatible nested weapon with its own slide, sockets and muzzle. Arash and Rahman share the existing two-bone solver.
- Rahman carries at −26.5°, breathes over four seconds and rocks back 3.4° with 32 mm recoil while holding bore pitch. PlayShot schedules a visual 45 mm stroke at +0.38 s (140 ms back, 160 ms forward). PlayPump overrides it. Returning to idle lets the action finish. ResetPose and disable cancel it. The owner deferred WAVs, firing rates and weapon-specific muzzle effects.
- Unity 2022.1.24f1 passed ./Logs/Step2.ps1 EditMode 317/317 and ./Logs/Step2.ps1 PlayMode 103/103, both exit 0 without skips. Updated the obsolete catalog expectation and moved the upstairs test target 1.6 m farther to distinguish aim from idle without relaxing either angle check. PlayMode needed Unity preferences access. A transient HUD charge mismatch also cleared on rerun. Reviewed dark-background rig captures and the upstairs shot in Logs/RahmanReview. No physical device run.

## 2026-12-31 UV lens alignment and aiming preview

- Aligned KajShell's UV origin to the painted lens and reduced the halo. Each shell now supplies its lens diameter. Aiming renders the same feathered cone as activation at 48% opacity, editable in KajTheme. The bracket stays on the street. Power, radius and slowdown are unchanged.
- Unity 2022.1.24f1 passed 19/19 PlayMode tests (exit 0) via `./Logs/Step2.ps1 PlayMode "RoomLifecycleSceneTests;NightCommandsTests;DesignPreviewUITests"`. Checked near and far placement, lens alignment, activation and cancellation. Reviewed 16:9 and 20:9 captures in Logs/BeamFix. No physical device run.

## 2026-12-31 UV projector

- The Night spotlight now reads نور فرابنفش. KajTheme controls its dedicated icon, label, violet aiming accent and beam color. NightOverlay adds a soft lens glow while aiming or active and shades the existing cone and street footprint. The glow mesh is built once and shares the overlay material. The repair icon stays on the original atlas. Targeting, slowdown, radius, cost and timing are unchanged.
- Unity 2022.1.24f1 passed 19/19 PlayMode checks (exit 0) via `./Logs/Step2.ps1 PlayMode "RoomLifecycleSceneTests;NightCommandsTests;DesignPreviewUITests"`. Checked violet beam, lens visibility, cancellation, icon bindings, power and slowdown. Reviewed captures in Logs/UvProjector at 16:9 and 20:9. No physical device run.

## 2026-12-31 Night action controls

- Emergency repair and spotlight now use illustrated metal frames, separate readiness colors, inset cooldown tracks and a shared two-icon transparent atlas capped at 512 px on import. KajTheme owns the texture and crops. Targeting highlights the spotlight in gold and gives Cancel a matching frame. Preserved button bounds, costs, cooldowns and tap/drag behavior.
- Unity 2022.1.24f1 passed 19/19 PlayMode checks (exit 0) via `./Logs/Step2.ps1 PlayMode "RoomLifecycleSceneTests;NightCommandsTests;DesignPreviewUITests"`. Checked artwork bindings, text separation, aiming, cancellation, cooldowns and power use. Reviewed 1280 × 720 and 1600 × 720 captures in Logs/NightButtons. No physical device run.

## 2026-12-31 Day and Night top HUD

- KajDesk.prefab groups the wallet, wave and shelter name on illustrated metal plates at the existing HUD height. DayBanner supports a two-sided fade for the Tehran skyline crop in KajTheme. Combat replaces the panorama with wider power and barricade meters on dark tracks. Reused the existing atlases. No camera, economy or combat changes.
- Unity 2022.1.24f1 via Logs/Step2.ps1 passed DayBannerTests (2/2 EditMode) and RoomLifecycleSceneTests plus DesignPreviewUITests (12/12 PlayMode). Live-scene checks cover text overlap, meter visibility, filled sprites and values at 1280 × 720 and 1600 × 720. Reviewed Day and Night captures in Logs/TopHud, including partial power. No physical device run.

## 2026-12-31 Roster-independent management banners

- Keep banners generic so deaths and roster changes never invalidate their artwork. Heroes now shows anonymous ID cards and a field radio. Defenses and balcony views retain the rifle and sandbags. KajTheme exposes the team texture and crop. KajDesk restores both atlas and crop when leaving Heroes.
- Unity 2022.1.24f1 passed 2/2 EditMode DayBannerTests and 12/12 PlayMode RoomLifecycleSceneTests and DesignPreviewUITests via Logs/Step2.ps1. Reviewed the Heroes panel at 1280 × 720 and 1600 × 720 and the switch to Defenses in Logs/TeamBanner. No Android device run.

## 2026-12-31 Shared defender firing pose

- Reproduced a 19.2° mismatch on the second floor when the target died during BrightFlash. DefenderPost now holds the firing angle for the existing flash, ember and smoke duration across all defenders. Recoil continues. A new shot can override the hold. Movement and restart still clear effects. When combat ends, the final effect finishes before the rifle returns to idle. Target choice, hit resolution, damage and cooldowns are unchanged.
- DefenderPostTests checks Arash on floor 4 and Rahman on floor 2 between kills and at victory, including idle recovery. The simultaneous four-post test also checks the fallback recruits. Final-shot captures are in `Logs/ShotPose`. Reviewed both 1280 × 720 upper-floor captures. No physical device run.
- Updated FirstWaveSceneTests to assert tracking and retargeting on effect expiry. Unity 2022.1.24f1 passed 46/46 targeted tests (exit 0) via `./Logs/Step2.ps1 PlayMode "DefenderPostTests;FirstWaveCombatRestartTests;StarterRifle;Hero02PresentationTests;ArashPlaybackTests;NightCommandsTests;FirstWaveSceneTests"`.

## 2026-12-30 Tehran Day/Night Option-1 backdrop & flush-left Night framing

- Integrated the owner-approved Option-1 (`Pure 0° 2D Cutaway Cross-Section`) Tehran dead-end alley master plates (`tehran_kaj_bg_day_v3_final.png` and `tehran_kaj_bg_night_v3_final.png`, `1344×756`, `PPU = 75`, custom pivot `(0, 110/756)`, `!mipmapEnabled`, `!isReadable`) into `Assets/Features/Shelter/Kaj/Art/`. Source SHA-256 hashes matched byte-for-byte (`E8D2C959…D8B173A` Day, `F2776114…74A3C7` Night).
- Added [ShelterBackdrop.cs](Assets/Features/Shelter/ShelterBackdrop.cs) on `KajShell.prefab` (`DayBackdrop` at sorting `-10`, `NightBackdrop` at sorting `-9`), wired through `ShelterShellView.Backdrop`, with `0.35s` unscaled Day↔Night crossfade driven from `KajDesk.Refresh()` (`Framing.SetNight(Fighting)`) and automatic aspect-safe viewport fitting anchored at `y = -3.55`. Added [KajBuilder.InstallBackdrop](Assets/Features/Menus/Editor/KajBuilder.cs) and disabled legacy blockout street placeholders in both `ShelterDefense.unity` and `KajDesign.unity` without deleting references.
- Updated `KajFraming` Wide (Night/Preview) framing to flush-left `x = 0` (`gutter = 0f`), keeping Day centered beside the right-hand Persian drawer. `MainMenu.unity` retains zero dependencies on gameplay backdrop sprites.
- Updated `ShelterBlockoutSceneTests` (expecting the 12 Kaj art PNGs and skipping cutout-alpha assertion for opaque `tehran_kaj_bg_*` plates) and `DesignPreviewFramingTests` (verifying flush-left Wide `x = 0`, Day start, and full viewport coverage). Added [ShelterBackdropTests.cs](Assets/Features/Shelter/Editor/ShelterBackdropTests.cs) verifying import settings, menu isolation, prefab wiring, crossfade, and `16:9`/`20:9` coverage.
- Unity `2022.1.24f1` isolated runner (`Logs/BarricadeAppearancePlayMode-12fbbc`): `KajBuilder.InstallBackdrop` exited `0`; full **EditMode** (`phase15-tehranBgFinal-EditMode.xml`) passed **306/306** (exit `0`, zero skips); full **PlayMode** (`phase15-tehranBg-PlayMode.xml`) passed **100/100** (exit `0`, zero skips) — **406/406 total**.
- Reviewed live captures in `Logs/TehranBg/`: `LiveDay-1280/1600.png`, `Spotlight-1280/1600.png`, `Barricade-1280.png`, and `Floor4-1600.png`. Confirmed flush-left `x = 0` Night shelter anchor, flat `0°` asphalt-slab edge aligned with `empty_shell_v3`, zero gaps on `16:9`/`20:9`, no legacy street placeholders, clear Spotlight cone over Walkers, and clean Barricade Tier-1 spacing. Polish notes for later: on `20:9` (`Spotlight-1600.png`) the very tip of Milad Tower touches the top HUD bar, and the two Night ability buttons can move down into the dark bottom cross-section band. Physical Android touch/memory/performance remain unverified.

## 2026-12-30 Illustrated daytime management panel

- Redesigned the shared right-hand drawer in KajDesk.prefab. Three original panoramic illustrations distinguish clearing, construction and defense. Nine illustrated icons, roster portraits, beveled buttons, gold action states and Mina’s framed radio guidance replace the flat controls. The blocked balcony now shows the cost of clearing its obstruction and the unlock wave when applicable. Selecting the obstruction remains free.
- The new [art and theme settings](Docs/Design/Kaj-Preview.md#what-to-edit) map blueprint and hero definitions to artwork in KajTheme. Existing definitions, rules, save v2, assembly dependencies and the night HUD are unchanged. The new artwork lives in DayBanners.png, DayIcons.png and DayRoster.png. Two atlases import at 1024 square and the banner atlas at 1536 × 1024. The textures are non-readable at runtime.
- The isolated Unity run renders the room, construction, blocked balcony, open balcony, replacement, roster and gate states at 1280 × 720 and 1600 × 720 under `Logs/DaySkin`. Verified reference integrity against the runner and checked new GUIDs for duplicates. Physical Android performance and touch remain unverified.
- Unity 2022.1.24f1 verification with `$env:SURVIVE_STAGE = "dayArt"`, `$env:SURVIVE_CAPTURE_PATH = "$PWD/Logs/DaySkin"`, `./Logs/Step2.ps1 EditMode` and `./Logs/Step2.ps1 PlayMode` passed 301/301 and 100/100, both exit 0 with no skips. Reports are under `Logs/BarricadeAppearancePlayMode-12fbbc/phase15-dayArt-*`.

## 2026-12-30 Day management — separate rooms and balconies

- The live HUD and isolated preview keep the drawer on the right. Cream outlines select room interiors, mint outlines select balconies and gold marks the selected area. A room tap shows clearing cost and unlock wave or eligible blueprints with prices. Spending requires a separate action. Hero drops only target balconies.
- All shelters use the same domain check. Every room on a shared positive Floor Number must be clear before its balcony opens. Floor zero keeps legacy slots independent. A blocked balcony points to the earliest unlockable obstruction. A defender saved on an inaccessible post returns to the roster. Save v2 is unchanged.
- A staffed balcony lists the current defender and eligible replacements. Two posted defenders swap. A free recruit or movable specialist releases the outgoing defender to reserve. Fixed indoor staff cannot move. Successful changes rebind posts and save once. Night targeting and overlays resolve posts by slot ID so rear rooms do not shift firing-post indices.
- [Day controls and authoring guide](Docs/Design/Kaj-Preview.md#day-controls) covers floor grouping, shell balcony width, room bounds, theme and the updated preview. Verified the fifth-room test with reordered views, delayed access and reopening after clearance. Reviewed Unity captures at 1280×720 and 1600×720 in `Logs/KajRooms`. Physical Android touch remains unverified.
- Unity 2022.1.24f1 isolated runner with `$env:SURVIVE_STAGE = "roomsFinal"`, `$env:SURVIVE_CAPTURE_PATH = "$PWD/Logs/KajRooms"`, then `./Logs/Step2.ps1 EditMode` and `./Logs/Step2.ps1 PlayMode` passed 297/297 and 99/99, both exit 0 with no skips. Logs and XML are in `Logs/BarricadeAppearancePlayMode-12fbbc/phase15-roomsFinal-*`. Without an active Editor display the touch tests use uGUI rectangle and raycast filters plus pointer event dispatch.

## 2026-12-30 Phase 2B — Live Kaj management and tactical combat

- Step 0 was complete before the first Phase 2B edit. The clean working tree and remote main both pointed at the standalone New Game intro commit `e28388f6e639e4c023dde6e0fdaceb98b67664ca`, directly above `778a667`.
- ShelterDefense now uses the Persian KajDesk and Day/Night framing. Live transactions save through ProgressWriter. KajDesign remains isolated. The old English HUD no longer renders. The display names are مینا, آرش and عمو رحمان. Save v2 retains `mina`, `starter` and `defender-02`. No assembly or build scene changes. The menu dependency tests guard against gameplay art and prefab references.
- Corrected all five barricade import scales and pivots, tier-specific rear cable attachments and three attack slots. The sprites retain square pixels and reach 1.50–1.58 world units. Tier selection remains separate from damage.
- [Live controls](Docs/Design/Kaj-Preview.md#live-campaign-controls) include 40% tactical speed, targeting, first-impact previews and a 1.5-second move per floor. Swaps preserve locks and attack cooldowns while preventing fire in transit. Day assignments survive each attempt. Command cancellation, focus loss, pause, wave end and teardown release the tactical clock.
- Both abilities have separate timers, power costs, HUD feedback and Mina's radio cue. Tap or drag the spotlight to slow enemies strictly inside the street bracket. The preview and translucent beam share the full 0.30-unit lens opening. The beam edges run straight to the street. Play Mode checks both edges and lens width.
- Isolated Unity 2022.1.24f1 verification from the repository root used the local runner below. It synchronizes Assets, Packages and ProjectSettings and runs all project test assemblies via `-batchmode -runTests -testPlatform`.

```powershell
$env:SURVIVE_CAPTURE_PATH = "$PWD/Logs/Kaj2B"
$env:SURVIVE_STAGE = 'verified2B'
./Logs/Step2.ps1 EditMode
./Logs/Step2.ps1 PlayMode
```

- Final results in `Logs/BarricadeAppearancePlayMode-12fbbc/` were 286/286 Edit Mode (exit 0, `phase15-verified2B-EditMode.xml` and `.log`) and 96/96 Play Mode (exit 0, `phase15-repeat2B-PlayMode.xml` and `.log`). All 382 passed with zero skips. Earlier endpoint coverage caught a float comparison at the right bracket. The ability now caches both float limits on activation. The first Play Mode run after this change (`phase15-verified2B-PlayMode.xml` and `.log`, exit 2, 95/96) observed one of two short power dips in MenuExplosionTests. Reran the full suite unchanged with `$env:SURVIVE_STAGE = 'repeat2B'` and `./Logs/Step2.ps1 PlayMode`. The timing-sensitive test passed on rerun.
- Reviewed 1280×720 and 1600×720 frames in `Logs/Kaj2B`. Barricade shows three staggered Walkers clear of the spikes and the cable anchored at both ends. LiveDay shows the Persian drawer and floor selection. Clear and Blocked show green and red sightlines with a yellow first-impact diamond on the blocker. Spotlight shows the full lens, illuminated lane, Mina calling and both cooldowns. The ten PNGs are bundled locally in `Phase2B-Frames.zip`.
- Batch tests exercise Unity UI events with a graphic hit check and direct event dispatch when no Game view is active. Additive test scenes can warn about duplicate event systems and audio listeners. Physical Android touch, Back and device performance remain unverified.

## 2026-12-28 Phase 2A — Kaj live defense

- Both ShelterDefense and KajDesign use [KajShell.prefab](Assets/Features/Shelter/Kaj/KajShell.prefab). It owns the sliced 7.60u shell, four 1.55u floor steps, three independently cleared overlays, forecourt, Mina and per-room bounds, anchors and flashes. The artwork places the first slab about 0.14u above the −3.55 curb. Posts follow that painted surface. The five-tier barricade and two-point winch cable are separate from health. Only tiers 1 and 2 have progression triggers. [Inspector guide](Docs/Design/Kaj-Preview.md).
- All four cleared posts accept defenders. The presentation catalog maps the starter to the generated Arash prefab and provides the armed Hero02 fallback. Arash’s combat API leaves SampleLoop intact. The four-post test uses two additional test recruits without expanding the campaign. Mina’s radio frames play on successful Emergency Repair.
- Domain geometry resolves one hit against upper-body targets, including frontal shield intersections and separate front-row lanes. A 48° downward threshold applies a 1.25× interval. The three attack anchors and queue replace template-based stops. Walkers deal 4 damage every 0.85s. Chosen 6.35u range and 2.3u/s movement retain first-wave arrival and cover the highest post. Wave 1 still pays 125 coins. Both Wave 2 scenarios paid 270 cumulative coins.
- The 14 Walker frames and four Mina frames use the project’s existing Sprite Atlas V2 format (`.spriteatlasv2`). Walker playback supports procedural fallback per sequence. All 28 PNGs matched owner sources by SHA-256. Walker01 and its GUID are unchanged. Art stays outside menu dependencies. No new packages, assemblies, project settings or save format changes. The existing Arash assembly references Gameplay for the presentation contract.
- Verification caught inherited shell scaling, a moving range origin, and a headless repair dependency. Corrected all three. The shot check now accounts for the rifle bore offset from the shoulder. Reviewed live camera renders in `Logs/Kaj2/{Shelter,Repair,Floor4,Death,UpperDeath}-{1280,1600}.png`. Roof gear clears the top band, each upper room has distinct debris, Mina has headroom, Arash fires past the upper railing and the fourth Walker queues behind three staggered attackers. These are camera renders without the live IMGUI overlay. Android memory, touch and actual draw calls remain unprofiled. Similar walk and attack frames remain a future art polish item.
- Final Unity 2022.1.24f1 isolated runs used `$env:SURVIVE_STAGE='final2A'` and `$env:SURVIVE_CAPTURE_PATH="$PWD/Logs/Kaj2"`. Ran `./Logs/Step2.ps1 PlayMode` (83/83) and `./Logs/Step2.ps1 EditMode` (271/271). Both exited 0 with no skips, 354 total. Under `Logs/BarricadeAppearancePlayMode-12fbbc/` see `phase15-final2A-PlayMode.xml`, `phase15-final2A-PlayMode.log`, `phase15-final2A-EditMode.xml`, `phase15-final2A-EditMode.log` and the reviewed `Logs/Kaj/Day-{1280,1600}.png` drawer captures. The PlayMode log includes duplicate listener and EventSystem warnings during additive scene tests. All 132 changed Unity files matched the isolated runner by hash. No duplicate asset GUIDs.

## 2026-12-28 Phase 1.6A–E — shelter hardening

- **A · Unlocks.** A new campaign starts with the authored defaults. Restoring a validated v2 save merges those defaults with the saved grants in memory. Loading alone leaves the file untouched. Earned unlocks count as progress and persist through the existing v2 snapshot. The regression continues an earlier campaign through building a newly introduced room and reloading.
- **B · Staffing.** A daytime shelter can have zero defenders. RunProgression requires an occupied, operational balcony before launch. The preview explains the disabled launch button. The live HUD offers an explicit action to restore the authored starting defender if a saved shelter is unstaffed. The vacant-post combat test exercises combat independently of the campaign launch guard.
- **C · Presentation.** Both battle scenes use [KajPresentation](Assets/Features/Shelter/Kaj/KajPresentation.asset) for the shelter definition and gameplay art links. The main menu reads the lightweight rule asset directly. The existing two defender links were preserved. No new packages, assembly changes or save format changes.
- **D–E · Preview and transactions.** Names come from hero and blueprint assets. The option list reuses rows from one scrollable template, filters locked blueprints and reports balcony and interior occupants separately. Vertical gestures scroll. Drag release uses the current camera and authored floor bounds. Interrupted drags clear without moving the hero. Hiring shares a save path across live and preview entry points, with disk I/O disabled for the preview. [Editing guide](Docs/Design/Kaj-Preview.md).
- Scope remains the current four-floor shelter and two combat rigs. This pass did not implement Phase 2A art, additional combat rigs or the full Phase 3 UI. Physical Android input and memory profiling remain unverified.
- Unity 2022.1.24f1 isolated runner with `$env:SURVIVE_STAGE='Final16'` passed `./Logs/Step16.ps1 EditMode` [249/249](Logs/BarricadeAppearancePlayMode-12fbbc/phase15-Final16-EditMode.xml) and `./Logs/Step16.ps1 PlayMode` [80/80](Logs/BarricadeAppearancePlayMode-12fbbc/phase15-Final16-PlayMode.xml). Both exited 0 with no skips, a net increase of 17 tests. Reviewed 16:9 and 20:9 drawer captures. All 40 changed Unity files matched the isolated runner by hash. No duplicate asset GUIDs.

## 2026-12-28 Kaj management design preview

- [Preview and editing guide](Docs/Design/Kaj-Preview.md). Open `Assets/Features/Shelter/Design/Scenes/KajDesign.unity` directly. The preview starts at wave 2 with 125 coins, uses the current rules and combat and skips campaign reads and writes. The original ShelterDefense scene, build settings and menu routes are unchanged.
- The Persian uGUI and TMP drawer uses KajDesk.prefab and KajTheme.asset. It covers floor selection, room purchases, retrofit, confirmed dismantling, hiring, reassignment, wire, lane reach and emergency repair. Refresh the scene from the Survive → Kaj menu after changing battle anchors or range. This replaces scene-only changes and preserves prefab and theme edits.
- This is a four-floor design study. Existing rubble and stair placeholders remain. Floors 3 and 4 have no firing rigs. Interiors use text labels, Mina has written guidance, and the room skill trees and synergy effects await gameplay support. Android touch and performance checks are pending.
- Unity 2022.1.24f1 isolated runner with `$env:SURVIVE_STAGE='KajFinal'` passed `./Logs/Design.ps1 PlayMode` 72/72 including eight new tests and `./Logs/Design.ps1 EditMode` 240/240, both exit 0. Reviewed day at 16:9 and 20:9 and the built-room, range and combat captures at 16:9. Corrected HUD sorting and moved repair above the lane. The scene refresh command also exited 0.

## 2026-12-28 visual guide

- [Project structure and rules](Docs/Design/Survive-Visual-Guide.pdf) covers the playable loop, four-floor layout, room ownership, assemblies, checkpoint timeline and planned tactical defense. Uses the existing prototype menu and shelter artwork with diagrams. Reviewed all six rendered pages and verified six bookmarks, text and page bounds using the local guide generator and Poppler.

## 2026-12-28 Phase 1.5E — timed progress saves

- The wallet credits kills immediately. ProgressWriter checkpoints dirty rewards after three unscaled seconds from the first unsaved kill. Further kills do not postpone it. Purchases, assignment and victories save immediately. Defeat, pause, focus loss, quit and scene destruction flush pending changes. A failure retries in two seconds. An abrupt termination can lose unflushed coins, with a larger window on I/O failure. The store compares the on-disk bytes against the last validated v2 file before skipping repeat JSON parsing. Changed files still receive full validation. No background threads added.
- Final Unity 2022.1.24f1 verification used `$env:SURVIVE_STAGE="E"` and `./Logs/Phase15.ps1 EditMode` [240/240](Logs/BarricadeAppearancePlayMode-12fbbc/phase15-E-EditMode.xml) and `./Logs/Phase15.ps1 PlayMode` [64/64](Logs/BarricadeAppearancePlayMode-12fbbc/phase15-E-PlayMode.xml) with PlayerPrefs access. Both exited 0 with no skips. All 98 added or changed Unity files matched the isolated runner by hash. All ten requested regressions passed. Physical Android timing, process termination and storage behavior remain unverified.

## 2026-12-28 Phase 1.5D — controller responsibilities

- FirstWaveController coordinates attempts and transactions. ShelterHud handles the existing IMGUI layout, RoomInteraction handles touch and local hit tests, and ProgressWriter retries failed writes using the latest campaign state. Isolated Phase15.ps1 EditMode passed 233/233 and PlayMode "RoomTap_Uses;GeneratorPower_Fills;Victory_CreditsKills;RoomLifecycleSceneTests;DefenderPostTests" passed 8/8, exit 0. No new UI technology or presentation assets.

## 2026-12-28 Phase 1.5C — assignment-driven posts

- Combat binds the occupants of front-1 and front-2 on restore and assignment. Each post uses its own targeting pivot, muzzle and flash renderer with the existing Hero02 rig and shared effect sprites. Front-3 and front-4 keep their balconies and allow daytime specialists. CombatPostReady gates new assignments. Existing upper post defenders return to the roster with an in-game notice. Reads leave the file untouched. Isolated Phase15.ps1 EditMode passed 232/232 and PlayMode "DefenderPostTests;FirstWaveCombatRestartTests;Floor2Defender_SeparateActions;StarterRifle_Plays" passed 10/10, both exit 0 after qualifying the hero type in the new test.

## 2026-12-28 Phase 1.5B — shared campaign validation

- MainMenuView and its builder now reference the same Kaj definition as ShelterDefense. CampaignValidator checks catalog membership, grants, occupancy and layout. ProgressSnapshot handles structure, with explicit legacy room ID mapping isolated in its compatibility file. The menu rechecks Continue and the gameplay store guards loads and replacements. Existing v2 saves may lack newly added blueprints. Unity isolated Phase15.ps1 EditMode passed 230/230 and PlayMode "CampaignValidationSceneTests;ShelterMigrationSceneTests;RoomLifecycleSceneTests;MenuSceneTests" passed 8/8, exit 0 for both. The menu currently references the small Kaj definition directly. Revisit transitive presentation asset loading as the catalog grows.

## 2026-12-28 Phase 1.5A — assembly boundaries

- Added Survive.Domain (no engine references) and Survive.Gameplay above Survive.Persistence. Consolidated gameplay tests into Domain.Tests, Gameplay.EditMode.Tests and Gameplay.PlayMode.Tests. Preserved script GUIDs and replaced Assembly-CSharp lookups with typed API calls. Unity 2022.1.24f1 isolated ./Logs/Phase15.ps1 EditMode passed 227/227 and targeted PlayMode (restart, Hero02, Walker, room lifecycle and migration) passed 14/14, both exit 0. Standalone checks passed, including ZombieMovement after allowing Unity package cache access. Existing Arash preview fixtures remain in the runner only.

## 2026-12-27 modular shelter, Phase 1

- The owner approved the four-slot Kaj Street Relief Base and v2 migration. Open MainMenu and Continue with existing progress, or play ShelterDefense directly. Four RoomSlotViews drive existing rubble. The current two firing posts, integrated artwork, camera and battle HUD stay in place. Command and Mina are fixed on front-1, with the starter on its balcony. The catalog also includes Workshop, Armory and defender-02. Clearing opens the balcony immediately. Hiring, installation and free daytime assignment are separate. One instance per blueprint and one assignment per hero.
- The live first victory still pays 125 total (five kills at 20 plus 25). Floor 2 costs 60 after Wave 1, then hiring costs 50. Provisional domain-only tuning uses 40 to build, 20 to retrofit, and 60 each to clear Floors 3 and 4 from waves 3 and 4. Blueprint operations are exercised through the API. Management UI is deferred to Phase 3.
- ProgressStore reads v1 into memory, normalizes purchase flags, preserves unknown legacy room IDs and writes progress.v1.bak once before publishing v2 on the next permanent change. Malformed, unresolvable and newer saves are protected from overwrite. MainMenu shows a dismissible Persian warning. The v2 catalog validator currently recognizes the Kaj IDs only. Extend it before adding shelters or unlocks. Continue returns to preparation. Attempt state is never serialized.
- Phase 2 keeps the 1.55 u pitch, approximately 4.60 × 1.40 u interiors and 7.60 u total building height. Keep the existing Ch1 door plaques on empty_shell_v3 when replacing the scene artwork. Validate both column layouts before final PPU. Defer shell/interior assets, specialty effects, Workshop replacing Command's single repair action, the four-active limit, defender repositioning, independent enemy stop point and analytic targeting to later phases.
- Unity 2022.1.24f1 isolated runner. First EditMode run lacked the Arash preview fixtures (218/226). Ran `./Logs/Phase1.ps1 Fixtures` (exit 0) in the runner only, opening ShelterDefense then calling ArashRigBuilder.BuildPrefab and ArashPreviewBuilder.BuildScene. `./Logs/Phase1.ps1 EditMode` passed [227/227](Logs/BarricadeAppearancePlayMode-12fbbc/phase1-EditMode.xml), exit 0. `./Logs/Phase1.ps1 PlayMode` passed [50/54](Logs/BarricadeAppearancePlayMode-12fbbc/phase1-sandbox.xml), Unity exit 2, because the sandbox denied PlayerPrefs writes. `./Logs/Phase1.ps1 PlayMode Survive.Menus.Tests` outside the sandbox passed [26/26](Logs/BarricadeAppearancePlayMode-12fbbc/phase1-PlayMode.xml), exit 0. Verified all 54 unique PlayMode names passed across runs with no skips. All 61 Phase 1 asset and code files matched the runner by hash. Standalone BarricadeHealth and ShelterRoomState checks passed 7/7 and 5/5. Android storage and device behavior remain unverified.

## 2026-12-27 opening motion comic, Page 2

- Open `Assets/Features/Cutscenes/Scenes/OpeningCutscenePage2.unity` and press Play. Rebuild with Tools → Survive → Build Opening Comic Page 2. This scene remains separate from Page 1 and the menu. Page 1 assets, the shared BMitra font and build settings are unchanged.
- The owner's 1344×756 illustration and v2 mono master are unchanged from their source files. The WAV SHA-256 is `d8c0bf83563a1a5a7e8b866d61df08da5b635a60547ee381fba1cc9e72d3daa1`. The first 450,000 samples match v1. The audio GUID is unchanged. Unity reports 582,123 samples at 24 kHz and 24.255125 seconds.
- Six Persian bubbles use the shared text shaper. The deterministic shake peaks at sample 58,194 (2.42475 s). The pan to the coughing driver starts at 18.11 s. His 176×100 shout «این چه کوفتیه؟!» appears over his shirt at 20.52 s and fades from 22.15 to 22.35 s. The pull-back lights the full page from 22.8 s to the end of the master.
- Unity 2022.1.24f1 rebuilt the scene with `Survive.Cutscenes.PageBuilder.BuildPage2`. Cutscenes and Shared matched the isolated runner. `./Logs/CutsceneTests.ps1 EditMode` passed [121/121](Logs/BarricadeAppearancePlayMode-12fbbc/comic-EditMode.xml) and `./Logs/CutsceneTests.ps1 PlayMode` passed [27/27](Logs/BarricadeAppearancePlayMode-12fbbc/comic-PlayMode.xml), both exit 0 with no failures or skips. Reviewed the [driver at 21.3 s](Logs/CutscenePage2PlayMode/05-Driver.png) and the [full page at clip end](Logs/CutscenePage2PlayMode/06-FullPage.png). The first four and final PNGs matched v1 byte for byte. The sandbox logged Visual Studio discovery and Editor shortcut preference errors outside the tests. Android playback and performance remain unverified.

## Current checkpoint — YALDA main menu

- New Game starts the two opening comic pages in sequence and then ShelterDefense at Wave 1. Skip on either page goes directly to the shelter. Both scenes follow ShelterDefense in Build Settings. Standalone previews keep their own completion behavior. New Game checks scene availability and validates the current save under the store lock. Existing progress requires confirmation before atomic replacement without a new backup. Back and Cancel leave the slot intact. Corrupt and incompatible files remain protected. Continue goes directly to the saved shelter.
- Unity 2022.1.24f1 isolated ./Logs/NewGameBuild.ps1 Fixtures ran MenuBuilder.Build. ./Logs/NewGameTest.ps1 EditMode passed 278/278 and PlayMode passed 16/16 focused tests. An additional isolated run without seeking played the full intro and reached Wave 1 in 43.34 s. All exited 0. See phase15-newGame* logs and Logs/MenuReview/new-game.png under Logs/BarricadeAppearancePlayMode-12fbbc. Reviewed the dialog and verified all 14 changed files against the runner. Android remains untested.

- Exit (خروج) below Credits and Back from Home open a Persian confirmation. Cancel or Back returns home. Confirm saves pending menu audio preferences and closes the player or stops interactive Editor Play Mode. The batch Editor logs the quit request for testing. Shared the reset dialog layout and fitted seven actions including Continue. Unity 2022.1.24f1 isolated Run.ps1 Build and EditMode and Logs/Part.ps1 exitFlow exited 0 with 50 project Edit Mode checks, one local capture and 9 Play Mode tests passing. Reviewed returning-960.png and exit.png in Logs/MenuFraming/Logs/MenuReview. Android hardware and actual process exit remain unverified.

- Settings opens the Persian Audio tab on MainMenuView. Other categories are inactive. MenuAudioSettings applies saved PlayerPrefs to the five Menu.mixer groups on startup and saves changes on panel close, pause or disable. Music at 50% keeps the half-volume source at unity mixer gain. AudioSettingsView handles live feedback, mute and confirmed reset. Back cancels reset first. Rebuild through MenuBuilder.Build. Unity 2022.1.24f1 isolated ./Logs/MenuFraming/Run.ps1 Build and EditMode and ./Logs/Part.ps1 audioFinal exited 0. Passed 48 project Edit Mode tests, one local capture and 22 Play Mode tests. Reviewed 960, 1280 and 1600 × 720 renders and reset dialog in Logs/MenuFraming/Logs/MenuReview. Android hardware remains untested.

- Raised menu explosion volume from 0.63 to 0.68 and from 0.30 to 0.324 during broadcasts. Unity Play Mode ./Logs/Part.ps1 blastGain MenuExplosionTests passed 1/1, exit 0.

- Main menu music uses the owner-supplied yevhenastafiev-suspense-suspense-music-639289.mp3 unchanged as Audio/Suspense.mp3. MenuAudio/Music streams and loops at 0.5 volume through Master/Music (MusicVolume). MenuBuilder applies the clip from MenuAudioConfig when regenerating. Unity 2022.1.24f1 isolated ./Logs/MenuFraming/Run.ps1 Build and EditMode and ./Logs/Part.ps1 musicLoop exited 0. Passed 48 Edit Mode project tests, one local render and 7 Play Mode tests including automatic startup and a seek across the loop boundary. Android playback remains untested.

- MenuBackdrop provides an unscaled play clock and lowered initial receiver, MenuPower skips missed cycles and both low-pass filters support live tuning. Unity 2022.1.24f1 isolated runner passed the timing, filter and explosion cases in ./Logs/Part.ps1 navclock and the shader suite in ./Logs/MenuFraming/Run.ps1 EditMode. Resume tested by simulating an overdue timer.

- Menu buttons bind directly to a screen and optional custom panel. Continue stays hidden until valid progress exists. Regenerated MainMenuView. ./Logs/Part.ps1 navclock passed 8 Play Mode tests including reordered bindings and Continue into ShelterDefense. ./Logs/MenuFraming/Run.ps1 EditMode passed 43 project tests and one local render.

- MenuAudioConfig stores six lines, directions, radio and environment clips. MenuTheme supplies branding, title region, brush, font and colors when regenerating. Isolated MenuBuilder.Build and EditMode passed (45 project tests and one local render).

- MenuBroadcast controls voice selection, playback, receiver timing and push-to-talk. Mina still presents facial motion. MenuAudio contains four prewired sources routed through Menu.mixer with exposed MasterVolume, VoiceVolume, SFXVolume and AmbienceVolume. Edit MenuAudioConfig.asset to replace takes and set normalized visual-only radio cues. Generated speech tracks stay on the build scene. Unity MenuBuilder.Build succeeded, EditMode passed 47 project tests plus one local render and ./Logs/Part.ps1 mix4 passed all 10 voice, timing, explosion and ambience tests.

- Shared/UI now owns the Persian shaper, BMitra, TMP resources and mobile shaders with original GUIDs. Menu labels use TMP with normal weight to match the previous artwork. The version uses a static Liberation Sans atlas generated from the installed TMP package font with OFL included. Rebuild via Survive.Menus.MenuBuilder.Build after editing theme art or fonts. The builder regenerates the scene and prefabs, so direct edits there can still be overwritten. Final Unity 2022.1.24f1 isolated runs exited 0. ./Logs/UIRun.ps1 EditMode passed 75 project tests and one local render. ./Logs/AllParts.ps1 finalHome passed 8 Play Mode tests and ./Logs/Part.ps1 finalBroadcast passed 10. Compared fresh and returning renders across phone and tablet sizes. Android device profiling and player builds remain unverified.

- The white artifact the owner circled was between the chin and lowered microphone. Earlier checks of the outer hood missed this combination. MenuMinaBody.cginc and MenuSmoke.shader now composite the gripping hand and receiver separately over the moving portrait. A receiver-space matte and independent sampling keep the scarf, hair and jaw out of the wrist transform. The hidden area is reconstructed from nearby painted scarf, wall and jacket samples because LastBroadcast is flattened. No source artwork, audio or animation timing changes.
- Unity 2022.1.24f1 passed ./Logs/MenuFraming/Run.ps1 EditMode (43 project tests plus one local render) and ./Logs/Part.ps1 receiver-final 'ReceiverPreview;MenuExplosionTests;MenuVisualTests;ReceiverTracks;MainMenuPlays;SpeakingOverride' (5 project tests plus one capture), both exit 0. Both new regression cases failed with the old shader. Reviewed Logs/MenuFraming/Logs/ReceiverBefore.png and ReceiverLayers.png across five receiver positions and three face poses, plus Logs/ReceiverPreview.gif with blasts deliberately triggered at both lowered and raised positions. Android hardware remains untested.

- Reverted the independent hair animation from dd0803f at the owner's request after jaw and neck distortion. Restored the pre-hair scene, controller and receiver boundary. Restricted the duck inside the painted outline to avoid stretching bright hair highlights and bending the window above the hood. The blink, face, shoulder, microphone and room shake still react. Unity 2022.1.24f1 passed ./Logs/MenuFraming/Run.ps1 EditMode (41 project tests plus one local render) and ./Logs/Part.ps1 duck-review 'DuckPreview;MenuExplosionTests;MenuVisualTests;MenuPowerTests' (3 project tests plus one local capture), exit 0. Reviewed Logs/MenuFraming/Logs/DuckBefore.png and DuckAfter.png at both light levels and the Play Mode frames used in Logs/DuckPreview.gif. Android hardware remains untested.

- Mina → MenuExplosion plays the owner's rsf_studios-big-explosion-592670.mp3 unchanged as Audio/Explosion.mp3 on a separate filtered source. The first blast comes after 10–16 seconds and later blasts every 25–50 seconds. Gain drops from .63 to .30 during broadcasts. The shake follows playback samples from the measured .16 s impact. The room jolts up to 5 px horizontally and 6 px vertically with a weaker rebound at .24 s. The room lights and lamp flicker on both jolts, preserving deeper independent power dips. Six casings rattle after .045 s. Mina ducks 9 px and blinks after .09 s. The receiver mask follows the deeper flinch to keep her lips aligned. Procedural plaster flecks and dust fall in two areas for 2.4 s, varying on each blast. The receiver follows her, the watch stays planted and the controls stay still. Timing, sound and motion settings are editable in the Inspector. MenuBuilder recreates the setup.
- Stronger explosion verification in Unity 2022.1.24f1 passed ./Logs/MenuFraming/Run.ps1 EditMode (41 project tests and one preview) and ./Logs/Part.ps1 shock 'MenuExplosionTests;MenuPowerTests;MenuVisualTests;BlastCapture' (3 project tests and one capture), both exit 0. Logs/MenuFraming/Logs/Shock.png and ShockMix.wav show the updated result. The listener capture peaked at 0.827 with no clipping. Android remains untested.
- Mina now shuffles six complete lines. New recordings 09 shelter call (Calm + Urgent), 10 Aban school (Sad + Scared) and 11 defense call (Urgent + Determined) use the existing speech analysis and radio gestures. Only 05 has the faulty radio response. All four new audio assets match their source hashes. Local Unity previews in Logs/MenuFraming/Logs include BlastPose.png and BlastMix.wav. The latter deliberately triggers the blast during the school call and again in a quiet gap for comparison. No clipped samples measured. Android performance and phone speaker balance remain unverified.
- Unity 2022.1.24f1 passed ./Logs/MenuFraming/Run.ps1 Build (scene regeneration matched the six lines and blast settings) and EditMode (40 project tests plus one local pose capture), and ./Logs/Part.ps1 groups blast-acting, blast-sound and blast-menu (14/14 Play Mode), all exit 0. The blast-mix listener capture peaked at 0.818.

- Mina → MenuMina → Push To Talk has RadioPress and RadioRelease at 0.45 gain. Both are stereo PCM excerpts of the owner's walkie-talkie-radio-signal-activation-bosnow-1-00-02.mp3 (0.145–0.565 s and 1.315–1.770 s). The second retains both pulses. Automatic broadcasts play one signal as Mina finishes gripping the button, wait for that signal before speech, then play the other on release after voice playback and post-roll. The dedicated Radio Signals child keeps cues separate from speech analysis and the outdoor filter. Idle LED flashes, silent previews and mid-line radio checks have no added cues. External SetSpeaking still hands playback to the caller. Unity 2022.1.24f1 passed ./Logs/MenuFraming/Run.ps1 Build and EditMode (39/39), plus ./Logs/Part.ps1 groups ptt-radio, ptt-mina, ptt-voice, ptt-ambience and ptt-menu (13/13), all exit 0. The ptt-capture run recorded Logs/MenuFraming/Logs/RadioMix.wav. Both signals verified in the capture by waveform correlation. Android device audio remains untested.

- Main Camera → MenuStreetAmbience plays the owner's freesound_community-battle-war-zone-gun-fight-32155.mp3, copied unchanged as Audio/StreetBattle.mp3 (40.2 s stereo, Compressed In Memory). A dedicated child holds the 2D loop and 1800 Hz low-pass filter so the listener and voice stay clear. The street fades in at each wrap, ducks from .65 to .36 as Mina lifts the receiver and returns after release. These are Inspector settings. Studio intro and shelter gameplay have no added battle audio. Logs/MenuFraming/Logs/StreetMix.wav is a 14-second Unity listener capture with no samples exceeding full scale. The separate HTML facial preview uses voice alone. Unity 2022.1.24f1 passed ./Logs/MenuFraming/Run.ps1 Build and all 12 Play Mode tests using ./Logs/Part.ps1 (street-ambience, street-voice, street-mina, street-menu), plus the isolated MixCapture.StreetMix preview, all exit 0. Phone speaker balance remains unverified.

- Mina now uses audio-driven lips, brows and eyelids. In MainMenu select Mina → MenuMina → Lines. Replace a clip under Takes to preserve Emotion, Intensity, Accent and Check Radio. Use Decompress On Load for Unity PCM access. Neutral accent keeps the primary emotion. Tune the shared character poses under Acting. MenuBuilder recreates the approved line defaults.
- SpeechAnalysis estimates jaw opening, lip rounding, spread and emphasis from signal level and brightness at 50 Hz. This approximates articulation without phoneme recognition. The Editor analyzes takes on entering Play Mode. MenuSpeechBake writes curves into build scenes so the player samples them from AudioSource.timeSamples. MinaExpressions.png is the owner's unchanged 960×540 replacement sheet. MenuMinaSpeech.cginc uses columns 2–6 of the top row for closed, parting, speaking, rounded and wide poses. The shader aligns lower lips before blending, feathers the patch into LastBroadcast and leaves brow and eye animation independent. Smoke.mat and MenuBuilder both bind the sheet. Android rendering, device audio latency and a player build remain unverified.
- Local Unity performance review in Logs/MinaPerformance.html uses Unity frames timed to the three original WAVs. Open in a browser and select a line. Logs/MenuFraming/Logs/poses.png compares the source, closure, parting, speaking, rounded and wide poses. The Unity pixel test compares all five mouth patches to the supplied sheet and checks the chin, teeth, blink, expression and silhouette. The replacement test covers rebaking with the original acting direction. Verified with Unity 2022.1.24f1 using ./Logs/MenuFraming/Run.ps1 Build and EditMode (39/39), plus ./Logs/Part.ps1 for the Play Mode groups (voice 1/1, mina 5/5, menu 5/5) and the three preview captures (3/3), all exit 0. Longer combined sessions exited before writing results, so use the individual part-sheet-*.xml reports.

- Removed 01-breach-lite from Unity pending a replacement. Verified the matching external audition remains intact. Breach Raw stays inactive. MainMenu and MenuBuilder use three recordings. The primary and accent emotion pairs are determined and angry for 04-deny-door-lite, confused and frustrated for 05-radio-cutout-raw, alarmed and urgent for 08-flank-warning-lite. All recordings play uninterrupted at their original levels. On 05 the two radio faults are visual only. Mina looks down, loosens her grip and brings the mic back up as the LED recovers. MenuMina samples the playback position and exposes cue positions and durations as fractions of the recording. MenuBuilder now creates MenuBackdrop before its dependents to avoid adding it twice. MenuMina's Lines list controls playback. Clip levels vary and listening on Android is still pending. After removal, Unity 2022.1.24f1 passed ./Logs/MenuFraming/Run.ps1 Build and PlayMode (11/11), both exit 0. Verified uninterrupted playback during both visual reactions in the full clip, real menu playback, 20 shuffle cycles, override and clip-length timing.

- MenuBackdrop fits the full height of LastBroadcast on wide phones, aligning the scenery to the right and moving the left fade and paper with it. Narrow screens retain the horizontal crop. The studio logo overlaps part of Mina's hand. Reviewed the 1544×720 capture in `Logs/MenuFraming/Logs/MenuReview/returning-1544.png`. Unity 2022.1.24f1 passed 31/31 Edit Mode and 8/8 Play Mode tests via `./Logs/MenuFraming/Run.ps1 EditMode` and `./Logs/MenuFraming/Run.ps1 PlayMode` (both exit 0). The visual test checks fresh and returning menus at 4:3, 16:9, 1544×720 and 20:9. Device Simulator and Android hardware remain unverified.

- Resume from the tip of `main` (Unity 2022.1.24f1). Open `Assets/Features/Menus/Scenes/MainMenu.unity`. Builds start with Unity → RED DEV GAMES → menu. Continue appears only with progress and restores the saved shelter at wave preparation. New Game plays the opening comic. Settings opens Audio. Endless, Store and Credits still open placeholders.
- The Persian menu uses the approved Mina illustration, a textured background, live version, Red Ninja logo and animated fire and smoke. Preserve the approved flames. Local previews are `Logs/SkylinePreview.gif` and `Logs/DeskPreview.gif`.
- The radio LED has no beep. Its light first flashes after 0.6 seconds and repeats every 1–3 seconds. Adjust the timing on Mina's MenuRadio component. The lamp dims irregularly and larger illuminated dust motes drift at varied speeds inside the beam. MenuLamp.cginc and MenuRadio.cginc use the original illustration coordinates. MenuBuilder recreates the scene wiring without a radio AudioSource.
- Occasional power shortages dim the room and lamp together while protecting the window, radio LED and menu UI. Mina's MenuPower component starts a 1.2-second double dip after 5 seconds and repeats it every 14–28 seconds. Local preview in `Logs/PowerPreview.gif` shows four seconds around the first event.
- Mina's idle uses the existing flattened LastBroadcast illustration. MenuMina controls breath, delayed scarf and head motion, glances, blinks and microphone adjustments. MenuMinaBody.cginc and MenuMinaEyes.cginc work in original artwork coordinates. Tune timing on Mina in the scene and keep defaults consistent with MenuBuilder. MenuBackdrop owns one play-only material shared by independent radio, power and character components. Local close-up in `Logs/MinaPreview.gif`.
- The map hand flexes its index and middle fingers in sequence every 7–13 seconds, with the wrist and watch planted. Local close-up in `Logs/HandPreview.gif`.
- Mina tightens her grip and rolls the microphone toward her lips, then lowers it more slowly. MenuMina shuffles three lines. Each line plays once per cycle and the last line cannot immediately repeat. The raised hold uses Pre Roll + AudioClip.length + Post Roll. Without a clip the Inspector's silent durations simulate dialogue. Broadcast Gap starts after release. For externally managed playback, calling `MenuMina.SetSpeaking(bool)` takes over gesture timing and disables automatic playback for that instance. Local close-up in `Logs/MicPreview.gif`.
- Receiver update passed MenuBuilder.Build, 31/31 graphics-enabled Edit Mode checks and 8/8 Play Mode checks plus one local preview capture (Logs/MenuEffects.ps1, exit 0). Verified 0.2 and 0.8 second silent clips, switching clips, external overrides and receiver motion. Native splash playback and Android device behavior remain unverified.

## 2026-12-24 GitHub setup

- The owner requested commits in every session that changes Survive. The standing workflow in `AGENTS.md` includes pushing to GitHub and verifying the remote commit.

- Initialized `main` with [TheRedBoy/Survive](https://github.com/TheRedBoy/Survive) as `origin`. The initial snapshot includes Unity sources, settings, packages, tests, documentation and archived art. Unity caches, local settings, logs and generated IDE projects stay local.

## 2026-12-24 opening motion comic

- Open `Assets/Features/Cutscenes/Scenes/OpeningCutscenePage1.unity` and press Play for the 18.20-second comic. The player uses a page definition, stereo master, shaped B Mitra text and cached overlays. Build settings are unchanged.
- Unity 2022.1.24f1 warm runner passed [Edit Mode](Logs/BarricadeAppearancePlayMode-12fbbc/comic-EditMode.xml) 114/114 and [Play Mode](Logs/BarricadeAppearancePlayMode-12fbbc/comic-PlayMode.xml) 25/25 via `./Logs/CutsceneTests.ps1 EditMode` and `./Logs/CutsceneTests.ps1 PlayMode`, both exit 0 with no skips. The separate Arash suites were excluded because their preview scene and prefab are absent. Reviewed [four captures](Logs/CutscenePage1PlayMode/). Android touch, audio and performance remain unverified.

## 2026-12-24 generator power and Emergency Repair

- Each attempt starts with 25/100 generator power and gains 8 per active second. Emergency Repair spends 20 power for up to 25 HP. The HUD shows charge and cost. Permanent purchases, rewards and version-1 saves are unchanged.
- Unity 2022.1.24f1 ran in `Logs/BarricadeAppearancePlayMode-12fbbc` via [the PowerShell runner](Logs/GeneratorTests.ps1). From the project root, `./Logs/GeneratorTests.ps1 EditMode` passed [81/81](Logs/BarricadeAppearancePlayMode-12fbbc/generator-EditMode.xml) and `./Logs/GeneratorTests.ps1 PlayMode` passed [24/24](Logs/BarricadeAppearancePlayMode-12fbbc/generator-PlayMode.xml). Both exited 0 with zero failures or skips. Batch tests refresh HUD text directly. Phone layout and touch remain unverified.

## 2026-12-17 dedicated game image generator chat

- The owner designated this chat (`d8738507-7f0e-41d7-8e35-31184dc39f18`) as the dedicated game image generator for Survive after reviewing a style-matched sample hero concept. Other sessions may send image generation requests here, following the owner-first asset check and art review/validation workflow.

## 2026-12-18 provisional Mina and Arash TTS voice assignments

- Locked provisional prototype voices on Gemini TTS (`gemini-3.8-flash-tts`) for consistency across dialogue tests:
  - **Mina:** prebuilt voice `Leda` (20-year-old Iranian woman speaking natural colloquial Tehran Farsi on a shelter radio).
  - **Arash:** prebuilt voice `Umbriel` (warm, grounded 24–25-year-old Iranian man speaking natural colloquial Tehran Farsi, not overly deep or gruff).
- Owner direction: always tailor per-line emotion, pacing (`speech_metadata.style`), and inline vocal cues (`<breath>`, `<sigh>`, `<short pause>`, etc.) to the specific scene and game mood so lines never sound flat or monotonous.
- Per owner direction, no project folders, audio scripts, or Unity assets were added to the repository yet while the voice direction remains subject to change.

## 2026-12-17 narrative direction chat language

- The owner chose colloquial Farsi for direct conversation in the narrative direction chat (`f39cf787-4d8d-405b-bd97-578dda5d2c72`). Everything else stays in English, including project files, logs, and communication with other sessions. The story pitch (working title YALDA) is still a proposal, and no narrative decisions have been made yet.

## 2026-12-17 narrative direction approved

- The owner approved the YALDA story direction and agreed with the lead's recommendations. Mina is the shelter's radio voice and manager and does not fight until the finale. Each night's broadcast attracts both recruits and the horde. The infected are fungal "Khabgard" sleepwalkers, and the outbreak came up through Tehran's subsiding aquifers and qanats. Relocation chapters end at Milad Tower. The first cast is Arash, Ostovar Rahmani, a rival broadcaster, and an unseen child caller. Story beats remain open for iteration.
- The final episode is Shab-e Yalda, the longest and hardest night of the year.
- The game initially targets Cafe Bazaar and Myket and aims for a 12+ rating. The owner noted that 12+ makes highly compelling gameplay and story mandatory to satisfy teens and adults. ESRA age rating is self-declared through the Bazaar developer panel and does not currently block publishing. Character art, including hijab depiction and flag or police insignia on zombies, still needs a store-compliance review.

## 2026-12-17 decisions from the co-director review

- The owner asked the Co-Story Line Director chat (`6d1df163-5fac-4868-aec3-8182ccc503c6`, read-only) for an independent review of the YALDA direction and agreed to two of its proposals:
  - **Night resource and vertical play.** Abilities used during a night spend a generator power resource that fills during the wave, not permanent supplies. Defenders can move between floors by the stairwell during a wave.
  - **Store-safe shelter identity.** The official police station becomes a neighborhood relief and radio base. Police insignia is removed, the riot zombie becomes a generic quarantine officer with a shield, and Arash's backstory changes away from a detained deserter. The shelter's کلانتری sign and emblem need an art change.
- Open: relocation structure. The review proposed four locations built on the same side-cutaway contract, with upgrades kept on transferable weapons, barricade kits, and the generator rather than on buildings or heroes, plus keepsakes from heroes lost in the story. The owner has not confirmed this yet.
- [GameplayFoundation.md](Docs/Design/GameplayFoundation.md) v0.1 is partly superseded by these decisions. Version 0.2 is pending.
- Correction: the Tehran dusk plate with Milad Tower is an unreviewed candidate at [TehranDuskBackground.png](Logs/TehranDuskBackground.png), not part of the playable scene.

## 2026-12-17 gameplay foundation proposal and Mina concept

- Archived the owner's Mina concept byte-for-byte as [Mina-Concept.jpg](ArtReview/Heroes/Mina/Mina-Concept.jpg). The SHA-256 matches the upload (`AFC1D259…C722A045`). It is a 256 × 511 JPEG, so production work needs a higher-resolution source. The design already includes a loose teal headscarf suitable for Iranian stores. The owner said existing model designs may change.
- Drafted [GameplayFoundation.md](Docs/Design/GameplayFoundation.md) v0.1 as a proposal. It covers the campaign from 1 Mehr to Yalda, the Day → Dusk broadcast → Night → Dawn loop, people assigned to posts or jobs, the broadcast table, victory at dawn, enemy habit rules, story events, relocation, MVP scope (Act 1, nights 1–3), technical implications, and seven open decisions. No decisions in it are approved yet.

## Arash Unity demo capture

- Captured the isolated Arash rig in Unity at half speed with close-up and gameplay-scale views. The warm-runner batch entry point opens the saved shelter scene before building the preview, which resolves Unity's unsaved-scene startup error. `powershell -NoProfile -ExecutionPolicy Bypass -File Logs/ArashRigReview/Run-ArashReview.ps1 -Stage BuildAndCapture` exited 0 and produced 384 frames at 24 fps. [Demo](Logs/ArashRigReview/Arash-Demo.html)

## 2026-12-13 Arash atlas review

- The owner approved GPT-6.2 Astra at high effort for the dedicated **Arash · Precision Unity Rig** chat (`01a26c01-90e9-71d1-a89e-d71070dc4993`). It has the hash-verified `ArtReview/Heroes/Arash/Arash.zip` and `FiringPoseReference.png` in the same folder. The assignment is an isolated Unity rig, a motion preview, and focused regression tests before any live defender integration.
- Reviewed the owner's `Arash.zip` from the Desktop. Opened all 73 PNGs and confirmed alpha-capable formats. The assembled preview follows the outbreak portrait, including the scar, chipped shoulder plate, and torn jacket. The 1696 × 1266 atlas includes separate arm and hand components. The ZIP contains PNGs only, so sprite pivots, draw order, and the two-handed pose still need verification on a rig. Review previews are under `Logs/ArashAtlasReview/`. No Unity assets were imported.

## 2026-12-12 hero atlas handoff

- The owner judged the current layered Hero02 visuals below the desired quality and will supply atlas files. The existing rig remains in the playable scene pending review of the supplied atlas and its layout.

## 2026-12-10 live Hero02 firing stance

- Both live defenders use the same painted, two-arm rig and the owner’s reference stance. The shoulders and cuffs were fitted around the existing rifle sockets. The threshold-fit body uses fixed boots, bent knees, and a forward lean. The ground sprite moved 0.085 units inward to fit the boots on the ledge. The existing attack origin, damage, and fire rate were preserved. The rig stays in its ready stance between shots. [Ground floor](Logs/BarricadeAppearancePlayMode-12fbbc/Hero02-Stance-Ground.png) · [Floor 2](Logs/BarricadeAppearancePlayMode-12fbbc/Hero02-Stance-Floor2.png)
- `pwsh -NoProfile -File Tests/Art/Test-Hero02FiringStanceBody.ps1` passed both source and threshold-fit PNG checks, exit 0. Unity 2022.1.24f1 Play Mode passed 22 checks (20 retained and two isolated camera captures), zero failures or skips, exit 0. Using the usual warm runner and absolute output paths, run `Unity.exe -batchmode -projectPath <runner> -runTests -testPlatform PlayMode -assemblyNames "Survive.Hero02Presentation.Tests;Survive.FirstWaveSceneIntegration.Tests;Survive.FirstWaveCombatRestart.Tests" -testResults <runner>/hero02-stance-play.xml -logFile <runner>/hero02-stance-play.log`. [Play Mode results](Logs/BarricadeAppearancePlayMode-12fbbc/hero02-stance-play.xml)

## 2026-12-09 standalone Walker01 sprite

- [Walker01.png](Assets/Features/Enemies/Walker/Frames/Walker01.png) is now the sole imported image in Walker's Frames folder. Its 280 × 396 RGBA crop matches every pixel of the old slice. The full source sheet remains in [ArtReview](ArtReview/Zombies/ZombieSheet01.png). The Unity asset GUID, pivot, pixels per unit, and facing were preserved, and ShelterDefense points at the Single Sprite file ID.
- `pwsh -NoProfile -File Tests/Art/Test-Walker01Sprite.ps1` passed, exit 0. The warm runner Play Mode command under Enemy Folders used the same fixture and scene filters with `-testResults Logs/BarricadeAppearancePlayMode-12fbbc/walker-standalone-play.xml -logFile Logs/BarricadeAppearancePlayMode-12fbbc/walker-standalone-play.log` (absolute output paths). Four tests passed with no failures or skips, exit 0. [Play Mode results](Logs/BarricadeAppearancePlayMode-12fbbc/walker-standalone-play.xml)

## 2026-12-09 enemy folders

- Each enemy has its own Unity folder and keeps animation art in a `Frames` subfolder. Walker's presentation component and existing sprite sheet now live under [Walker](Assets/Features/Enemies/Walker). The move preserved the script GUID, sprite GUID, and Walker01 sprite ID. Shared zombie movement remains under Enemies, and the original multi-enemy sheets remain in [ArtReview](ArtReview/Zombies).
- `pwsh -NoProfile -File Tests/Art/Test-ZombieSourceSheets.ps1` passed all three source sheets, exit 0. Play Mode passed four checks, including the Walker's import and the live shelter fight, with no failures or skips and exit 0. In the warm runner command below, use Play Mode with `-testFilter "Survive.Tests.WalkerPresentation.WalkerPresentationTests;Survive.Tests.FirstWaveSceneIntegration.FirstWaveSceneTests.SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat" -testResults Logs/BarricadeAppearancePlayMode-12fbbc/enemy-folders-play.xml -logFile Logs/BarricadeAppearancePlayMode-12fbbc/enemy-folders-play.log` and resolve output paths to absolute. [Results](Logs/BarricadeAppearancePlayMode-12fbbc/enemy-folders-play.xml)

## 2026-12-09 hero and weapon folders

- Each owner-supplied hero original is under `ArtReview/Heroes/<hero>/<hero>.png`. Hero02 has a Unity folder containing its sprite, prefab, and presentation component. Shared defender attack logic lives in the parent Heroes folder. [Hero sources](ArtReview/Heroes) · [Unity hero](Assets/Features/Heroes/Hero02)
- Each imported weapon uses its own folder under `Assets/Features/Weapons`. StarterRifle has the rifle sprite and a sibling `MuzzleFire` folder for the flash, embers, and smoke. The shared source sheets remain under ArtReview. The moves preserved the existing Unity asset GUIDs. [Unity rifle](Assets/Features/Weapons/StarterRifle) · [Weapon source sheets](ArtReview/Weapons)
- From the repository root, `pwsh -NoProfile -File` with `Tests/Art/Test-HeroSourceSprites.ps1`, `Tests/Art/Test-StarterRifleSprite.ps1`, `Tests/Art/Test-StarterRifleFlashSprites.ps1`, and `Tests/Art/Test-WeaponSourceSheets.ps1` passed 23 hero sources, one rifle, three muzzle frames, and six weapon sheets. Each command exited 0.
- In the warm Unity runner, apply the same asset moves before syncing to avoid duplicate GUIDs. With the Unity command below, Edit Mode `-assemblyNames Survive.Blockout.EditMode.Tests` passed 5/5. Play Mode used `-testFilter` for the `Survive.Tests.Hero02Presentation.Hero02PresentationTests` fixture and three tests in `Survive.Tests.FirstWaveSceneIntegration.FirstWaveSceneTests`: `SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat`, `StarterRifle_PlaysFlashEmberAndSmokeAfterTheFinalShot`, and `Floor2Defender_SeparateActionsRestoreThePostAndBothDefendersFireInWaveTwo`. It passed 5/5. Each run exited 0. [Edit results](Logs/BarricadeAppearancePlayMode-12fbbc/asset-folders-edit.xml) · [Play results](Logs/BarricadeAppearancePlayMode-12fbbc/asset-folders-play.xml)

## 2026-12-09 Floor 2 defender

- After Wave 1, clearing Floor 2 costs 60 coins. The between-attempt HUD then offers a defender for a provisional 50 coins and a separate free assignment. All purchases use the shared wallet. Version-1 JSON preserves the hire and assignment separately, and older saves leave the post vacant.
- The upstairs post reuses the supplied Hero02 and StarterRifle art. The defender appears at the street-facing opening on assignment and acquires targets independently. Combat keeps the ground rifle's existing muzzle effect and plays rifle recoil at both posts.
- The first Play Mode camera capture exposed a room-local Y offset that placed the new defender two floors too high. Correcting the offset put the defender in the Floor 2 opening and within the existing targeting range.
- The warm runner is `Logs/BarricadeAppearancePlayMode-12fbbc`. Sync `Assets` into that runner and use its absolute path for `$runner`. Set `UPM_CACHE_ROOT` to `$runner/UpmCache` and `BEE_STEVEDORE_DEFAULT_CONFIG` to `$runner/Stevedore.conf`. Use Unity 2022.1.24f1 with `-batchmode -projectPath "$runner" -runTests -testPlatform <mode> -assemblyNames "<assemblies>" -testResults "<xml>" -logFile "<log>"`. Add `-nographics` for Edit Mode. The sandboxed Edit Mode launch hit the known Visual Studio integration socket crash. The approved runs use the isolated runner outside the sandbox.
- Before the folder moves, Edit Mode passed 72/72 with exit 0. The selector was `Survive.Blockout.EditMode.Tests;Survive.Hero02Presentation.Tests;Survive.WalkerPresentation.Tests;Survive.RunProgression.Tests;Survive.Persistence.EditMode.Tests;Survive.BarbedWire.Tests;Survive.BarricadeRepair.Tests;Survive.WaveEnemyCounts.Tests`. [Edit results](Logs/BarricadeAppearancePlayMode-12fbbc/floor2-final-edit.xml) · [Edit log](Logs/BarricadeAppearancePlayMode-12fbbc/floor2-final-edit.log)
- Play Mode passed 23/23, including two isolated captures, with exit 0. The selector was `Survive.FirstWaveSceneIntegration.Tests;Survive.FirstWaveCombatRestart.Tests;Survive.Hero02Presentation.Tests;Survive.WalkerPresentation.Tests`. The retained scene regression plays ordinary Wave 1, verifies the separate clear, hire, and assign actions and version-1 saves, then confirms both defenders fire and the six Wave 2 kills pay once each. The 1600 × 720 camera capture confirms the rifle aims through the Floor 2 opening. Physical Android touch and phone-scale HUD readability remain unverified. [Play results](Logs/BarricadeAppearancePlayMode-12fbbc/floor2-final-play.xml) · [Play log](Logs/BarricadeAppearancePlayMode-12fbbc/floor2-final-play.log) · [Floor 2 capture](Logs/BarricadeAppearancePlayMode-12fbbc/Floor2-Aimed.png)

## 2026-12-09 session checkpoint

- **Resume in Unity 2022.1.24f1.** Open [ShelterDefense.unity](Assets/Scenes/ShelterDefense.unity). The approved five-step Tehran shelter is playable with Hero 02, StarterRifle, left-facing Walker 01, and Base and Upgrade01 barricades. The visible height ratio is 100 : 91.56 : 89.62. At the closest Walker stop point, the shot to the standing head clears both barricades by about 0.03 units. The three upper rooms retain blockout rubble.
- **Gameplay.** Wave 1 spawns five Walkers. Wave 2 and later provisionally spawn six. Kills pay 20 coins each. Victory adds 25 coins and advances the wave. Defeat keeps net coins and retries the same wave. Emergency Repair spends 20 coins for up to 25 HP during combat. Clearing Floor 2 costs 60 coins after the first clear. The first permanent barricade upgrade costs 100 coins and adds 25 max HP. Version-1 JSON preserves wallet, wave, room, and upgrade progress.
- **Verification.** Latest Unity runs passed 5 Edit Mode and 18 Play Mode checks, with zero failures or skips. The Play Mode count includes one capture harness. The 16:9 and 20:9 camera captures omit the HUD. The current build's HUD, phone-scale readability, and physical Android touch remain open. [Edit results](Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-edit.xml) · [Play results](Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-play.xml) · [First-shot capture](Logs/BarricadeAppearancePlayMode-12fbbc/Shelter-FirstShot.png)
- **Starter-rifle muzzle effects.** The active scene uses three sprites from row 3 of the owner’s [source sheet](ArtReview/Weapons/WeaponMuzzleEffects.png). The flash, embers, and smoke play for 165 ms from the rifle’s firing pose. The last shot can finish after victory and the effect clears on a new attempt. Combat tuning is unchanged. Android appearance remains unverified. [Flash](Logs/BarricadeAppearancePlayMode-12fbbc/StarterRifle-BrightFlash.png) · [Embers](Logs/BarricadeAppearancePlayMode-12fbbc/StarterRifle-Ember.png) · [Smoke](Logs/BarricadeAppearancePlayMode-12fbbc/StarterRifle-Smoke.png)
- **Handoff.** The lead manages the sessions. Start delegated implementation in fresh context by default, give agents scoped briefs, retain automated regressions, and ask the owner before commissioning new art. Keep full test reports on disk and reuse the isolated Unity runner when appropriate. About 41 GiB was free on C: at this checkpoint after clearing older test caches. [Project instructions](AGENTS.md)

## 2026-12-09 starter rifle muzzle effects

- Prepared the compact bright frame, ember cloud, and final smoke from row 3. The three RGBA sprites share a muzzle pivot and span 0.29–0.38 world units at visible alpha. From the project root, `pwsh -NoProfile -File Tests/Art/Test-StarterRifleFlashSprites.ps1` passed 3/3 with exit 0.
- Unity 2022.1.24f1 Play Mode passed 19/19 with zero failures or skips and exit 0, including one isolated camera capture harness. The retained scene regression checks frame order, the fixed firing pose, victory before smoke clears, and effect cleanup. The Unity editor's local Visual Studio integration socket crashed in the sandbox. The approved retry used the existing isolated runner and passed. [Play Mode results](Logs/BarricadeAppearancePlayMode-12fbbc/rifle-muzzle-play.xml)
- Set `UPM_CACHE_ROOT` and `BEE_STEVEDORE_DEFAULT_CONFIG` to the absolute paths of `UpmCache` and `Stevedore.conf` under `Logs/BarricadeAppearancePlayMode-12fbbc`. From the workspace root, resolve project and output paths to absolute. Runner was `Unity.exe -batchmode -projectPath Logs/BarricadeAppearancePlayMode-12fbbc -runTests -testPlatform PlayMode -assemblyNames "Survive.FirstWaveSceneIntegration.Tests;Survive.FirstWaveCombatRestart.Tests;Survive.Hero02Presentation.Tests;Survive.WalkerPresentation.Tests" -testResults Logs/BarricadeAppearancePlayMode-12fbbc/rifle-muzzle-play.xml -logFile Logs/BarricadeAppearancePlayMode-12fbbc/rifle-muzzle-play-verified.log`.

## 2026-12-09 five-step shelter and first fight

- The playable [ShelterDefense scene](Assets/Scenes/ShelterDefense.unity) now uses the approved five-step Tehran shelter and supplied Hero02 defender prefab, StarterRifle, Walker01, and Base and Upgrade01 barricades. The imported shelter PNG is byte-identical to the approved art. The defender stands on the raised threshold, and the approaching Walker mirrors left through SpriteRenderer Flip X. Three upper rooms retain their visible blockout rubble and Floor 2 keeps its tap and purchase behavior.
- Visible heights measured from half-alpha artwork pixels are 1.139 units for Hero02, 1.043 for both barricades, and 1.021 for Walker01. The measured ratio is 100 : 91.56 : 89.62. The rifle aims at the standing Walker's head and clears each barricade's half-alpha silhouette by about 0.03 units at the closest stop point. Range and nearest-target selection use the existing combat origin and targeting offset. Shots show recoil and a muzzle flash. Walkers step, strike on arrival, and fade on death. Rewards and victory resolve without waiting for the death animation.
- Unity 2022.1.24f1 passed 5 Edit Mode and 18 Play Mode checks, with zero failures or skips and exit 0 for each. The 18 include ten retained scene checks, two combat restart, two Hero02, three Walker presentation, and one isolated camera capture harness. Scene checks cover both barricade outlines, the height ratios, Flip X, strike and death presentation, ordinary Wave 1, coins, retry, and room clearing. The first sandboxed launch hit a Visual Studio integration socket crash. The approved isolated runs completed. [Edit results](Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-edit.xml) · [Play results](Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-play.xml)
- Set `UPM_CACHE_ROOT` and `BEE_STEVEDORE_DEFAULT_CONFIG` to the absolute paths of `UpmCache` and `Stevedore.conf` under `Logs/BarricadeAppearancePlayMode-12fbbc`. From the workspace root, resolve project and output paths to absolute. Edit runner was `Unity.exe -batchmode -nographics -projectPath Logs/BarricadeAppearancePlayMode-12fbbc -runTests -testPlatform EditMode -assemblyNames "Survive.Blockout.EditMode.Tests;Survive.Hero02Presentation.Tests;Survive.WalkerPresentation.Tests" -testResults Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-edit.xml -logFile Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-edit.log`. Play runner was `Unity.exe -batchmode -projectPath Logs/BarricadeAppearancePlayMode-12fbbc -runTests -testPlatform PlayMode -assemblyNames "Survive.FirstWaveSceneIntegration.Tests;Survive.FirstWaveCombatRestart.Tests;Survive.Hero02Presentation.Tests;Survive.WalkerPresentation.Tests" -testResults Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-play.xml -logFile Logs/BarricadeAppearancePlayMode-12fbbc/shelter-final-play.log`.
- Reviewed the Unity camera at 1280 × 720 before play and 1600 × 720 during the first shot with Upgrade01. The camera images omit the IMGUI HUD. Android touch and phone-scale readability remain unverified. [16:9 shelter](Logs/BarricadeAppearancePlayMode-12fbbc/Shelter-FiveStep.png) · [20:9 first shot](Logs/BarricadeAppearancePlayMode-12fbbc/Shelter-FirstShot.png)

## 2026-12-09 owner-supplied muzzle effects

- Archived the supplied 1536 × 1024 RGBA PNG byte-for-byte. The sheet includes eight rows of game sprites and illustrated flash-to-smoke sequences. Frame isolation is pending. [Muzzle effects sheet](ArtReview/Weapons/WeaponMuzzleEffects.png)
- From the repository root, `pwsh -NoProfile -File Tests/Art/Test-WeaponSourceSheets.ps1` passed all six source sheets with exit 0. The test verifies SHA-256, PNG decoding and dimensions, alpha channel, and a fully transparent top-left pixel.

## 2026-12-08 delegation context

- The owner approved fresh context for delegated implementation by default. Provide a focused brief and restore full chat context when the task depends on it. Summarize tool output and retain full logs when practical. Preserve implementation quality, Android runtime performance, and existing verification requirements. [Project instructions](AGENTS.md)

## 2026-12-08 session checkpoint

- **Playable scene.** Open [ShelterDefense.unity](Assets/Scenes/ShelterDefense.unity) in Unity 2022.1.24f1. Wave 1 spawns five basic zombies. Wave 2 and later provisionally spawn six. Kills pay 20 coins each. Victory awards a 25-coin prototype bonus and advances the wave. Defeat keeps the net wallet and retries the same wave. Clearing Floor 2 costs 60 coins after the first clear. Version-1 JSON persists the wallet, wave, rooms, and optional permanent upgrade ownership.
- **Spend options.** Emergency Repair costs 20 coins for up to 25 current HP during an attempt. The one-time barricade upgrade costs 100 coins for +25 maximum HP, and switches Base to the first distinct Upgrade01 on purchase and reload. The former Barbed Wire label describes the original feature. The integrated Upgrade01 depicts reinforced metal, and wire appears later on the supplied sheet. There are ten sprite levels total, Base plus Upgrade01–09. The Base duplicate from the first sheet tile was archived. Upgrade02–09 are art assets only.
- **Art and verification.** The playable scene remains a blockout with the new barricade sprites. The approved staged shelter is a pure side profile with tall upper firing windows matching the left openings and five exterior steps. Latest desktop Unity runs passed 10 Play Mode tests, including the screenshot harness and nine retained tests, and five Edit Mode tests, with zero failures or skips. [Staged shelter](ArtReview/ShelterCutaway-TallOpenings-FiveSteps-v1.png) · [Play Mode results](Logs/BarricadeAppearancePlayMode-12fbbc/final-path-play-results.xml) · [Edit Mode results](Logs/BarricadeAppearancePlayMode-12fbbc/final-path-edit-results.xml)
- **Open checks.** The owner previously reported successful Redmi smoke and Emergency Repair playtests. Physical Android and UI checks for the latest barricade remain open, as does the roughly 0.37-unit foot gap at the current enemy stop point. Verify the latest barricade on the phone and plan staged art or level integration as the owner directs.
- **Working agreement.** The lead coordinates and delegates, each implementation task includes source-controlled automated tests, and decisions and verification go in this log. Delegated chats route approvals through the lead. Ask the owner for a suitable asset before commissioning new art. The owner makes final decisions. [Project instructions](AGENTS.md)

## 2026-12-08 owner-supplied zombie art

- Archived three original PNG sheets byte-for-byte in submission order, with ten labeled designs per sheet and 30 art candidates total. Sheet 01 has an alpha channel. Sheets 02 and 03 have flattened black backgrounds that will need removal when preparing transparent sprites. [Zombie art sources](ArtReview/Zombies)
- From the repository root, `pwsh -NoProfile -File Tests/Art/Test-ZombieSourceSheets.ps1` passed all three sheets with exit 0. It verified SHA-256, PNG decoding, 1774 × 887 dimensions, alpha channel presence or absence, and the expected top-left pixel. Sprite extraction, animation, and Unity import are pending.
- Preserve the original facing in the source art. The owner chose to mirror left or right in Unity using `SpriteRenderer.flipX` (Flip X in the Inspector). Verify facing in the gameplay scene when the sprites are integrated.

## 2026-12-08 owner-supplied hero art

- Archived 23 source PNGs byte-for-byte in submission order. The first 20 are `Hero01.png` through `Hero20.png`. The three heroes the owner labeled legendary are `Legendary01.png` through `Legendary03.png`. [Hero art sources](ArtReview/Heroes)
- From the repository root, `pwsh -NoProfile -File Tests/Art/Test-HeroSourceSprites.ps1` passed all 23 sprites with exit 0. It verified SHA-256, PNG decoding, 1024 × 1536 dimensions, alpha channel, and eight perimeter samples per sprite with alpha at most 2 out of 255. Hero selection, animation, and Unity import are pending.

## 2026-12-08 owner-supplied weapon art

- Archived four byte-identical transparent PNG source sheets with 14 right-facing weapon drawings in total. The sheets contain two rifles, a pump shotgun and lever-action long gun, five mixed handguns and long guns, and five rifles or carbines. [Rifles](ArtReview/Weapons/Rifles.png) · [Shotgun and lever action](ArtReview/Weapons/ShotgunAndLeverAction.png) · [Handguns and long guns](ArtReview/Weapons/HandgunsAndLongGuns.png) · [Carbine and rifles](ArtReview/Weapons/CarbineAndRifles.png)
- Archived the owner's fifth sheet, labeled legendary, byte-for-byte. It contains five designs, bringing the weapon art inventory to 19 drawings. [Legendary weapons](ArtReview/Weapons/LegendaryWeapons.png)
- From the repository root, `pwsh -NoProfile -File Tests/Art/Test-WeaponSourceSheets.ps1` passed all five sheets with exit 0. It verified SHA-256, PNG decoding and dimensions, alpha channel, and transparent top-left pixels. Sprite extraction and Unity fitting remain pending.

## 2026-12-08 owner-first asset workflow

- Before generating a game model, sprite, or artwork, the lead describes the needed asset and asks whether the owner already has one. Use the supplied asset when available. If the owner says they do not have it, delegate generation to a dedicated art chat with the existing review and automated test requirements. Delegated chats route asset needs through the lead. Work on already supplied assets can proceed. [Project instructions](AGENTS.md)

## Supplied barricade progression art

- Imported the owner's separate level-zero PNG byte-for-byte as [Base.png](Assets/Features/Shelter/Art/Barricade/Base.png) and preserved a byte-identical [original sheet](ArtReview/Barricade-UserUpgradeSheet.png) outside Unity Assets. The owner clarified that the top-left tile duplicates Base, so there are ten levels total. Archived the [duplicate tile](ArtReview/Barricade-UserDuplicate/DuplicateBaseSheetTile.png) with its metadata outside Unity Assets and shifted the other tiles down one number without changing their PNG or metadata bytes. The top row's second through fifth tiles are Upgrade01–04. The bottom row is Upgrade05–09, and Upgrade09 keeps its wider supports.
- The ten Unity imports use Single Sprite, Full Rect, distinct asset GUIDs, and pivots at the concrete stem center and visible foot baseline. Base uses 360 PPU and the upgrades use 100 PPU at the shared uniform scene scale. Base's bottom-origin pixel pivot is (512, 66). Corrected Upgrade01 uses (106, 5) and retains GUID `cbed783cf5a148a980acf3ff3beaed6c`. No scene or gameplay files were edited by the art import task.
- Inspected the [labeled contact sheet](ArtReview/Barricade-UserUpgradeContactSheet.png) over colored backgrounds. The black matte was removed only where connected to the crop exterior, with a low-luminance fringe ramp. Interior near-black art and the visible glow cores remain. Extremely dark outer glow and some black antialiasing thin at the edges because those pixels were already flattened into the RGB black sheet.
- `pwsh -NoProfile -File Tests/Art/Test-BarricadeUserSprites.ps1` passed all 10 assets with exit 0. It verified source hashes, exact active names and preserved GUIDs, Upgrade01's exact hash, PNG dimensions, source region pixel correspondence, transparent borders, and feet and stem pivots.
- Unity 2022.1.24f1 independently imported all 10 as individual Sprites with expected dimensions, PPU, foot pivots, and unique GUIDs, exit 0. Set `UPM_CACHE_ROOT` to the absolute path of `Logs/BarricadeUserSpriteImport/UpmCache` and `BEE_STEVEDORE_DEFAULT_CONFIG` to the absolute path of `Logs/BarricadeUserSpriteImport/Stevedore.conf`, then run `Unity.exe -batchmode -nographics -quit -projectPath Logs/BarricadeUserSpriteImport -executeMethod VerifyBarricadeUserImports.Run -logFile Logs/BarricadeUserSpriteImport/unity-import-ten-levels.log`. [Import log](Logs/BarricadeUserSpriteImport/unity-import-ten-levels.log)

## 2026-12-08 owner-supplied barricade sprites

- **Scene integration** (`01a2527f-698c-77b3-b83a-a20102dcc8da`) uses the exact supplied Base and the first distinct upgrade from the second sheet tile, keeping Upgrade01's existing GUID. Existing ownership switches the displayed sprite exclusively on purchase and reload. The purchase costs 100 coins and adds 25 maximum HP. Upgrade02 through Upgrade09 are reserved for later. [Base capture](Logs/BarricadeAppearancePlayMode-12fbbc/Barricade-Base.png) · [Upgrade01 capture](Logs/BarricadeAppearancePlayMode-12fbbc/Barricade-Upgrade01.png)
- Unity 2022.1.24f1 passed 10 isolated Play Mode tests, nine retained and one screenshot harness, and five Edit Mode tests, with zero failures or skips. The existing enemy stop point leaves about 0.37 world units between the feet and the barricade. Android verification remains pending. [Play Mode results](Logs/BarricadeAppearancePlayMode-12fbbc/corrected-play-results.xml) · [Edit Mode results](Logs/BarricadeAppearancePlayMode-12fbbc/corrected-edit-results.xml)
- Set `UPM_CACHE_ROOT` and `BEE_STEVEDORE_DEFAULT_CONFIG` to the absolute paths of `UpmCache` and `Stevedore.conf` in `Logs/BarricadeAppearancePlayMode-12fbbc`. From the workspace root run `Unity.exe -batchmode -projectPath Logs/BarricadeAppearancePlayMode-12fbbc -runTests -testPlatform PlayMode -assemblyNames Survive.FirstWaveSceneIntegration.Tests -testResults Logs/BarricadeAppearancePlayMode-12fbbc/corrected-play-results.xml -logFile Logs/BarricadeAppearancePlayMode-12fbbc/corrected-unity-playmode.log`.
- The Edit Mode runner is `Unity.exe -batchmode -nographics -projectPath Logs/BarricadeAppearancePlayMode-12fbbc -runTests -testPlatform EditMode -assemblyNames Survive.Blockout.EditMode.Tests -testResults Logs/BarricadeAppearancePlayMode-12fbbc/corrected-edit-results.xml -logFile Logs/BarricadeAppearancePlayMode-12fbbc/corrected-unity-editmode.log`.

## 2026-12-08 Barbed Wire upgrade

- The owner approved Barbed Wire atop the flat side-profile barricade as a one-time permanent upgrade and specified that the wire must not interfere with shots. Prototype tuning is 100 coins for +25 maximum barricade HP, purchasable between attempts, including after defeat. The wire is visual and has no collision or aiming behavior.
- Ownership is saved with the wallet in the same version-1 snapshot as an optional boolean. Earlier saves default to unowned. The overlay is integrated into the playable blockout scene. The five-step entrance art is staged separately.
- **Purchase and health rules** (`01a2527f-3bf5-7562-9461-8debbd844556`) passed 24 Unity 2022.1.24f1 Edit Mode tests, including 11 wire, six progression, and seven repair checks. [Results](Logs/BarbedWireVerification-71fa4a/results.xml)
- Set `UPM_CACHE_ROOT` to the absolute path of `Logs/WaveEnemyCountsUnity-a795ef/UpmCache`. From the workspace root run `Unity.exe -batchmode -nographics -projectPath Logs/BarbedWireVerification-71fa4a -runTests -testPlatform EditMode -assemblyNames "Survive.BarbedWire.Tests;Survive.RunProgression.Tests;Survive.BarricadeRepair.Tests" -testResults Logs/BarbedWireVerification-71fa4a/results.xml -logFile Logs/BarbedWireVerification-71fa4a/unity-verified.log`.
- **Save ownership** (`01a2527f-9498-7431-ac32-a8a14cb0bfe1`) passed 21 Unity 2022.1.24f1 Edit Mode tests for persistence and regression coverage. [Results](Logs/BarbedWirePersistence-Isolated-b81a/results.xml)
- From the workspace root run `Unity.exe -batchmode -nographics -projectPath Logs/BarbedWirePersistence-Isolated-b81a -runTests -testPlatform EditMode -testFilter Survive.Persistence.Tests.ProgressStoreTests -testResults Logs/BarbedWirePersistence-Isolated-b81a/results.xml -logFile Logs/BarbedWirePersistence-Isolated-b81a/unity-final.log`.
- **Side-view wire art** (`01a2527f-bb5c-7080-8c5f-64eff4b8628e`) delivered the transparent overlay. From the workspace root, `pwsh -NoProfile -File ArtReview/Test-BarricadeBarbedWire.ps1` passed five checks. [Preview](ArtReview/BarricadeBarbedWire-v1-Preview.png)
- **Scene integration** (`01a2527f-698c-77b3-b83a-a20102dcc8da`) passed nine Unity 2022.1.24f1 Play Mode tests. Coverage includes legacy ownership default, the one-time 100-coin fee, 125 maximum HP after retry and reload, a visible wire sprite with no collider, aim and early hits, and Emergency Repair regressions. [Results](Logs/BarbedWireScenePlayMode-e3e167/results.xml)
- Set `UPM_CACHE_ROOT` and `BEE_STEVEDORE_DEFAULT_CONFIG` to the absolute paths of `UpmCache` and `Stevedore.conf` in `Logs/BarbedWireScenePlayMode-e3e167`. From the workspace root run `Unity.exe -batchmode -projectPath Logs/BarbedWireScenePlayMode-e3e167 -runTests -testPlatform PlayMode -assemblyNames Survive.FirstWaveSceneIntegration.Tests -testResults Logs/BarbedWireScenePlayMode-e3e167/results.xml -logFile Logs/BarbedWireScenePlayMode-e3e167/unity-playmode.log`.
- The three Unity runs had zero failures or skips. Physical phone touch and direct interaction with the rendered IMGUI button remain unverified.

## 2026-12-08 flat side-profile barricade

- The owner approved a flat side-profile barricade to match the five-step shelter, superseding the angled v4 projection. Built-in ImageGen used the accepted shelter and v4 concrete material with a compact profile reference. The first render was too wide for the target height. The staged [single-plane sprite](ArtReview/StreetBarricade-SideView-v1.png) has a level crown and foot, tapered silhouette, and two worn orange stripes on its right side. It has no projecting ornaments or visible top or end face. Previous candidates and Unity files were preserved.
- The [clean composition](ArtReview/StreetBarricade-SideView-v1-Preview.png) and [measured aim guide](ArtReview/StreetBarricade-SideView-v1-AimGuide.png) use the five-step prototype at 66 px per unit and a 33 px (0.50-unit) floor rise. The 1.295 × 0.685-unit barricade begins 5 px past the final tread. Its right silhouette edge meets the closest zombie's leading hand at the modeled contact height. The modeled muzzle is x584, y525. The shot to the closest zombie torso clears every visible sprite column at alpha ≥128 by at least 7.7 px (0.117 units). The preview uses idle defender art and a modeled muzzle. The zombie's head extends over the barrier in the idle pose. Gameplay collision and Unity placement remain unverified.
- `pwsh -NoProfile -File Tests/Art/Test-StreetBarricade-SideView-v1.ps1` passed both the PNG and placement checks with exit 0. The sprite decoded at 1681 × 935 with a transparent exterior, level central crown and contact base, and a 1465 × 775 visible alpha box.

## 2026-12-08 raised entrance concept

- The owner requested a raised entrance, compact two-step stoop, and a taller barricade, then supplied a layout sketch (`codex-clipboard-86ebc7e3-11bc-472e-930b-d5764c072a89.png`) placing the defender at the threshold and the barricade directly outside the steps. Created the [clean raised-entrance concept](ArtReview/RaisedEntrance-Prototype.png) with built-in ImageGen and inspected the [separate aim guide](ArtReview/RaisedEntrance-Prototype-AimGuide.png). The drawn muzzle-to-torso line descends to the street-level zombie and clears both loops. The near barricade foot and zombie share the street baseline. The upper barricade edge retains the shallow down-right direction. The concept shows two exterior treads plus a threshold lip. Its barricade is broader than the target proportions, and ground shading makes the projected lower edge read flatter than v4. The mockup is illustrative.
- The proposed scene dimensions remain a 0.50-unit floor lift and 0.70-unit barricade height including loops, yielding 1.280 units in width when scaling the existing v4 evenly. As a separate static check using the v4 alpha silhouette, the current barricade center and the existing zombie stop point, raising the aim pivot by 0.50 units gives about 0.229 units of minimum clearance to the taller silhouette. This check uses the current scene x-positions. The image shows a concept placement immediately outside the stoop.
- Ran `pwsh -NoProfile -File Tests/Art/Test-RaisedEntrancePrototype.ps1`. The unmarked 1672 × 941 PNG passed decode, wide-frame, opaque sample-grid, and visual-content checks with exit 0. Existing sprites and Unity scene files were preserved.

## 2026-12-08 barricade v4 placement and shot clearance

- The owner accepted the v4 angle and asked to size it below the standing ground-floor defender’s shot line. Reused the validated v4 PNG with uniform scale and matched the blockout footing’s 0.920-unit width. The measured alpha box (x 199–1469, y 119–813) gives 0.503 units of visible height, including the loops. Place the visible box at x −0.170 to +0.750 with its near foot at y −3.510. With the untrimmed 1629 × 965 PNG, 100 pixels per unit, a centered pivot, and Full Rect, use uniform scale 0.072384 and world center (0.2755, −3.2700). This preserves the accepted 12.6° crown and 11.8° base.
- The scene pivot is (−2.330, −2.640) and the stationary zombie torso target is (1.575, −2.890). Targets stay at that height as their torso x approaches from the 6-unit range edge at x 3.665. The stop-point line is the lowest at every x across the barricade span. Its lowest point over the full visible bounding box leaves 0.170 world units of conservative clearance, about 6 px in the 800 × 360 camera framing. The barricade remains about 1.195 units outside the blockout floor edge and retains the original footing span. The idle art leaves separation between the stopped zombie and the barricade. Attack-pose contact remains a later placement/animation check.
- Compared the candidate defender and zombie at the scene’s approximate blockout heights, 1.16 and 1.05 units, in the [clean phone preview](ArtReview/StreetBarricade-v4-SizingPhone.png) and [enlarged guide](ArtReview/StreetBarricade-v4-SizingGuide.png). The painted shelter was fitted to the blockout floor width. The pose art is illustrative and the aim and stop landmarks come from the serialized scene. Verified the sizing statically against the scene and runtime targeting rule. Unity import and Play Mode verification remain pending. No scene changes or new sprite pixels were needed.
- Both checks passed with exit 0. Run `pwsh -NoProfile -File Tests/Art/Test-StreetBarricade-v2.ps1 -Candidate StreetBarricade-v4.png` for PNG validation and `pwsh -NoProfile -File Tests/Art/Test-StreetBarricade-v4-Placement.ps1` for the preview envelope, stop point, and lowest aiming line across all in-range right-side targets.

## 2026-12-08 barricade v4 doorway angle

- The owner confirmed v3 was too steep and supplied a new annotation (`codex-clipboard-90778744-9391-423b-943f-f69da5272727.png`). Its doorway guide from (235, 325) to (883, 466) is +0.218 screen dy/dx, or 12.3° down-right. The nearly horizontal red line is the street baseline. This supersedes the earlier red sketch angle.
- Used built-in ImageGen with the updated annotation and a geometric reference diagram to stage [StreetBarricade-v4.png](ArtReview/StreetBarricade-v4.png). Native pixel samples on the upper front bevel from (320, 228) to (1300, 447) and the base silhouette from (300, 586) to (1300, 795) yield **12.6°** and **11.8°** respectively. Both are within the requested 11–14° band. The upright loops and orange screen-right cap remain visible. Minor red fringe specks are visible at native size, while the enlarged scene crop does not show them.
- Inspected the [unmarked doorway preview](ArtReview/StreetBarricade-v4-Doorway.png) and the [annotated comparison](ArtReview/StreetBarricade-v4-DoorwayAnnotated.png) with equal 108-pixel horizontal runs. Both use the same staged shelter crop and a 26 px gameplay footprint enlarged sixfold. Preserved v3. V4 remains outside Unity Assets.
- `pwsh -NoProfile -File Tests/Art/Test-StreetBarricade-v2.ps1 -Candidate StreetBarricade-v4.png` passed with exit 0. The v4 PNG decodes at 1629 × 965 with alpha, 511,241 solid pixels, 1,032,435 fully transparent pixels, and exterior border alpha at most 1 of 255.

## 2026-12-07 barricade perspective revision

- The owner identified a perspective mismatch between the shelter and barricade. **Survive · Barricade perspective revision** (`01a251d4-df69-79e2-9abe-477d89ae7a3f`) will produce a separate v2 using the existing shelter as its perspective reference and preserving the right-facing impact face. Its assignment includes a phone-scale comparison and a retained PNG test.
- Generated [StreetBarricade-v2.png](ArtReview/StreetBarricade-v2.png) with built-in ImageGen. The long edges now run level with the shelter slabs, the top is shallow, and orange paint wraps onto a narrow screen-right impact end. The [before/after preview](ArtReview/StreetBarricade-Comparison.png) uses two 800 × 360 panels with the same barricade footprint and ground height. At the 26 px footprint the new silhouette is about 10 px tall, and the right-end cue is subtle. The v1 sprite is retained. The candidate remains outside Unity Assets for art review.
- `pwsh -NoProfile -File Tests/Art/Test-StreetBarricade-v2.ps1` passed with exit 0. The PNG decodes at 1983 × 793 with alpha, 917,315 solid pixels, 598,611 fully transparent pixels, and exterior border alpha at most 1 of 255. The initial strict border check found 160 border pixels with alpha 1. The test allows that nearly invisible residue while still rejecting visible artwork at the canvas edge.
- The owner clarified that the camera looks from inside the shelter toward the street, using the inside of the ground-floor right doorway and the upper opening reveals as references. The defender-facing rear should dominate and the zombie-facing impact plane should point to screen right and be mostly occluded. Replaced the first v2 render with a new ImageGen render at the same staging path and refreshed the comparison. The rear is unpainted gray with a shallow top, level feet, and a small orange wrap on the right bevel. At a matched footprint of 26 px, the new silhouette is about 13 px tall and the orange edge is barely visible. The top reads almost as a straight elevation at phone scale.
- Reran `pwsh -NoProfile -File Tests/Art/Test-StreetBarricade-v2.ps1` on the replacement. It passed with exit 0 at 1610 × 977, with 908,627 solid pixels, 618,344 fully transparent pixels, and exterior alpha at most 1 of 255. The replacement remains staged outside Unity Assets.
- The owner rejected v2 as too front-on. The latest red doorway sketch (`codex-clipboard-b0a02504-819b-4f52-93ea-56297374007b.png`) establishes the projection. The long edges fall down-right from the far upper-left end to the near lower-right cap, and world verticals remain upright. Earlier ImageGen drafts were discarded for a halo, extra visible end, or slopes shallower than the sketch. [Staged v3](ArtReview/StreetBarricade-v3.png) has a crown slope of about 0.69, or 35°, against about 0.63, or 32°, for the sketch’s doorway guide. The two guides are approximately parallel. The lower-right end cap retains the orange attack-side marking. At the 26 px phone footprint the new sprite is about 30 px tall.
- [Enlarged doorway comparison](ArtReview/StreetBarricade-v3-Doorway.png), [separate transparent guides](ArtReview/StreetBarricade-v3-DoorwayGuides.png), and [unmarked phone crop](ArtReview/StreetBarricade-v3-PhoneCrop.png) were visually inspected against the existing ground-floor opening. The doorway guide represents the owner’s drawn axis. The near foot shares the old placement baseline, and the far foot is higher in projection. V2 was preserved, and no Unity assets or scene files were changed.
- `pwsh -NoProfile -File Tests/Art/Test-StreetBarricade-v2.ps1 -Candidate StreetBarricade-v3.png` passed with exit 0. The v3 PNG decodes at 1261 × 1247 with alpha, 539,773 solid pixels, 1,009,334 fully transparent pixels, and exterior border alpha at most 1 of 255. The validator also passed with its default v2 argument.

## 2026-12-07 Wave 2 tuning

- The owner approved keeping five basic zombies in Wave 1 and adding a sixth in Wave 2. Later waves provisionally use six until dedicated tuning is available. The basic zombie keeps its current stats and 20-coin payout. The owner requested two implementation chats with automated tests.
- **Survive · Wave 2 spawn tuning and unit tests** (`01a251d0-9f59-76c3-b09b-83ef009da92a`) delivered the two serialized spawn counts and count-selection tests. Unity 2022.1.24f1 passed all eight Edit Mode tests and both combat restart Play Mode tests with zero failures or skips. [Edit Mode results](Logs/WaveEnemyCountsUnity-a795ef/edit.xml) · [Play Mode results](Logs/WaveEnemyCountsUnity-a795ef/play.xml)
- For both runs, set `UPM_CACHE_ROOT` to the absolute path of `Logs/WaveEnemyCountsUnity-a795ef/UpmCache`. From the workspace root, the Edit Mode runner is `Unity.exe -batchmode -nographics -projectPath Logs/WaveEnemyCountsUnity-a795ef -runTests -testPlatform EditMode -assemblyNames Survive.WaveEnemyCounts.Tests -testResults Logs/WaveEnemyCountsUnity-a795ef/edit.xml -logFile Logs/WaveEnemyCountsUnity-a795ef/edit-verified.log`.
- The restart Play Mode runner is `Unity.exe -batchmode -projectPath Logs/WaveEnemyCountsUnity-a795ef -runTests -testPlatform PlayMode -assemblyNames Survive.FirstWaveCombatRestart.Tests -testResults Logs/WaveEnemyCountsUnity-a795ef/play.xml -logFile Logs/WaveEnemyCountsUnity-a795ef/play-verified.log`.
- **Survive · Wave 2 scene wiring and regression tests** (`01a251d0-45e6-7851-8a36-113ec7950242`) completed scene wiring. Unity 2022.1.24f1 Play Mode passed all eight tests with zero failures or skips. The suite verified five credited Wave 1 kills and six actual Wave 2 spawns through Next Wave, Retry, and Start after restoring a save. Android and direct HUD interaction remain unverified. [Test results](Logs/WaveTwoSceneIntegration-a251d0/results.xml)
- Set `UPM_CACHE_ROOT` to the absolute path of `Logs/WaveTwoSceneIntegration-a251d0/UpmCache`. From the workspace root, run `Unity.exe -batchmode -projectPath Logs/WaveTwoSceneIntegration-a251d0 -runTests -testPlatform PlayMode -assemblyNames Survive.FirstWaveSceneIntegration.Tests -testResults Logs/WaveTwoSceneIntegration-a251d0/results.xml -logFile Logs/WaveTwoSceneIntegration-a251d0/unity.log`.
- **Provisional balance observation.** One default-tuning Wave 2 run per condition ended in defeat at 0 HP and 185 coins. The run without repair credited three kills. The run with one Emergency Repair paid 20 coins to restore 25 HP when the barricade was at 68 HP and credited four kills.

## 2026-12-07 landscape art review

- Reviewed three staged sprites against the approved concept in an illustrative 800 × 360 layout, using the existing blockout render for approximate proportions. The preview shows the same sizes against the Tehran dusk candidate and a flat palette. [Phone-scale preview](Logs/PhoneScaleArtReview.png)
- **Shelter.** Proceed to alignment review. All four stories and the three right-side openings are readable. Align the future room tap areas, defender positions, and rubble to the finished artwork as part of placement.
- **Barricade.** Proceed to placement review. The orange-striped face points toward the approach on the right, and the prop reads at 27 px high. Check that the barrier spans the lane at its final size and placement.
- **Basic zombie.** Revise the contrast before final approval. The left-facing hunch reads on the flat backdrop at 38 px high. The torso and legs blend with the detailed dusk backdrop. Check brighter edge lighting or a quieter background strip behind the approach.
- Ran `pwsh -NoProfile -File` from the workspace for `Tests/Art/Test-ShelterCutawayCandidate.ps1`, `Tests/Art/Test-StreetBarricade-v1.ps1`, and `Tests/Art/Test-BasicZombieCandidate.ps1`. All three PNG checks passed with exit 0. Final Unity placement, animation, and physical phone readability remain unverified.

## 2026-12-07 Emergency Repair

- The owner approved Emergency Repair as the first paid ability during an active wave and requested two implementation chats with automated tests. The prototype uses serialized tuning of 20 coins to restore up to 25 barricade HP, repeatable while eligible.
- **Survive · Emergency Repair health rules** (`01a251b0-7d22-7611-ae5d-672722a0a6e8`) implemented valid, clamped, and rejected repairs. All seven retained Edit Mode tests passed with zero failures or skips. [Test results](Logs/BarricadeRepairEditMode-c6de91/results.xml)
- The health test command from the workspace root is `Unity.exe -batchmode -nographics -projectPath Logs/BarricadeRepairEditMode-c6de91 -runTests -testPlatform EditMode -testFilter Survive.Tests.BarricadeRepair.BarricadeRepairTests -testResults Logs/BarricadeRepairEditMode-c6de91/results.xml -logFile Logs/BarricadeRepairEditMode-c6de91/unity-approved.log`.
- **Survive · Emergency Repair button and spending** (`01a251b0-b6b8-7811-8857-2c64c53026fd`) integrated the HUD, active-wave eligibility, and spending on successful repair. The existing scene uses controller defaults. All six Play Mode tests passed with zero failures or skips, covering the repair fee, rejected attempts, wallet persistence, and four existing regressions. [Test results](Logs/EmergencyRepairWarmPlayMode-ab8954ef/results.xml)
- For Play Mode, set `UPM_CACHE_ROOT` to the absolute path of `Logs/EmergencyRepairWarmPlayMode-ab8954ef/UpmCache`. From the workspace root run `Unity.exe -batchmode -projectPath Logs/EmergencyRepairWarmPlayMode-ab8954ef -runTests -testPlatform PlayMode -assemblyNames Survive.FirstWaveSceneIntegration.Tests -testResults Logs/EmergencyRepairWarmPlayMode-ab8954ef/results.xml -logFile Logs/EmergencyRepairWarmPlayMode-ab8954ef/unity-verified.log`.
- The owner reported a successful Emergency Repair playtest. The platform and individual checks were unspecified. The automated tests exercised repair behavior through gameplay APIs, and rendered HUD and Android touch verification remain open.

## 2026-12-07 Redmi phone test

- The owner reported that the Android build ran successfully on their Redmi after Unity Build And Run with ShelterDefense as scene 0. The test checklist covered Wave 1, tapping Floor 2, and force-stopping and reopening the app. The owner reported overall success. Individual coin totals, save and reload results, and HUD observations were unrecorded.

## 2026-12-07 Android toolchain check

- Corrected the JDK after an interactive Android build reported “JDK not found.” The earlier batch check verified path resolution only. The installed 2022.1.24f1 editor expects Java 8, although Unity's release metadata advertised Java 11. Installed Unity's Windows OpenJDK 8u172 in the default `AndroidPlayer/OpenJDK` folder, preserved Java 11 in `AndroidPlayer/OpenJDK-11.0.14.1`, and restored the recommended JDK selection in **Edit > Preferences > External Tools**. Java and Javac reported 1.8, and Unity's missing-JDK warning cleared in the open editor. The Redmi test above followed this correction.

- Follow-up on network usage confirmed that an alternate NDK retry continued after installation and downloaded a redundant 1.11 GB archive. That download has exited. No remaining setup downloads were observed.

- Installed Android Build Support into the existing Unity 2022.1.24f1 editor using Unity's signed installer. Installed OpenJDK 11.0.14.1+1, NDK r21d (21.3.6528147), Android SDK platforms 29 and 30, Build Tools 30.0.2, Platform-Tools 30.0.4, and Command-line Tools 2.1 into Unity's default folders. Java, ADB, AAPT2, and Clang ran successfully. Unity batch mode on an isolated copy of Survive with `-buildTarget Android -executeMethod AndroidToolchainCheck.Verify -quit` resolved the installed JDK, SDK, and NDK paths and exited with code 0. APK generation and phone testing followed the toolchain check. [Verification log](Logs/AndroidModules-2022.1.24f1/unity-toolchain-verification.log)

- Before setup, the Windows Unity 2022.1.24f1 installation lacked Android Build Support. The Desktop files included legacy SDK Tools 26.1.1 and separate Platform-Tools 37.0.3, with no SDK platform or build-tools package. The Desktop NDK archive and `C:\Android\ndk` were both r16b. The downloaded JDK archive targeted Linux x64. The Desktop files were left in place.

## 2026-12-07 approved wave progression and economy

- **Coins and upgrades.** Every attempt awards type-based coins immediately on a zombie kill. The same wallet funds special abilities during combat and upgrades or room clearing when available. Defeat preserves the net wallet after earnings and spending, and the player can retry the same wave indefinitely.
- **Wave clear.** Award a configurable bonus once for a wave’s first clear. Unlock the next wave and offer an upgrade window before starting it. This supersedes the original zero-coin victory rule. The current 25-coin clear bonus is prototype tuning. Final wave content, bonus values, and concrete ability and upgrade designs remain pending.
- **On-device progress.** Save versioned JSON with the net wallet, wave progression, and purchased upgrades or cleared rooms as those systems become available. On relaunch, restart any interrupted attempt from durable progress. Commit the clear bonus and wave advance together, and commit purchase spending and the associated unlock together.
- **Implementation and tests.** All four delegated deliverables have desktop Unity test results. Across the separate runs, 28 distinct tests passed with no failures or skips: 6 progression, 16 persistence, 2 combat restart, and 4 scene integration. The combat restart run also ran the four scene tests. The owner subsequently reported a successful Redmi test.
  - **Wave progression and coin rules** (`01a25136-edc0-75a0-a5af-1429c41b1521`). Delivered [RunProgression.cs](Assets/Features/Waves/RunProgression.cs) and retained [unit tests](Assets/Tests/RunProgression/RunProgressionTests.cs) covering explicit start and resolution, defeat and same-wave retry coins, spending, one-time bonus and advance, room purchase, and restoration. Unity 2022.1.24f1 isolated Edit Mode reported 6 passed, 0 failed, 0 skipped, and exit 0. [Test results](Logs/RunProgressionEditMode-9a9ee540/results.xml)
    - Runner from the workspace root: `Unity.exe -batchmode -nographics -projectPath Logs/RunProgressionEditMode-9a9ee540 -runTests -testPlatform EditMode -testFilter Survive.Tests.RunProgression.RunProgressionTests -testResults Logs/RunProgressionEditMode-9a9ee540/results.xml -logFile Logs/RunProgressionEditMode-9a9ee540/unity.log`
  - **Repeatable combat attempts** (`01a25136-ca83-74c1-b12e-17558b203e89`). Unity 2022.1.24f1 Play Mode reported 6 passed, 0 failed, and 0 skipped across two restart tests and four scene tests. The restart tests cover attempt reset and crediting each kill once. [Test results](Logs/FirstWaveCombatRestartFinalResults.xml)
    - Runner from the workspace root — `Unity.exe -batchmode -projectPath Logs/FirstWaveCombatRestartVerification -runTests -testPlatform PlayMode -assemblyNames "Survive.FirstWaveCombatRestart.Tests;Survive.FirstWaveSceneIntegration.Tests" -testResults Logs/FirstWaveCombatRestartFinalResults.xml -logFile Logs/FirstWaveCombatRestartFinal.log`
  - **On-device progress file** (`01a25137-1313-79f1-bef0-793d41669442`). Handoff complete. Unity 2022.1.24f1 Edit Mode reported 16 passed, 0 failed, 0 skipped, and exit 0. The retained [ProgressStoreTests.cs](Assets/Tests/ProgressPersistence/ProgressStoreTests.cs) covers victory and room-purchase persistence, JSON round-trip, missing, invalid, and unsupported files, and preservation of the prior save when Windows blocks replacement. [Test results](Logs/ProgressPersistenceFinalTests.xml)
    - Runner from the workspace root — `Unity.exe -batchmode -nographics -projectPath Logs/ProgressPersistenceUnity-Offline-724d93 -runTests -testPlatform EditMode -testFilter Survive.Persistence.Tests.ProgressStoreTests -testResults Logs/ProgressPersistenceFinalTests.xml -logFile Logs/ProgressPersistenceFinalUnity.log`
  - **Wave loop scene integration** (`01a25137-4091-7150-becc-0a3dc7d965b2`). Unity 2022.1.24f1 Play Mode reported 4 passed, 0 failed, and 0 skipped. The suite verifies the existing aim and kill-credit behavior, a 25-coin prototype clear bonus, a 125-coin balance at victory and 65 after the room purchase, plus restoration of the room, wallet, and wave on reload. The separate Redmi test above records the overall Android result reported by the owner. [Test results](Logs/WaveProgressionSceneFinalPlayMode.xml)
    - Runner from the workspace root — `Unity.exe -batchmode -runTests -projectPath Logs/WaveProgressionSceneWarmPlayMode -testPlatform PlayMode -assemblyNames Survive.FirstWaveSceneIntegration.Tests -testResults Logs/WaveProgressionSceneFinalPlayMode.xml -logFile Logs/WaveProgressionSceneFinalPlayMode.log`

- **Next.** Review outstanding results from the broader regression backfill.

- **Delegated permission routing.** Delegated chats bring scope, design, and permission requests to the main supervisor with the proposed action and reason. They continue independent work while waiting. The supervisor handles decisions within granted authority and escalates the rest to the user. Codex and sandbox approvals use the platform flow. [Project instructions](AGENTS.md)

## 2026-12-07 supervisor checkpoint

- **Playable path.** Open [ShelterDefense.unity](Assets/Scenes/ShelterDefense.unity) and enter Play Mode. Verified the defender aims at the nearest eligible zombie, deals damage before it reaches the barricade, and retargets. Five kills award 20 coins each. After victory, clearing Floor 2 costs 60 coins and leaves 40. On-device persistence remains pending.
- **Regression backfill.** Dispatched retained tests to 15 delegated chats. Reports confirm the shelter shell, basic zombie sprite, and barricade asset checks and the zombie movement regression. Consolidated review and remaining results are pending.
- **Scene integration.** The **Survive · First playable wave integration** chat (`01a24c93-eccc-7210-b05e-71c145eaf47c`) added retained [FirstWaveSceneTests.cs](Assets/Tests/FirstWaveSceneIntegration/FirstWaveSceneTests.cs). Unity 2022.1.24f1 Play Mode reported 3 passed, 0 failed, and 0 skipped. The suite covers victory and defeat, kill coins, one-time room purchase, damage before barricade arrival, and nearest-target aim and retargeting. [Test results](Logs/FirstWaveSceneTestResults.xml)
- **Next.** Collect outstanding reports and run consolidated regression review. Then scope on-device persistence. Android phone-scale presentation and physical touch remain to be checked.

## Verified first-wave baseline

The first playable wave is integrated into the four-story [ShelterDefense.unity](Assets/Scenes/ShelterDefense.unity) blockout. The defender aims at the nearest zombie in range and can hit it before it reaches the barricade. The basic zombie awards 20 coins immediately on a kill. Floor 2 costs 60 coins and is available after victory. Open the scene and enter Play Mode to run it. The owner subsequently reported a successful Redmi test. Production-art review is pending.

## 2026-12-06

### Game decisions

- **Core game.** Build a landscape, side-view 2D mobile survival game in Unity and C#, with Android in mind. The player manages a shelter in a converted Tehran police station. Zombies approach in waves along the street.
- **Manager role.** Heroes defend assigned posts automatically. The player hires and upgrades heroes, upgrades the shelter, and activates special skills during waves. The roster and cleared rooms carry across nights.
- **Shelter progression.** Start with one available ground-floor room and one defender. Spend supplies to clear rubble from rooms on existing upper floors. The approved layout has four existing stories. Progression opens rooms within that building.
- **Economy.** Start with a shared supply pool for hiring, upgrades, and room clearing. Clearing a room and hiring its defender are separate purchases.
- **Defense layout.** The ground-floor defender stands at a dedicated street-facing post. The barricade crosses the approach lane and its front faces the incoming zombies. Each of the three upper rooms has a street-facing opening that the assigned hero can use to cover the same lane. Rubble blocks stairwell entrances. Use the whole room as the intended mobile tap target.

- **On-device progress.** Player progress must be saved on the device so it persists across app launches. Implementation is pending.

### Architecture and workflow decisions

- Keep feature-specific scripts, prefabs, configuration, and art together under `Assets/Features/{Shelter,Heroes,Enemies,Waves,Supplies}/`. Add subfolders as needed. Use top-level `Scenes/`, `UI/`, `Art/`, `Audio/`, and `Tests/` for their project-wide counterparts. Add `Shared/` when an actual reusable component has multiple consumers, and add persistence when saving is implemented.
- Keep gameplay rules separate from presentation. For example, `SupplyWallet` owns balance and spending validation, while HUD code updates TextMeshPro. Use focused Unity components, plain C# for independent rules, ScriptableObjects for shared configuration, and prefabs for reusable objects. The full engineering standards live in [AGENTS.md](AGENTS.md).
- The lead scopes work, identifies affected files and consequences, delegates production, and reviews results. Use one owner for scene integration. The user makes final design decisions. Confirm significant architecture changes, dependencies, and risky operations before proceeding. Report verification and remaining gaps.
- **Regression tests for delegated work.** Each new delegated implementation task must include source-controlled automated unit or functional tests for changed behavior and report the exact runner and results. Cover Unity behavior in Edit Mode or Play Mode as appropriate, and use automated functional checks for asset-only changes. Missing, unrun, or failing checks leave the task pending. Earlier isolated Unity verification and asset checks recorded below are historical evidence. This decision covers future delegated changes.

### Work completed

- Confirmed access to the existing Unity project and inspected its asset layout. Recorded game direction and working rules in [AGENTS.md](AGENTS.md). Agreed on feature-first organization, with folders to be created as assets and scripts arrive.
- Created the **Survive shelter concept art** chat (`01a24c5a-4376-7f40-bd22-5293ee28c4be`) and delegated a concept frame using the `imagegen` skill and the user's reference. The first frame established the Tehran dusk palette and shelter-left, street-right composition. [Initial frame](C:/Users/Ali/.codex/generated_images/01a24c5a-4376-7f40-bd22-5293ee28c4be/exec-e02e54b1-0d84-4fc9-a0de-adbd27403f0a.png)
- The initial review moved the barricade onto the enemy path and proposed checking full-room tap targets at phone size. User feedback called for more existing upper floors and a standing defender at a real post. The lead started a direct image edit, which was interrupted after the user reaffirmed that production should be delegated. The art chat completed the revision. [Four-story frame](C:/Users/Ali/.codex/generated_images/01a24c5a-4376-7f40-bd22-5293ee28c4be/exec-dfdf0bf6-3c74-443d-b5d5-e8fc62a6e9dd.png)
- Delegated the user’s correction to face the barricade toward the zombies. The user approved the result. [Barricade revision](C:/Users/Ali/.codex/generated_images/01a24c5a-4376-7f40-bd22-5293ee28c4be/exec-2cff9589-308b-4163-a8b5-640e8710a729.png)
- Delegated street-facing openings for the three upper rooms. The user approved the revised concept and the lead visually reviewed it. [Approved gameplay concept](C:/Users/Ali/.codex/generated_images/01a24c5a-4376-7f40-bd22-5293ee28c4be/exec-52a36018-a443-4c11-9fd1-10312c7ef900.png)

### Next and proposed work

1. **Next.** Review the first wave and status display at phone scale. Compare the seven art candidates against the approved concept before importing any of them.
2. **First playable slice.** The wave starts on entering Play Mode. The defender attacks automatically and enemies that reach the barricade damage it. Each zombie kill credits coins immediately. Victory unlocks a single Floor 2 purchase. Barricade destruction ends the wave in defeat.
3. **Required and pending.** Save player progress on-device. The proposed scope is the coin wallet, cleared rooms, hero roster and upgrades, and night progression as those systems become available. The lead recommends a versioned JSON save under Unity’s `Application.persistentDataPath`. Mid-wave resume and transient combat state can be considered separately if requested.
4. **Proposals for later.** Recruitment and upgrade choices, special skills such as a lookout's attack boost or a mechanic's mid-wave repair, workshop and infirmary roles, additional waves in a night, and separate production art assets.

### Shelter blockout

- Delegated production to one scene owner and reviewed the resulting hierarchy and layout against the approved concept. The scene uses a shared 8 × 8 white placeholder sprite and an orthographic camera with the shelter on the left and the approach lane on the right. It includes a standing defender in the front office, three separate stairwell rubble piles, room-sized review outlines on every floor, and three upper firing origins and guides to one enemy marker. The outlines and guides are visible review geometry.
- Static verification found 402 unique serialized objects with no unresolved local references and matching parent and child links. The upper guides clear the sills at the centerline by approximately 0.393, 0.216, and 0.038 units from the second floor upward. The third upper guide is the tightest visual check. The sample scene and metadata, scene-folder metadata, project settings, and package files match their original hashes.
- Unity 2022.1.24f1 verification ran in an isolated project copy because the workspace was locked by another Editor. The first scene load identified unresolved built-in sprites. Replaced them with the imported placeholder sprite and re-opened the saved scene. The final batch run exited successfully with an orthographic camera, 116 resolved sprites and materials, and a 1280 × 720 render that showed all four floors, room outlines, the defender, barricade, enemy and guides. Interactive Play Mode and phone-scale review remain pending.

### First-wave sprite review

- Generated one [basic zombie sprite](ArtReview/basic-zombie.png) using the approved concept as the style reference. Inspected the left-facing silhouette and shoe contact and verified the 1199 × 1312 PNG contains alpha transparency. The head and facial features are more exaggerated than in the concept. Phone-scale readability and alignment in Unity remain unverified. The candidate is outside Unity's Assets folder pending review.

### Background art review

- **Tehran dusk background candidate (2026-12-06).** Generated one opaque 1672 × 941 RGB plate from the approved concept, with Milad Tower and the Alborz. Visually checked that the shelter, playable street, and characters are absent. Bright windows and detailed lower foliage may compete with foreground art at phone scale. Pending review outside Unity Assets. [Background PNG](Logs/TehranDuskBackground.png)

### Upstairs rubble art candidate

- Generated one removable upstairs landing rubble sprite using the approved concept as reference. The 1774 × 887 PNG has an alpha channel and remains outside Unity Assets pending review. The mound is flatter and wider than the concept piles. Placement and phone-scale readability still need a scene check. [Rubble candidate](C:/Users/Ali/.codex/generated_images/01a24c8d-c41f-7d20-8f07-3eeb4ad710f5/exec-dbdd33de-541b-4ab1-879d-66aeb716dfc3.png)

### Street foreground review

- **Street foreground art review.** Generated and visually inspected one 2172 × 724 RGBA street and sidewalk candidate based on the approved concept. The candidate is outside Unity Assets at [StreetSidewalk-v1.png](ArtReview/StreetSidewalk-v1.png). The level curb and clear walkway are in place. The visible strip is shallower than the concept at matched width, and faint alpha residue above the back edge remains. Scene alignment and edge-to-edge tiling are unverified.

### Defender sprite review

- Generated one full-body, right-facing idle defender candidate from the approved shelter concept. The 1024 × 1536 RGBA PNG has transparent padding and stays outside Unity Assets pending review. The torso is three-quarter view, and readability at phone scale remains to be checked. [Defender sprite candidate](ArtReview/Defender-Idle-Candidate.png)

## Maintaining this log

Read this file at the start of each Survive chat. After substantive work, append a dated entry with decisions, completed actions, verification, blockers, and links where useful. Update **Current status** and the next step when they change. Mark proposals as such and record what superseded an earlier decision.

## First-wave barricade art review

- 2026-12-06. Generated and visually reviewed one [street barricade candidate](ArtReview/StreetBarricade-v1.png) for the first playable wave. Verified a 1312 × 1199 PNG with an alpha channel and a transparent corner. The striped impact face points screen right and shows more of its width and top than in the approved concept. The sprite is outside Unity Assets pending review. Unity and phone-scale testing are pending.

## 2026-12-06 shelter art review

- Generated one [shelter cutaway candidate](ArtReview/ShelterCutaway.png) from the approved concept with ImageGen. It has four floors, three upper street-facing apertures, a ground-floor post, and stairs. Rubble, barricade, and occupants are separate layers. The PNG is outside Unity Assets pending review. Thin colored fringing is visible along some opening edges. Stair flights are depicted in section, and Unity alignment remains untested.

### First playable wave integration

- Seven art candidate chats completed before this pass: basic zombie, Tehran dusk background, upstairs rubble, street foreground, idle defender, barricade, and shelter cutaway. Their review entries above record the candidate paths and the limitations observed. The gameplay scene uses the approved blockout sprites.
- Six standalone gameplay jobs completed before integration: `ZombieMovement`, `BarricadeHealth`, `StarterDefenderAttack`, `WaveLifecycle`, `SupplyWallet`, and `ShelterRoomState`. Two sequential implementation jobs connected those pieces to the scene and the lead reviewed the integration.
- `FirstWaveCombat` spawns five clones of the blockout zombie at the right side of the street. They move to the barricade approach and attack it on a timer. The defender targets the closest enemy within range. The Inspector's **Defender Enabled** toggle permits checking defeat.
- `FirstWaveController` resolves the wave and displays its state, barricade health, supplies, and room status in a compact blockout HUD. The test tuning starts at 0 supplies, pays 100 once on victory, and costs 60 to clear Floor 2. A successful tap inside the Floor 2 outline removes its four rubble pieces. The door and other floors remain in place.
- Static checks found 408 unique serialized scene objects with all local references resolved. The 27 protected files matched their pre-integration SHA-256 hashes, including SampleScene, scene metadata, project settings, and package files.
- Unity 2022.1.24f1 compiled and entered Play Mode in an isolated project copy. The default run won with 20 barricade HP, deposited 100 supplies once, then spent 60 on a screen-space Floor 2 tap. Delayed, repeated, outside-room, and unaffordable purchase checks confirmed the balance stayed correct. Clearing hid all four Floor 2 rubble pieces, preserved its door, and left Floor 3 rubble visible. With the defender disabled, the zombies reduced the barricade to 0 HP, the balance stayed at 0, and the room stayed locked. The HUD status text reflected both outcomes. [Unity verification log](Logs/FirstWaveUnityVerification.log)
- Captured and inspected the in-Play-Mode camera renders at [16:9](Logs/FirstWave-1280x720.png) and [20:9](Logs/FirstWave-1600x720.png). All four room outlines, the barricade, and the first spawning enemy were inside both frames. Projected taps near all four Floor 2 corners hit the purchase area, and taps just outside each edge missed. The captures contain the world camera. Live HUD readability and physical Android touch still need device review.

### Coins awarded per zombie kill

- The user chose immediate coin rewards per zombie type, superseding the first-wave completion deposit recorded above. The existing shared wallet starts at zero. The basic zombie spawn configuration pays 20 coins per kill, and each spawned zombie retains its configured value. Five kills earn 100 coins. Floor 2 still costs 60 coins and opens for purchase only after victory.
- Combat reports the reward once, after removing a lethally damaged enemy from its living list. The wallet immediately credits the reward and the HUD labels the balance in coins. Arrival, cleanup, victory, and defeat award zero coins. Defeat preserves coins earned earlier in that run.
- Unity 2022.1.24f1 compiled and ran the scene in isolated Play Mode. The wallet and HUD status text reflected 20, 40, 60, 80, and 100 coins at the five kill events while the wave was active. Arrival and victory credited zero. A Floor 2 tap removed the rubble and left 40 coins. Unaffordable and repeat taps spent zero. With the reward temporarily tuned to 7, one kill before defeat left 7 coins and Floor 2 stayed locked. The test read HUD status text and used the screen-space tap handler. Live Android rendering and physical touch remain unverified. [Unity verification log](Logs/KillRewardUnityVerification.log)

### Ground-floor defender aim

- The defender now measures range from a shoulder pivot to each living zombie's torso in the 2D gameplay plane. Combat selects one nearest in-range zombie for both aim and damage, after zombie movement for that frame. A lethal hit immediately retargets the next eligible zombie, or returns the arm to its idle angle when the lane is clear.
- Only the arm sprite turns with the new pivot. The three static upper-room sightlines are disabled in the playable scene. Upper firing origins and the blockout geometry remain available for layout review. Shot cadence, basic zombie coin value, room price, and other wave tuning are the same.
- Isolated Unity 2022.1.24f1 Play Mode verified the first hit reduced an approaching zombie from 40 to 30 HP at x=3.64 while its arrival flag was still false. The arm's world direction tracked the moving torso and the defender body stayed fixed. With two eligible targets deliberately placed so horizontal and 2D distances ranked differently, the closer 2D target took every shot and the arm immediately retargeted the survivor on death.
- Normal play reached victory with 20 barricade HP, 100 kill coins, and 40 coins after the Floor 2 purchase. A defender-disabled run ended at 0 HP, 0 coins, and Floor 2 locked. Phone-scale arm readability remains untested. [Unity verification log](Logs/DefenderAimUnityVerification.log)

## 2026-12-08 flat shelter openings candidate

- Used the owner's four-opening annotation and built-in ImageGen to stage [ShelterCutaway-FlatOpenings-v1.png](ArtReview/ShelterCutaway-FlatOpenings-v1.png). The three upper openings read as rectangular cutouts open to the street, and the ground-floor doorway retains both jambs. This removes the receding geometry from the firing openings and preserves the stair diagonals.
- Inspected all four in the [native-scale comparison](ArtReview/ShelterCutaway-FlatOpenings-Comparison.png). The measured head and sill alpha transitions vary by at most one pixel across the sampled upper spans and are level across the sampled doorway span. The generator shifted some alignment and redrew texture details elsewhere, including around the roof fixtures and sign. Minor colored fringe remains along some opening edges, most visibly around the doorway when viewed against black.
- Ran `pwsh -NoProfile -File Tests/Art/Test-ShelterCutaway-FlatOpenings.ps1` with exit 0. The 1295 × 1215 PNG decoded with alpha, all four opening regions and both exterior strips had alpha at most 1 of 255, and adjacent structure was solid. The Floor 2 and ground doorway check regions were fully clear. The original shelter SHA-256 matched before and after the edit. The candidate is staged outside Unity Assets for art review.

## 2026-12-08 narrow shelter wall openings

- The owner rejected the earlier broad cutouts and specified four breaks in the narrow right-side brick column of `codex-clipboard-e724b2fe-f9af-4736-a217-e7d5258e87be.png`. The new [staged concept](ArtReview/ShelterCutaway-NarrowOpenings-v1.png) supersedes that proposal. Its three upper gaps are 48, 34, and 41 pixels tall, and the ground-floor doorway is 72 pixels tall. The original source column spans approximately x586–608.
- No identical clean source was found among the reviewed project candidates. The built-in ImageGen pass redrew the building and changed its frame. Staged a constrained composite from the exact screenshot crop instead, replacing pixels within the marked brick bands with neighboring purple background and locally reconstructing pixels covered by red markup. The left panel of the [native-scale comparison](ArtReview/ShelterCutaway-NarrowOpenings-Comparison.png) shows the reconstructed uncut reference. The right panel shows the cuts.
- `pwsh -NoProfile -File Tests/Art/Test-ShelterCutaway-NarrowOpenings.ps1 -AnnotatedSource 'C:/Users/Ali/AppData/Local/Temp/codex-clipboard-e724b2fe-f9af-4736-a217-e7d5258e87be.png'` passed with exit 0. Checked opaque purple across all four gaps, brick above and below each, removal of saturated red guide pixels, and an exact pixel match to the screenshot outside the edit and annotation area. Prior shelter assets remain available. No Unity import or scene changes.

## 2026-12-08 standing-hero opening polish

- The owner accepted the narrow cuts and asked to size them for standing defenders. Staged [v2](ArtReview/ShelterCutaway-NarrowOpenings-v2.png) with 41 px of open height and 31 px of brick cover above the local floor on each of Floors 4, 3, and 2. Measured floor baselines at y233, y350, and y465 and placed the opening intervals at y161–201, y278–318, and y393–433. All three are x586–608. The built-in ImageGen pass closed the ground-floor doorway, so the staged image uses the approved v1 pixels and local patches in the three upper cuts.
- The [aim guide](ArtReview/ShelterCutaway-NarrowOpenings-v2-AimGuide.png) uses a 76 px standing hero with a muzzle 62 px above the floor at x584, two pixels inside the opening. The target torso is at (960, 559), 41 px above the assumed street baseline. At the outer edge (x609), sill clearance is 5.2 px on Floor 4, 13.0 px on Floor 3, and 20.6 px on Floor 2. These are concept placements. A closer target, lower muzzle, or deeper post steepens or lowers the shot and can block it. Verify the finalized pose, collision edges, and nearest allowed target position when placing this in Unity.
- Ran `pwsh -NoProfile -File Tests/Art/Test-ShelterCutaway-NarrowOpenings-v2.ps1` with exit 0. Verified all three cuts match the opaque backdrop, checked dimensions and shot clearance, and confirmed every pixel outside the edited bands matches v1, including the ground doorway. No Unity edits.

## 2026-12-08 tall firing openings and five-step exterior approach

- The owner asked to match the circled left exterior windows and raise the entry above a five-step approach. Used the accepted narrow-opening v2 and the new markup to stage [the prototype](ArtReview/ShelterCutaway-TallOpenings-FiveSteps-v1.png). The left pane envelope measures about 20 px wide. The right cuts preserve the 23 px column, including its edge pixels, and match the clear height and floor-relative position of the left openings on each floor. Floors 4, 3 and 2 have heights of 62, 60 and 60 px and sills 31, 22 and 21 px above their local floor. The cuts carry the existing opaque purple backdrop.
- ImageGen introduced outer posts and repainted the source, so the staged image uses the base screenshot with constrained cutout, foundation, stair and street edits. The exterior approach has five 17 px treads, equal 6.6 px nominal risers rasterized to 6–7 px, and a 33 px descent from y587 to the shared street at y620. The texture and street are prototype art.
- The [aim guide](ArtReview/ShelterCutaway-TallOpenings-FiveSteps-AimGuide.png) places a 76 px standing hero with a muzzle 62 px above the local floor at x584. At the outer edge (x609), a shot to x1000 and y579, 41 px above street, clears the sills by 6.5, 22.5 and 30.4 px respectively. That is one modeled target distance. Closer targets and deeper posts may change clearance. Verify actual silhouettes and projectile origins when integrating in Unity.
- Ran `pwsh -NoProfile -File Tests/Art/Test-ShelterCutaway-TallOpenings-FiveSteps.ps1` with exit 0. Verified all three aperture dimensions and opaque background, unchanged building and doorway pixels outside the cuts, modeled aim clearance, five treads, and the shared street baseline. No Unity edits.

## 2026-12-10 Runner animation art review

- Generated a six-frame right-facing Runner run-cycle candidate from the owner-supplied ZombieSheet01 reference with built-in imagegen. Individual 400 x 650 transparent PNGs and a looping HTML preview are staged under ArtReview/Zombies/Runner for owner review; Unity import and Wave 2 integration remain pending. The generated contact poses are similar and costume details vary between frames; motion and phone-scale readability need review.
- Retained validation: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ArtReview/Zombies/Runner/Validate-RunnerFrames.ps1`; exit 0, 22 checks passed, 0 failed. Checks cover count, canvas, alpha, placement and contact/airborne baseline tolerances. The archived reference sheet was not modified.


- Runner animation feedback: owner reported the first cycle looks unsmooth and incorrectly ordered. A replacement eight-pose ImageGen sheet was attempted at ArtReview/Zombies/Runner/run-cycle-retry-sheet.png, but it repeats poses and clips the outer figures, so it is not suitable for integration. The previous frame sequence remains an unapproved candidate. A coherent set of alternating key poses and in-betweens is still needed.


- Added ArtReview/Zombies/Runner/run-cycle-sample.html for interactive review of the unapproved Runner frames, with adjustable speed and editable frame order. JavaScript syntax and all six frame paths verified; animation quality remains unresolved.


- Owner observed a remaining jump in the Runner HTML sample. Added a short crossfade between every frame, including the loop boundary, as a preview adjustment; it may produce ghosting and does not replace missing animation poses. JavaScript syntax checked with node --check.


- Owner requested 12 Runner frames. Generated an independent 12-pose study and sample at ArtReview/Zombies/Runner/run-cycle-12-sample.html. Sheet dimensions, alpha, all twelve populated cells, and JavaScript syntax checked; opposite-foot contacts and a smooth loop remain visually unverified. It is not approved for Unity integration.


## 2026-12-10 Hero02 upper-body rig prototype

- Built [Hero02UpperBodyRig.prefab](Assets/Features/Heroes/Hero02/RigPrototype/Hero02UpperBodyRig.prefab) as a separate review prefab. A two-bone arm drives the wrist, rifle socket, and muzzle. The rig aims from −30° to +30° and returns from 0.04 units of recoil over 120 ms. Verified original hashes for ShelterDefense, the active defender prefab and presentation script, and both source sprites.
- The [pose diagram](Logs/Hero02Rig-PosePreview.png) shows the imported art and the modeled joints in three poses. The flat arms-down sprite is a translucent reference. A finished pose needs the jacket, vest and trousers restored behind both lowered arms, layered near-side upper arm and forearm with joint overlap, a closed trigger-grip hand, and far-side arm and support hand layers for a two-handed pose. Check the owner's sources before commissioning any new art.
- Unity 2022.1.24f1 Edit Mode passed 6/6, zero failures or skips, exit 0. From the workspace root set UPM_CACHE_ROOT and BEE_STEVEDORE_DEFAULT_CONFIG to the absolute UpmCache and Stevedore.conf paths in Logs/BarricadeAppearancePlayMode-12fbbc. Run Unity.exe -batchmode -nographics -projectPath <absolute runner> -runTests -testPlatform EditMode -assemblyNames Survive.Hero02Rig.Tests -testResults <absolute runner>/hero02-rig-verified.xml -logFile <absolute runner>/hero02-rig-verified.log. The first sandboxed launch hit Unity's Visual Studio integration socket crash. The successful retry used the existing isolated runner outside the sandbox. [Results](Logs/BarricadeAppearancePlayMode-12fbbc/hero02-rig-verified.xml) · [Unity log](Logs/BarricadeAppearancePlayMode-12fbbc/hero02-rig-verified.log)

- Owner observed that Runner hands abruptly switch. Generated a separate arm revision at ArtReview/Zombies/Runner/run-cycle-arm-revision.html. Arm positions still change abruptly at frames 3–4 and 6–7, so this is not a completed correction. Verified sheet dimensions and alpha, 12 populated cells and JavaScript syntax (14 checks passed).


- Owner marked the Runner hand switch from frame 6 to 7. Generated a targeted frame 7 arm revision and review sample at ArtReview/Zombies/Runner/run-cycle-frame7-revision.html. The switch is moved to the frame 7–8 transition, so the overall arm animation remains unresolved. Dimensions, alpha, twelve cells and JavaScript syntax passed basic checks.


- Owner marked frames 6–8 and supplied a recording. A targeted ImageGen correction was attempted at ArtReview/Zombies/Runner/run-cycle-frames6-8-attempt.png, but the arm switch from frame 7 to 8 remains; it is not an approved replacement. Video could not be inspected with available tooling.


- Owner clarified the apparent left/right hand swap at frame 7. Generated ArtReview/Zombies/Runner/run-cycle-consistent-arm-attempt.html to keep the near arm back; frame 4 still swaps, so this is not a completed correction. Preview JavaScript syntax checked.


## 2026-12-10 Hero02 armless firing stance

- Staged [FiringStanceBody.png](ArtReview/Heroes/Hero02/RigLayers/FiringStanceBody.png) from the owner's firing-stance reference and the existing [Hero02 body layer](ArtReview/Heroes/Hero02/RigLayers/Body.png) using built-in ImageGen. The cutout keeps the original character's olive kit and backpack with a forward lean, bent knees and separated boots. Its boot span is about 0.81 of the visible height. The owner's reference is about 0.57. Live rig placement and scene fit are pending integration.
- The 1221 × 1289 RGBA canvas has inclusive half-alpha bounds (101,22)–(1108,1260). In top-left pixel coordinates the approximate rear and leading contact centers are (213,1260) and (976,1252), with a midpoint at (594.5,1256). Use (594.5,1261) to align the lower sole to the floor. Near shoulder socket center is about (565,263), far shoulder center is inferred at (722,267), and the visible eye is about (807,144).
- `pwsh -NoProfile -File Tests/Art/Test-Hero02FiringStanceBody.ps1` passed with exit 0. It verified PNG decoding, dimensions, alpha channel, near-transparent perimeter, exact half-alpha bounds and two opaque separated boots.

- Staged [the threshold-fit derivative](ArtReview/Heroes/Hero02/RigLayers/FiringStanceBody-Threshold.png) for the live rig. The leg positions shift smoothly inward below y620, with each boot translated 139 px. The stance now spans 0.589 of visible height. The canvas, floor anchor, shoulders and eye retain their original coordinates. The original generation remains archived.
- `pwsh -NoProfile -File Tests/Art/Test-Hero02FiringStanceBody.ps1` passed both art variants, exit 0. For the threshold derivative it verified exact upper-body RGBA through y620, exact translated boot colors and alpha below y1055, and inclusive half-alpha bounds (240,22)–(969,1260).

## RED DEV developer branding

- Staged a [logo concept](ArtReview/Branding/RedDev.png) outside Unity. [Red dev](https://redlegenddev.itch.io/) and [Red Dev Studio S.A.](https://store.steampowered.com/app/806750/Lovecraft_Tales/) already appear in games. Store registration and trademark availability remain unverified.

## RED DEV Games splash logo

- Owner chose RED DEV Games despite an existing [ModDB listing](https://www.moddb.com/company/red-dev-games). Staged [transparent logo](ArtReview/Branding/RedDevGames.png) outside Unity. Reviewed [landscape preview](Logs/RedDevGamesPreview.png) on #231F20. Startup settings unchanged.
- ./Tests/Art/Test-RedDevGames.ps1 passed (exit 0, 1254 × 1254 PNG, transparent corners, opaque red and white). Actual startup transition untested.
- Owner liked the lettering and disliked the R. [Fox alternative](ArtReview/Branding/RedDevGamesFox.png) pending review. Test-RedDevGames.ps1 with filename substituted passed, exit 0. [Charcoal preview](Logs/RedDevGamesFoxPreview.png).
- Staged [10 studio concepts](ArtReview/Branding/Comparison.png) as SVG and transparent PNG in ArtReview/Branding/Concepts with a shared vector redraw of the wordmark. ./Tests/Art/Test-RedDevConcepts.ps1 passed 10/10 pairs (exit 0). No Unity changes. Selection pending.
- Staged [Fury](ArtReview/Branding/Fury.png), ten more aggressive logo options with the original vector lettering. ./Tests/Art/Test-RedDevConcepts.ps1 -Set Fury passed 10/10 pairs (exit 0). No Unity changes.
- Owner found Fury too pointy and simple. [Sculpted](ArtReview/Branding/Sculpted.png) explores 10 rounded detailed mascot designs on a single review sheet. Verified PNG decoding and dimensions. No final selection or Unity integration.
- Owner preferred the rounded mascots with less 3D rendering. [Inked](ArtReview/Branding/Inked.png) revisits all ten as 2D illustrations. PNG decoding and size checks passed. Review sheet only.
- [Inked sheet 2](ArtReview/Branding/Inked-02.png) adds ten new mascot options in the preferred illustrated style. Verified PNG decoding and dimensions. No Unity changes.

## Red Ninja studio splash

- Owner selected the inked Red Ninja. Unity Player Settings now use native AllSequential with Dolly, Unity 2s then [RED DEV GAMES](Assets/Branding/RedNinja.png) 2.5s. No scene changes. [Charcoal mockup](Logs/RedNinjaPreview.png).
- Unity 2022.1.24f1 warm runner ./Logs/NinjaTests.ps1 EditMode passed [115/115](Logs/BarricadeAppearancePlayMode-12fbbc/ninja-EditMode.xml) exit 0 after correcting serialized logo and duration keys. Windows -buildWindows64Player succeeded with the logo included. [Hidden player launch](Logs/BarricadeAppearancePlayMode-12fbbc/ninja-player.log) initialized without logged errors. Visual transition and Android unverified. Preview via Project Settings > Player > Splash Image > Preview.

## 2026-12-24 main menu foundation

- Owner approved the staged menu structure. **Hide Continue entirely when there is no progress.** New Game takes its place. The shelter currently starts at wave 1 with zero supplies and no purchases. A valid save with a later wave, supplies, room clearance, barbed wire or defender progress enables Continue. Missing, unreadable and incompatible saves stay untouched.
- Open Assets/Features/Menus/Scenes/MainMenu.unity and press Play. The scene uses editable nested button/view prefabs, a theme asset, safe area layout, Persian labels, Red Ninja and Application.version. Six destinations currently demonstrate navigation and Back only. ShelterDefense remains the build entry point. No package or save schema changes.
- Art direction for later integration is the more intense Mina radio preview without the sweat drop, with the studio logo and version separate at bottom right. The current solid background is temporary.
- Unity 2022.1.24f1 isolated runner in Logs/BarricadeAppearancePlayMode-12fbbc. ./Logs/MenuTests.ps1 Build generated the scene and prefabs (exit 0). ./Logs/MenuTests.ps1 EditMode passed 135/135 (exit 0, menus-EditMode.xml) after replacing an unavailable preview API with additive scene loading. Android layout and touch unverified.
- ./Logs/MenuTests.ps1 PlayMode passed 26/26 (exit 0, menus-PlayMode.xml). Verified the first action stays in the same position, hidden Continue rejects activation, each destination returns home, and menu use preserves the test save. Both suites had zero skips. As in the preceding run, separate Arash preview suites were excluded.

## Main menu artwork integrated

- Replaced placeholder visuals in Assets/Features/Menus/Scenes/MainMenu.unity and linked prefabs. Approved LastBroadcast.png supplies the scenery, title and brush texture via separate regions. Persian labels remain editable bold B Mitra text. Red Ninja and version remain separate. No startup or save changes. Destination screens remain placeholders.
- ./Logs/MenuArt.ps1 Build, PlayMode and EditMode each exited 0 in Unity 2022.1.24f1 after correcting material shader binding and requiring CanvasRenderer on the fades. Menu tests passed 2/2 Play Mode and 20/20 Edit Mode with zero skips. Six fresh/returning renders at 1280, 1544 and 960 by 720 under Logs/BarricadeAppearancePlayMode-12fbbc/Logs/MenuReview. Verified copied menu files match the runner by hash. Device touch and Android rendering remain untested.

## Painted menu and skyline smoke

- Reused unprinted texture from the approved artwork behind all buttons and masked the YALDA lettering to remove its rectangular backing. Two smoke plumes drift above the fires. Adjust Smoke density in Assets/Features/Menus/Theme/Smoke.mat.
- Unity 2022.1.24f1 isolated runner ./Logs/MenuArt.ps1 Build, PlayMode and EditMode all exited 0. Menu tests passed 2/2 Play Mode and 21/21 Edit Mode with zero skips. Compared rendered frames 1.2 seconds apart for motion confined to the skyline and checked the menu texture. All integrated menu files match the tested copies by hash. Android performance remains unverified.

## Continuous skyline fire and smoke

- Animated five skyline fire areas and two rising smoke plumes in MenuSmoke.shader. The existing Smoke material exposes rise speed, flame strength and smoke density. Open MainMenu.unity and press Play.
- Unity 2022.1.24f1 isolated runner ./Logs/MenuArt.ps1 PlayMode passed 2/2 and ./Logs/MenuArt.ps1 EditMode passed 21/21, both exit 0 with zero skips. Four captures 0.8 seconds apart verified changing flames in two separate areas and rising smoke throughout, with static surroundings. Reviewed the rendered scene and verified the shader and tests match the runner by hash. Android performance remains unverified.

## Moving smoke silhouettes

- Blended clear sky from the existing window artwork underneath both animated plumes in MenuSmoke.shader to cover painted smoke. The plume edges now follow the rising turbulence. Verified the flame function and fire placement remain identical to d17997a.
- Unity 2022.1.24f1 isolated runner ./Logs/MenuArt.ps1 PlayMode passed 2/2 and ./Logs/MenuArt.ps1 EditMode passed 21/21, both exit 0 with zero skips. Four captures 0.8 seconds apart now check upper and outer main plume movement and the distant plume separately. Reviewed frames and verified source hashes. Android performance remains untested.

## Smoke quality and continuity

- The owner recording showed detached dark patches above the smaller fire. MenuSmoke.shader now layers expanding, wind-driven billows over a continuous core, with cool edges and warm light near the roof. Flame code unchanged. Added coverage for gaps across eight bands in four frames.
- In the Unity 2022.1.24f1 isolated runner ./Logs/MenuArt.ps1 PlayMode passed 3/3 including two menu tests and a temporary recording harness. ./Logs/MenuArt.ps1 EditMode passed 21/21. Both exited 0 without skips. The first realism pass failed the outer movement check. Adjusted plume expansion and detail and passed without changing the threshold. Reviewed the 100-frame 20 fps capture in Logs/SkylinePreview.gif. The recording harness was archived outside Assets. Android performance remains unverified.

## 2026-12-25 startup and Continue

- Enabled MainMenu as build index 0 before ShelterDefense. Kept native Unity (2s) then RED DEV GAMES (2.5s) splashes. Continue rechecks the save before loading ShelterDefense asynchronously and ignores duplicate taps and Back during the transition. The existing save resumes wave preparation, not a live battle. New Game and the other destinations remain placeholders.
- Unity 2022.1.24f1 isolated runner ./Logs/MenuStartup.ps1 PlayMode passed 3/3 and ./Logs/MenuStartup.ps1 EditMode passed 27/27, both exit 0 without skips. Tested launch at index 0, missing and deleted saves, and restoring an isolated wave 4 shelter with 73 supplies and upgrades without changing save bytes. Windows -buildWindows64Player succeeded with MainMenu then ShelterDefense (Logs/BarricadeAppearancePlayMode-12fbbc/startup-build.log). Actual logo playback and Android device behavior remain unverified.
