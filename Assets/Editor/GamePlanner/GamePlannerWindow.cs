using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Survive.Enemies;
using Survive.Shelter;
using Survive.Waves;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

[assembly: InternalsVisibleTo("Survive.Planner.Tests")]

namespace Survive.Editor.Planner
{
    internal sealed partial class GamePlannerWindow : EditorWindow
    {
        private const string Root = "Assets/Editor/GamePlanner/";
        [SerializeField] private PlannerDraft _draft = new();
        private enum PlannerTab { Zombies, Waves, UvLight, Guns }
        [SerializeField] private PlannerTab _tab;
        [SerializeField] private WaveDefinition _wave;
        [SerializeField] private EnemyDefinition _enemy;
        [SerializeField] private WeaponDefinition _gun;
        private WaveCampaign _campaign => _draft.Campaign;
        private List<EnemyDefinition> _enemies => _draft.Enemies;
        private int Index => _campaign.Waves.ToList().IndexOf(_wave);
        private (int Night, int Wave, int Count) Selection => _campaign.Position(Index + 1);
        private ScrollView _list;
        private ToolbarSearchField _search;
        private Label _status;
        private Button _save, _test, _revert, _nightTest;
        private float _scroll;

        [MenuItem("Survive/Game Planner")]
        internal static void Open()
        {
            bool firstOpen = !HasOpenInstances<GamePlannerWindow>();
            var window = GetWindow<GamePlannerWindow>("Game Planner");
            window.minSize = new Vector2(940, 510);
            if (firstOpen && !window.docked)
            {
                var area = EditorGUIUtility.GetMainWindowPosition();
                var size = new Vector2(Mathf.Clamp(area.width - 80, 940, 1100), Mathf.Clamp(area.height - 100, 510, 720));
                window.position = new Rect(area.center - size / 2, size);
            }
            window.Show();
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += AfterUndo;
            EditorApplication.projectChanged += DiscoverGuns;
            EditorApplication.playModeStateChanged += PlayChanged;
            saveChangesMessage = "Save your Game Planner edits to the project?";
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= AfterUndo;
            EditorApplication.projectChanged -= DiscoverGuns;
            EditorApplication.playModeStateChanged -= PlayChanged;
        }

        private void OnDestroy() => _draft.Dispose();

        private void DiscoverGuns()
        {
            if (_campaign && _draft.DiscoverGuns()) Refresh();
        }

        private void PlayChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
                Refresh();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.AddToClassList("planner");
            foreach (string file in new[] { "Planner", "WaveDesigner", "ZombieDesigner" })
            {
                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(Root + file + ".uss");
                if (sheet && !root.styleSheets.Contains(sheet)) root.styleSheets.Add(sheet);
            }
            if (!_campaign) _draft.Load();
            Refresh();
        }

        private static VisualElement Box(string css)
        {
            var element = new VisualElement();
            element.AddToClassList(css);
            return element;
        }

        private static Label Text(string text, string css)
        {
            var label = new Label(text);
            label.AddToClassList(css);
            return label;
        }

        private static Button Button(string text, Action click, string css = "btn")
        {
            var button = new Button(click) { text = text };
            button.AddToClassList("planner-button");
            button.AddToClassList(css);
            return button;
        }

        private void AfterUndo()
        {
            if (!_campaign) return;
            hasUnsavedChanges = _draft.IsModified();
            Refresh();
        }

        private void Edit(Object asset, string label, Action<SerializedObject> change)
        {
            using var data = new SerializedObject(asset);
            change(data);
            Undo.SetCurrentGroupName(label);
            if (!data.ApplyModifiedProperties()) return;
            hasUnsavedChanges = true;
            UpdateStatus();
            Populate();
        }

