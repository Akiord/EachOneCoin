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
            var title = card.Find("Header/Title").GetComponent<TMP_Text>();
            var header = card.Find("Header");
            var strip = card.Find("SettingsTabs") as RectTransform;
            if (strip == null)
            {
                strip = Layout(card, "SettingsTabs", false);
                strip.SetSiblingIndex(body.GetSiblingIndex());
                var layout = strip.GetComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(28, 28, 12, 0);
                layout.spacing = 8f;
                layout.childForceExpandWidth = true;
            }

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
            int[] breaks = { 0, 2, 5, 9, 11 }; // Last row is the shared Back button.
            int count = BootSetupCommon.FindDeepChild(body, Settings[9][0]) != null ? 4 : 3;
            var tabs = new SettingsTabsView.Tab[count];
            for (int i = 0; i < count; i++)
            {
                string key = keys[i];
                var content = body.Find(key + "Page") as RectTransform;
                if (content == null)
                {
                    content = Layout(body, key + "Page", true);
                    content.GetComponent<VerticalLayoutGroup>().spacing = body.GetComponent<VerticalLayoutGroup>().spacing;
                }
                for (int row = breaks[i]; row < breaks[i + 1]; row++)
                {
                    var rowRoot = BootSetupCommon.FindDeepChild(body, Settings[row][0]);
                    if (rowRoot == null) throw new System.InvalidOperationException("Missing settings row: " + Settings[row][0]);
                    while (rowRoot.parent != body && rowRoot.parent != content) rowRoot = rowRoot.parent;
                    if (rowRoot.parent != content) rowRoot.SetParent(content, false);
                }
                content.gameObject.SetActive(i == 0);
                var button = MakeTab(strip, key + "Tab", captions[i], title.font, i == 0);
                tabs[i] = new SettingsTabsView.Tab
                {
                    button = button,
                    label = button.GetComponentInChildren<TMP_Text>(true),
                    content = content.gameObject
                };
            }
            // Reserve four rows so the footer stays in place as the shorter tabs open.
            var size = body.GetComponent<LayoutElement>() ?? body.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 227;
            var view = root.GetComponent<SettingsTabsView>() ?? root.AddComponent<SettingsTabsView>();
            view.Bind(tabs, hint.gameObject);
            UnityEditor.EditorUtility.SetDirty(view);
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

        private static Button MakeTab(RectTransform parent, string name, string caption, TMP_FontAsset font, bool selected)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.GetComponent<Button>();
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            obj.transform.SetParent(parent, false);
            var element = obj.GetComponent<LayoutElement>();
            element.preferredWidth = 96;
            element.preferredHeight = 38;
            element.flexibleWidth = 1;
            var button = obj.GetComponent<Button>();
            button.targetGraphic = obj.GetComponent<Image>();
            button.image.color = selected ? UiPaperKitCommon.Cobalt : new Color32(54, 48, 36, 16);
            // Shoulder input owns the tab strip, vertical moves stay in the page's focus scope.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = BootSetupCommon.CreateTmpChild(obj.transform, "Label", caption, font, 16f,
                selected ? Color.white : UiPaperKitCommon.InkPrimary, TextAlignmentOptions.Center);
            label.characterSpacing = 5f;
            label.raycastTarget = false;
            BootSetupCommon.StretchFull(label.rectTransform);
            return button;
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
