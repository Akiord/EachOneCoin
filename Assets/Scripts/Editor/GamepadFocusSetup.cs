using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    internal static class GamepadFocusSetup
    {
        private static readonly string[][] Settings =
        {
            new[] { "VolumeSlider" },
            new[] { "MusicVolumeSlider" },
            new[] { "ResolutionDropdown" },
            new[] { "FrameRateDropdown" },
            new[] { "FullScreenToggle" },
            new[] { "AimSeg0", "AimSeg1", "AimSeg2", "AimSeg3" },
            new[] { "PromptsToggle" },
            new[] { "KeyboardBindingsButton" },
            new[] { "TouchLayoutButton" },
            new[] { "TutorialButton" },
            new[] { "ClearHistoryButton" },
            new[] { "ResetSettingsButton" },
            new[] { "BackButton" }
        };

        private static readonly string[][] Wardrobe =
        {
            new[] { "SaveNameButton" },
            new[] { "PrevButton", "NextButton" },
            new[] { "PresetButton_0" },
            new[] { "PresetButton_1" },
            new[] { "PresetButton_2" },
            new[] { "PresetButton_3" },
            new[] { "PresetButton_4" },
            new[] { "ColorButton_0", "ColorButton_1", "ColorButton_2", "ColorButton_3" },
            new[] { "BackButton" }
        };

        public static void ConfigureSettings(GameObject root)
        {
            Apply(root, Settings);
            var body = (RectTransform)BootSetupCommon.FindDeepChild(root.transform, "Body");
            var card = body.parent;
            var header = card.Find("Header");
            var title = header.Find("Title").GetComponent<TMP_Text>();
            var strip = (header.Find("SettingsTabs") ?? card.Find("SettingsTabs")) as RectTransform;
            if (strip == null) strip = Layout(header, "SettingsTabs", false);
            LayoutSettingsCard(body, strip);

            var hint = header.Find("ShoulderHint");
            if (hint == null)
            {
                var label = BootSetupCommon.CreateTmpChild(header, "ShoulderHint", "LB / RB  切换",
                    title.font, 13f, UiPaperKitCommon.InkMuted, TextAlignmentOptions.MidlineRight);
                label.raycastTarget = false;
                var space = label.gameObject.AddComponent<LayoutElement>();
                space.preferredWidth = 130;
                space.preferredHeight = 28;
                hint = label.transform;
                hint.gameObject.SetActive(false);
            }

            string[] keys = { "Audio", "Display", "Input", "Other" };
            string[] captions = { "声音", "显示", "操作", "其他" };
            int[] breaks = { 0, 2, 5, 9, 12 }; // Last row is the shared Back button.
            int count = BootSetupCommon.FindDeepChild(body, Settings[9][0]) != null ? 4 : 3;
            var tabs = new SettingsTabsView.Tab[count];
            for (int i = 0; i < count; i++)
            {
                string key = keys[i];
                var content = body.Find(key + "Page") as RectTransform;
                if (content == null) content = Layout(body, key + "Page", true);
                LayoutPage(content);
                for (int row = breaks[i]; row < breaks[i + 1]; row++)
                {
                    var rowRoot = BootSetupCommon.FindDeepChild(body, Settings[row][0]);
                    if (rowRoot == null && Settings[row][0] == "ResetSettingsButton") continue;
                    if (rowRoot == null) throw new System.InvalidOperationException("Missing settings row: " + Settings[row][0]);
                    while (rowRoot.parent != body && rowRoot.parent != content) rowRoot = rowRoot.parent;
                    if (rowRoot.parent != content) rowRoot.SetParent(content, false);
                }
                content.gameObject.SetActive(i == 0);
                tabs[i] = MakeTab(strip, key + "Tab", captions[i], title.font, content.gameObject);
            }
            foreach (var slider in body.GetComponentsInChildren<Slider>(true))
            {
                // The handle stretches vertically. A positive size delta intrudes on the next row.
                slider.handleRect.sizeDelta = new Vector2(22, 0);
                var track = slider.transform.Find("Background").GetComponent<Image>();
                track.raycastTarget = true;
                track.raycastPadding = new Vector4(0, -20, 0, -20);
            }
            foreach (var label in body.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name == "RockerStateText" || label.GetComponentInParent<TMP_Dropdown>(true) != null)
                    label.fontSize = 12.5f;
                else if (label.name == "Label" && label.GetComponentInParent<Toggle>(true) != null)
                    label.fontSize = 14;
            }
            var view = root.GetComponent<SettingsTabsView>() ?? root.AddComponent<SettingsTabsView>();
            var aboutPage = body.Find("AboutPage");
            if (aboutPage != null)
            {
                System.Array.Resize(ref tabs, tabs.Length + 1);
                tabs[tabs.Length - 1] = MakeTab(strip, "AboutTab", "关于我们", title.font, aboutPage.gameObject);
                strip.Find("AboutTab").GetComponent<LayoutElement>().preferredWidth = 80;
                tabs[tabs.Length - 1].label.characterSpacing = 2;
            }
            view.Bind(tabs, hint.gameObject, UiPaperKitCommon.InkMuted);
            UnityEditor.EditorUtility.SetDirty(view);
        }

        // Match the original bindings card. Header and footer stay fixed on short pages.
        private static void LayoutSettingsCard(RectTransform body, RectTransform strip)
        {
            var card = (RectTransform)body.parent;
            card.sizeDelta = new Vector2(760, 440);
            card.Find("TopAccentStrip").GetComponent<Image>().color = UiPaperKitCommon.Cobalt;
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(30, 30, 4, 0);
            var header = card.Find("Header").GetComponent<HorizontalLayoutGroup>();
            header.padding = new RectOffset(0, 0, 14, 12);
            var title = header.transform.Find("Title").GetComponent<LayoutElement>();
            title.minHeight = title.preferredHeight = 32;
            strip.SetParent(header.transform, false);
            strip.SetAsLastSibling();
            var layout = strip.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset();
            layout.spacing = 10;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childForceExpandWidth = false;
            var footer = card.Find("Footer").GetComponent<HorizontalLayoutGroup>();
            footer.padding = new RectOffset(0, 0, 21, 23);
            var close = footer.transform.Find("BackButton").GetComponent<LayoutElement>();
            close.minWidth = close.preferredWidth = 68;
            close.minHeight = close.preferredHeight = 34;

            var rows = body.GetComponent<VerticalLayoutGroup>();
            rows.padding = new RectOffset(0, 0, 15, 15);
            rows.spacing = 6;
            var size = body.GetComponent<LayoutElement>() ?? body.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 298;
            foreach (var link in body.GetComponentsInChildren<Button>(true))
            {
                var secondary = link.transform.Find("SubLabel") as RectTransform;
                if (secondary == null) continue;
                var main = (RectTransform)link.transform.Find("Label");
                main.offsetMin = new Vector2(4, 0);
                main.offsetMax = new Vector2(-180, 0);
                secondary.offsetMin = new Vector2(140, 0);
                secondary.offsetMax = new Vector2(-4, 0);

                var rule = link.transform.Find("RowDivider") ?? link.transform.Find("TopRule");
                rule.name = "RowDivider";
                rule.GetComponent<Image>().color = UiPaperKitCommon.InkRowDivider;
                var rect = (RectTransform)rule;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.right;
                rect.pivot = new Vector2(0.5f, 0);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.up;
            }
        }

        private static void LayoutPage(RectTransform content)
        {
            var grid = content.GetComponent<GridLayoutGroup>();
            if (grid != null) Object.DestroyImmediate(grid);
            var stack = content.GetComponent<VerticalLayoutGroup>() ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = 6;
            stack.childAlignment = TextAnchor.UpperCenter;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
        }

        private static RectTransform Layout(Transform parent, string name, bool vertical)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            HorizontalOrVerticalLayoutGroup group = vertical
                ? (HorizontalOrVerticalLayoutGroup)obj.AddComponent<VerticalLayoutGroup>()
                : obj.AddComponent<HorizontalLayoutGroup>();
            group.childAlignment = TextAnchor.UpperCenter;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return (RectTransform)obj.transform;
        }

        private static SettingsTabsView.Tab MakeTab(RectTransform parent, string name, string caption,
            TMP_FontAsset font, GameObject content)
        {
            var existing = parent.Find(name);
            var obj = existing != null ? existing.gameObject
                : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            if (existing == null) obj.transform.SetParent(parent, false);

            var element = obj.GetComponent<LayoutElement>();
            element.preferredWidth = 54;
            element.preferredHeight = 30;
            element.flexibleWidth = 0;
            var button = obj.GetComponent<Button>();
            var hit = obj.GetComponent<Image>();
            hit.color = Color.clear;
            hit.raycastPadding = new Vector4(-4, -7, -4, -7);
            hit.raycastTarget = true;
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            // Shoulder input owns the strip; vertical moves stay in the content's focus scope.
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
                label = BootSetupCommon.CreateTmpChild(obj.transform, "Label", caption, font, 14f,
                    UiPaperKitCommon.InkSecondary, TextAlignmentOptions.Center);
            label.text = caption;
            label.fontSize = 14f;
            label.characterSpacing = 8f;
            label.raycastTarget = false;
            var line = obj.transform.Find("Underline");
            var underline = line != null ? line.GetComponent<Image>()
                : BootSetupCommon.CreateImageChild(obj.transform, "Underline", UiPaperKitCommon.Cobalt, null);
            underline.color = UiPaperKitCommon.Cobalt;
            underline.raycastTarget = false;

            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(0, 4);
            label.rectTransform.offsetMax = Vector2.zero;
            var rule = underline.rectTransform;
            rule.anchorMin = Vector2.zero;
            rule.anchorMax = Vector2.right;
            rule.pivot = new Vector2(0.5f, 0);
            rule.offsetMin = Vector2.zero;
            rule.offsetMax = new Vector2(0, 2);
            return new SettingsTabsView.Tab { button = button, label = label, underline = underline, content = content };
        }

        public static void ConfigureBindings(GameObject root)
        {
            Apply(root, new[]
            {
                new[] { "KeyboardTabButton", "DeviceButton" },
                new[] { "Binding0", "Binding1" },
                new[] { "Binding2", "Binding3" },
                new[] { "Binding4", "Binding5" },
                new[] { "Binding6", "Binding7" },
                new[] { "Binding8" },
                new[] { "ResetButton", "CloseButton" }
            });
            foreach (string name in new[] { "KeyboardTabButton", "DeviceButton" })
            {
                var tab = BootSetupCommon.FindDeepChild(root.transform, name).GetComponent<Button>();
                tab.image.raycastPadding = new Vector4(-4, -7, -4, -7);
            }
        }

        public static void ConfigureWardrobe(GameObject root) => Apply(root, Wardrobe);

        private static void Apply(GameObject root, string[][] rows)
        {
            if (!root.TryGetComponent<GamepadFocusScope>(out _)) root.AddComponent<GamepadFocusScope>();
            var controls = root.GetComponentsInChildren<Selectable>(true);
            for (int row = 0; row < rows.Length; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    string key = rows[row][column];
                    var control = System.Array.Find(controls, c => c.name == key);
                    if (control == null) continue; // Arena does not include Boot-only actions.
                    if (!control.TryGetComponent<GamepadFocusItem>(out var item))
                        item = control.gameObject.AddComponent<GamepadFocusItem>();
                    item.SetOrder(row * 10, column);
                    UnityEditor.EditorUtility.SetDirty(item);
                }
            }
            var ring = root.GetComponentInChildren<GamepadFocusRing>(true);
            if (ring == null)
            {
                var child = new GameObject("GamepadFocusRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(GamepadFocusRing));
                child.layer = root.layer;
                var rect = (RectTransform)child.transform;
                rect.SetParent(root.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                ring = child.GetComponent<GamepadFocusRing>();
                ring.raycastTarget = false;
            }
            ring.transform.SetAsLastSibling();
        }
    }
}