        private void Refresh()
        {
            var root = rootVisualElement;
            root.Clear();
            if (!_campaign)
            {
                root.Add(Text("Missing " + PlannerDraft.Path, "caption"));
                root.Add(Button("Reload", CreateGUI));
                return;
            }
            if (!_enemy) _enemy = _enemies.FirstOrDefault();
            if (!_wave || Index < 0) _wave = _campaign.ForWave(1);

            var header = Box("row");
            header.AddToClassList("planner-bar");
            root.Add(header);
            header.Add(Text("S U R V I V E", "brand"));
            header.Add(Text("Game Planner", "planner-name"));
            _status = Text("", "planner-status");
            header.Add(_status);
            header.Add(_revert = Button("Reload", Revert));
            header.Add(_save = Button("Save", SaveChanges));
            header.Add(_test = Button($"Test Wave {Selection.Wave:00}", () => TestWave(false), "primary"));
            _test.tooltip = $"Start only Night {Selection.Night}, Wave {Selection.Wave} with temporary progress.";

            var split = Box("row");
            split.AddToClassList("planner-split");
            root.Add(split);
            var side = Box("planner-side");
            split.Add(side);
            side.Add(Text("DESIGN", "caption"));
            AddTab("Zombies", PlannerTab.Zombies);
            AddTab("Waves", PlannerTab.Waves);
            AddTab("UV Light", PlannerTab.UvLight);
            AddTab("Guns", PlannerTab.Guns);
            bool waves = _tab == PlannerTab.Waves;
            bool guns = _tab == PlannerTab.Guns;
            if (_tab != PlannerTab.UvLight)
            {
                side.Add(Text(waves ? "NIGHTS" : guns ? "GUNS" : "ZOMBIE TYPES", "caption"));
                _search = new ToolbarSearchField { tooltip = waves ? "Find a night by number" :
                    guns ? "Find a gun by asset name" : "Find a zombie by name" };
                _search.RegisterValueChangedCallback(_ => Populate());
                side.Add(_search);
                side.Add(_list = new ScrollView());
                if (!guns) side.Add(Button(waves ? "+  New night" : "+  New zombie", () =>
                {
                    if (waves) AddWave(false, true);
                    else AddZombie();
                }));
            }

            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            scroll.style.flexGrow = 1;
            scroll.style.flexBasis = 0;
            split.Add(scroll);
            var body = Box("planner-body");
            scroll.Add(body);
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                scroll.horizontalScrollerVisibility = evt.newRect.width < 680
                    ? ScrollerVisibility.Auto : ScrollerVisibility.Hidden;
                body.style.width = Mathf.Max(680, evt.newRect.width - 1);
            });
            scroll.verticalScroller.valueChanged += y => _scroll = y;
            float offset = _scroll;
            scroll.schedule.Execute(() => scroll.verticalScroller.value = offset);
            _nightTest = null;
            if (_tab == PlannerTab.UvLight) DrawUvLight(body);
            else if (guns) DrawGun(body);
            else if (waves)
            {
                string total = Selection.Count == 1 ? "1 WAVE" : $"{Selection.Count} WAVES";
                body.Add(Text($"NIGHT {Selection.Night:00}    /    {total}", "eyebrow"));
                if (_wave) WaveActions(body);
                DrawWave(body);
            }
            else
            {
                body.Add(Text("ZOMBIE DESIGNER", "eyebrow"));
                if (_enemy) DrawZombie(body);
                else body.Add(Text("Create a zombie to get started.", "muted"));
            }
            Populate();
            UpdateStatus();
            split.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);

            void AddTab(string label, PlannerTab target)
            {
                var tab = Button(label, () => { _tab = target; _scroll = 0; Refresh(); }, "planner-tab");
                tab.EnableInClassList("selected", target == _tab);
                side.Add(tab);
            }
        }

        private void DrawUvLight(VisualElement body)
        {
            body.Add(Text("SHELTER ABILITY    /    ALL NIGHTS", "eyebrow"));
            var card = Box("card");
            card.AddToClassList("stat-settings");
            body.Add(card);
            card.Add(Text("UV Light", "title"));
            card.Add(Text("DPS applies to each zombie in range. A 100% slow stops movement. Cooldown starts on activation.", "muted"));
            var campaign = _campaign;
            AddInteger("Damage per second (HP)", "_uvDamagePerSecond", campaign.UvDamagePerSecond);
            AddNumber("Movement speed reduction (%)", "_uvSlowPercent", campaign.UvSlowPercent);
            AddNumber("Beam radius (world units)", "_uvRadius", campaign.UvRadius);
            AddNumber("Duration (seconds)", "_uvDuration", campaign.UvDuration);
            AddNumber("Cooldown (seconds)", "_uvCooldown", campaign.UvCooldown);
            AddInteger("Power per activation", "_uvPowerCost", campaign.UvPowerCost);

            void AddInteger(string label, string property, int value)
            {
                var input = new IntegerField(label) { name = property, value = value, isDelayed = true };
                input.RegisterValueChangedCallback(evt =>
                    Edit(campaign, "Edit UV Light", data => data.FindProperty(property).intValue = evt.newValue));
                card.Add(input);
            }

            void AddNumber(string label, string property, float value)
            {
                var input = new FloatField(label) { name = property, value = value, isDelayed = true };
                input.RegisterValueChangedCallback(evt =>
                    Edit(campaign, "Edit UV Light", data => data.FindProperty(property).floatValue = evt.newValue));
                card.Add(input);
            }
        }

        private void Populate()
        {
            if (_tab == PlannerTab.UvLight) return;
            _list.Clear();
            if (_tab == PlannerTab.Waves)
            {
                int current = Selection.Night;
                for (int i = 1; i <= _campaign.NightCount; i++)
                {
                    int night = i;
                    int count = _campaign.CountForNight(i);
                    Item($"Night {i:00}", count == 1 ? "1 wave" : $"{count} waves", i == current,
                        () => SelectWave(_campaign.ForWave(_campaign.FirstWaveOfNight(night))));
                }
            }
            else if (_tab == PlannerTab.Guns)
            {
                foreach (var gun in _draft.Guns)
                    Item(gun.name, gun.Enabled ? "" : "Off", gun == _gun, () =>
                    {
                        _gun = gun;
                        _scroll = 0;
                        Refresh();
                    });
            }
            else foreach (var enemy in _enemies)
                Item(enemy.DisplayName, $"{enemy.Health} HP", enemy == _enemy, () =>
                {
                    _enemy = enemy;
                    _scroll = 0;
                    Refresh();
                });
            if (_list.childCount == 0) _list.Add(Text("No matches", "muted"));

            void Item(string name, string info, bool selected, Action action)
            {
                if ((name ?? "").IndexOf(_search.value ?? "", StringComparison.OrdinalIgnoreCase) < 0) return;
                var item = Button("", action, "planner-item");
                item.tooltip = name;
                item.Add(Text(name, "item-name"));
                item.Add(Text(info, "item-info"));
                item.EnableInClassList("selected", selected);
                _list.Add(item);
                if (selected) item.schedule.Execute(() => _list.ScrollTo(item));
            }
        }

        private void UpdateStatus()
        {
            string error = _draft.Error();
            bool playing = EditorApplication.isPlayingOrWillChangePlaymode;
            _status.text = playing ? "Play Mode" : error ?? (hasUnsavedChanges ? "Unsaved changes" : "All changes saved");
            _status.tooltip = _status.text;
            _status.EnableInClassList("warning", error != null || hasUnsavedChanges);
            _save.SetEnabled(!playing && error == null && hasUnsavedChanges);
            _test.SetEnabled(!playing && error == null && _wave);
            _nightTest?.SetEnabled(_test.enabledSelf);
            _revert.text = hasUnsavedChanges ? "Revert" : "Reload";
            _revert.SetEnabled(!playing);
        }

        private void SelectWave(WaveDefinition wave)
        {
            _tab = PlannerTab.Waves;
            _wave = wave;
            _scroll = 0;
            Refresh();
        }

        private void WaveActions(VisualElement body)
        {
            var (night, local, count) = Selection;
            int first = _campaign.FirstWaveOfNight(night);
            var tabs = Box("row");
            tabs.AddToClassList("wave-tabs");
            body.Add(tabs);
            for (int i = 1; i <= count; i++)
            {
                var wave = _campaign.ForWave(first + i - 1);
                var tab = Button($"Wave {i:00}", () => SelectWave(wave), "wave-tab");
                tab.EnableInClassList("selected", i == local);
                tabs.Add(tab);
            }
            tabs.Add(Button("+ New wave", () => AddWave(false), "new-wave"));

            var line = Box("row");
            line.AddToClassList("wave-actions");
            body.Add(line);
            line.Add(Text($"Wave {local:00}", "wave-name"));
            AddAction(Button("Earlier", () => Move(-1)), local > 1);
            AddAction(Button("Later", () => Move(1)), local < count);
            line.Add(Button("Duplicate", () => AddWave(true)));
            AddAction(Button(count > 1 ? "Remove" : "Remove night", RemoveWave),
                count > 1 || _campaign.NightCount > 1);
            var test = Button("Test night", () => TestWave(true), "night-test");
            test.tooltip = $"Run all {count} waves from the beginning of Night {night} with temporary progress.";
            line.Add(test);
            _nightTest = test;

            void AddAction(Button action, bool enabled) { action.SetEnabled(enabled); line.Add(action); }

            void Move(int step)
            {
                Edit(_campaign, "Move wave", data => data.FindProperty("_waves").MoveArrayElement(Index, Index + step));
                Refresh();
            }
        }

        // Change membership and the ordered wave references in the same undo operation.
        private SerializedProperty NightCounts(SerializedObject data)
        {
            var counts = data.FindProperty("_nightWaveCounts");
            if (counts.arraySize == 0)
            {
                counts.arraySize = _campaign.Waves.Count;
                for (int i = 0; i < counts.arraySize; i++) counts.GetArrayElementAtIndex(i).intValue = 1;
            }
            return counts;
        }

        private void RemoveWave()
        {
            var (night, local, count) = Selection;
            int index = Index;
            string target = count == 1 ? $"Night {night:00}" : $"Wave {local:00} from Night {night:00}";
            if (!EditorUtility.DisplayDialog("Remove from campaign?", $"Remove {target}? Later entries move up. Existing asset files are kept.", "Remove", "Cancel")) return;
            Edit(_campaign, "Remove wave", data =>
            {
                var counts = NightCounts(data);
                if (count == 1) counts.DeleteArrayElementAtIndex(night - 1);
                else counts.GetArrayElementAtIndex(night - 1).intValue--;
                var waves = data.FindProperty("_waves");
                waves.GetArrayElementAtIndex(index).objectReferenceValue = null;
                waves.DeleteArrayElementAtIndex(index);
            });
            SelectWave(_campaign.ForWave(count > 1 && local == count ? index : index + 1));
        }

        private void AddWave(bool duplicate, bool newNight = false)
        {
            var (night, local, count) = Selection;
            int insert = newNight ? _campaign.Waves.Count : Index + 1 + (duplicate ? 0 : count - local);
            var wave = _draft.Add<WaveDefinition>(duplicate ? _wave : null);
            if (!duplicate)
            {
                using var settings = new SerializedObject(wave);
                AppendGroup(settings, _enemies.FirstOrDefault());
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            Edit(_campaign, newNight ? "Add night" : "Add wave", data =>
            {
                var counts = NightCounts(data);
                if (newNight)
                {
                    int lastNight = counts.arraySize++;
                    counts.GetArrayElementAtIndex(lastNight).intValue = 1;
                }
                else counts.GetArrayElementAtIndex(night - 1).intValue++;
                var waves = data.FindProperty("_waves");
                int last = waves.arraySize++;
                waves.GetArrayElementAtIndex(last).objectReferenceValue = wave;
                if (insert < last) waves.MoveArrayElement(last, insert);
            });
            SelectWave(wave);
        }

        private void AddZombie()
        {
            Undo.RegisterCompleteObjectUndo(this, "Add zombie");
            _enemy = _draft.Add<EnemyDefinition>();
            int i = _enemies.Count;
            while (_enemies.Any(e => e.DisplayName == $"Zombie {i:00}")) i++;
            using var settings = new SerializedObject(_enemy);
            settings.FindProperty("_id").stringValue = Guid.NewGuid().ToString("N");
            settings.FindProperty("_displayName").stringValue = $"Zombie {i:00}";
            settings.ApplyModifiedPropertiesWithoutUndo();
            hasUnsavedChanges = true;
            _scroll = 0;
            Refresh();
        }

        private void Revert()
        {
            if (!hasUnsavedChanges || EditorUtility.DisplayDialog("Revert all edits?", "Discard all unsaved Game Planner changes?", "Revert", "Cancel"))
                DiscardChanges();
        }

        public override void DiscardChanges()
        {
            Undo.ClearUndo(this);
            int number = Index + 1;
            string id = _enemy ? _enemy.Id : null;
            string gunId = _gun ? _gun.Id : null;
            _draft.Dispose();
            _draft.Load();
            _wave = _campaign ? _campaign.ForWave(number) : null;
            _enemy = _enemies.Find(e => e.Id == id);
            _gun = _draft.Guns.FirstOrDefault(g => g.Id == gunId);
            base.DiscardChanges();
            Refresh();
        }

        public override void SaveChanges()
        {
            if (_draft.Error() != null) return;
            if (ExternalChanges()) return;
            _draft.Save();
            Undo.ClearUndo(this);
            base.SaveChanges();
            UpdateStatus();
        }

        private void TestWave(bool entireNight)
        {
            if (ExternalChanges()) return;
            if (hasUnsavedChanges)
            {
                if (!EditorUtility.DisplayDialog("Save before testing?", "Save all planner changes and start a temporary run?", "Save and test", "Cancel")) return;
                SaveChanges();
                if (hasUnsavedChanges) return;
            }
            PlannerPreview.Launch(entireNight ? _campaign.FirstWaveOfNight(Selection.Night) : Index + 1, entireNight);
        }

        private bool ExternalChanges()
        {
            if (!_draft.HasExternalChanges()) return false;
            EditorUtility.DisplayDialog("Project assets changed",
                "Another edit changed a planner asset. Copy any draft values you want to keep, then use Revert or Reload to refresh the planner.", "OK");
            return true;
        }
    }
}
