using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace Survive.Menus
{
    public static partial class MenuBuilder
    {
        private static GameObject CreateSettings(MainMenuView view, MenuTheme theme)
        {
            var settings = view.gameObject.AddComponent<MenuAudioSettings>();
            settings.Configure(AssetDatabase.LoadAssetAtPath<AudioMixer>(Root + "/Audio/Menu.mixer"));
            var panel = Stretch("SettingsPanel", view.transform);
            panel.gameObject.SetActive(false);
            var shade = Stretch("Shade", panel);
            shade.sizeDelta = new Vector2(1080, 1080);
            Paint(shade, new Color(0, 0, 0, .39f));
            var controls = Box("Controls", panel, 1120, 1000);
            controls.anchorMin = controls.anchorMax = new Vector2(0, .5f);
            controls.anchoredPosition = new Vector2(644, 0);
            var group = controls.gameObject.AddComponent<CanvasGroup>();
            var paper = At("Paper", controls, 1540, 1080, 120, 0);
            Region(paper, theme.TitleTexture, 0, 0, theme.TitleTexture.width, theme.TitleTexture.height);
            paper.GetComponent<RawImage>().material = MenuMaterial("Paper", "Survive/Menu Paper");

            var rule = new Color32(222, 193, 145, 85);
            Label(At("Heading", controls, 360, 110, 367, 436), "تنظیمات", 82, theme)
                .alignment = TextAlignmentOptions.Right;
            Paint(At("Rule", controls, 790, 2, -143, 431), rule);
            var tabs = At("Tabs", controls, 1100, 100, 0, 317);
            var captions = new[] { "صدا", "گرافیک", "بازی", "دسترسی‌پذیری" };
            for (int i = 0; i < captions.Length; i++)
            {
                var tab = At("Tab" + i, tabs, 270, 94, 411 - 274 * i, 0);
                if (i == 0) Paint(tab, theme.Primary).material = theme.Brush;
                var text = Label(Stretch("Caption", tab), captions[i], 52, theme);
                if (i != 0) text.color = new Color32(165, 162, 151, 215);
            }

            var audio = Stretch("Audio", controls);
            var names = new[] { "صدای اصلی", "موسیقی", "جلوه‌های صوتی", "صدای شخصیت‌ها", "صدای محیط" };
            var sliders = new Slider[names.Length];
            var values = new TMP_Text[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var channel = (AudioChannel)i;
                var row = At(channel.ToString(), audio, 1100, 98, 0, 201 - i * 100);
                Label(At("Caption", row, 350, 96, 365, 0), names[i], 52, theme)
                    .alignment = TextAlignmentOptions.Right;
                values[i] = Label(At("Value", row, 145, 90, -480, 0), "100%", 46, theme);
                sliders[i] = VolumeSlider(row, channel, theme);
            }

            Paint(At("Rule", audio, 1080, 2, 0, -259), rule);
            var mute = SettingsToggle(At("MuteToggle", audio, 438, 98, 333, -319),
                "قطع همه صداها", theme, false);

            var reset = PanelButton(theme, audio, "ResetButton", "بازنشانی صدا", -366, -319, false);
            AddGameplaySettings(controls, theme);
            var back = PanelButton(theme, controls, "SettingsBackButton", "بازگشت", 368, -439, true);
            UnityEventTools.AddPersistentListener(back.onClick, view.Back);

            var confirmation = CreateConfirmation(panel, theme, "Confirmation",
                "تنظیمات صدا به حالت اولیه برگردد؟", "بازنشانی", out var confirm, out var cancel);
            panel.gameObject.AddComponent<AudioSettingsView>().Configure(settings, sliders, values, mute,
                reset, confirmation, confirm, cancel, group);
            return panel.gameObject;
        }

        public static void AddGameplaySettings(RectTransform controls, MenuTheme theme)
        {
            var audioTab = (RectTransform)controls.Find("Tabs/Tab0");
            var gameTab = (RectTransform)controls.Find("Tabs/Tab2");
            var audioBrush = audioTab.GetComponent<Image>();
            audioBrush.raycastTarget = true;
            var gameBrush = Paint(gameTab, Color.clear, true);
            gameBrush.material = theme.Brush;
            gameTab.GetComponentInChildren<TMP_Text>(true).color = theme.Ink;
            var audioButton = audioTab.gameObject.AddComponent<Button>();
            audioButton.targetGraphic = audioBrush;
            var gameButton = gameTab.gameObject.AddComponent<Button>();
            gameButton.targetGraphic = gameBrush;

            var game = Stretch("Game", controls);
            var passThrough = SettingsToggle(At("ZombiePassThroughToggle", game, 1080, 98, 0, 201),
                "عبور زامبی‌ها از یکدیگر", theme, true);
            Label(At("Description", game, 1056, 90, 0, 110),
                "با روشن بودن این گزینه، همه زامبی‌ها می‌توانند همزمان حمله کنند.", 38, theme)
                .alignment = TextAlignmentOptions.Right;
            game.gameObject.SetActive(false);
            controls.gameObject.AddComponent<GameplaySettingsView>().Configure(audioButton, gameButton,
                controls.Find("Audio").gameObject, game.gameObject, passThrough, theme.Primary);
        }

        private static Toggle SettingsToggle(RectTransform row, string caption, MenuTheme theme, bool isOn)
        {
            int width = (int)row.sizeDelta.x;
            int center = 57 - width / 2;
            var hit = Paint(row, Color.clear, true);
            Label(At("Caption", row, width - 138, 90, 57, 0), caption, 50, theme)
                .alignment = TextAlignmentOptions.Right;
            Paint(At("Border", row, 52, 52, center, 0), theme.Ink);
            Paint(At("Box", row, 44, 44, center, 0), Backdrop);
            var mark = Paint(At("Mark", row, 32, 32, center, 0), new Color32(233, 74, 48, 255));
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = hit;
            toggle.graphic = mark;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.isOn = isOn;
            return toggle;
        }

        private static GameObject CreateConfirmation(Transform parent, MenuTheme theme, string name,
            string question, string action, out Button confirm, out Button cancel)
        {
            var confirmation = Stretch(name, parent);
            Paint(Stretch("Blocker", confirmation), new Color(0, 0, 0, .85f), true);
            Paint(At("Dialog", confirmation, 1000, 380, 0, 0), Backdrop);
            Paint(At("Rule", confirmation, 1000, 4, 0, 190), theme.Primary);
            Label(At("Question", confirmation, 960, 120, 0, 65), question, 58, theme);
            confirm = PanelButton(theme, confirmation, "ConfirmButton", action, 210, -78, true);
            cancel = PanelButton(theme, confirmation, "CancelButton", "انصراف", -210, -78, false);
            confirmation.gameObject.SetActive(false);
            return confirmation.gameObject;
        }

        private static Button PanelButton(MenuTheme theme, Transform parent, string name, string caption,
            int x, int y, bool primary)
        {
            var rect = At(name, parent, 366, 110, x, y);
            var graphic = Paint(rect, primary ? theme.Primary : new Color32(57, 64, 65, 255), true);
            graphic.material = theme.Brush;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            Label(Stretch("Caption", rect), caption, 52, theme);
            return button;
        }

        private static Slider VolumeSlider(Transform parent, AudioChannel channel, MenuTheme theme)
        {
            var rect = At(channel + "Slider", parent, 610, 98, -110, 0);
            Paint(rect, Color.clear, true);
            Paint(At("Track", rect, 558, 12, 0, 0), new Color32(73, 78, 78, 255));
            var fill = Stretch("Fill", At("FillArea", rect, 558, 12, 0, 0));
            Paint(fill, new Color32(207, 52, 34, 255));
            var handle = Box("Handle", At("Travel", rect, 558, 48, 0, 0), 30, 0);
            var thumb = Paint(handle, theme.Ink);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.targetGraphic = thumb;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.value = channel == AudioChannel.Music ? 50 : 100;
            return slider;
        }

        private static RectTransform At(string name, Transform parent, int width, int height, int x, int y)
        {
            var rect = Box(name, parent, width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static Image Paint(RectTransform rect, Color color, bool interactive = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = interactive;
            return image;
        }
    }
}
