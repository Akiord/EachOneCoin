using System;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    internal static class BootAboutAndResetSetup
    {
        private const string Path = "Assets/Prefabs/UI/Boot/SettingsPanel.prefab";
        private const string IconPath = "Assets/Art/EachOneCoinGameIcon.png";

        private static void AddAboutIcon(RectTransform page)
        {
            if (page.Find("AboutGameIcon") != null)
                throw new InvalidOperationException("About icon already exists.");
            var texture = AssetDatabase.LoadAssetAtPath<Texture>(IconPath);
            if (texture == null) throw new InvalidOperationException("Missing game icon: " + IconPath);

            foreach (string name in new[] { "AboutTeam", "AboutMembers" })
            {
                var child = page.Find(name);
                var label = child != null ? child.GetComponent<TMP_Text>() : null;
                if (label == null) throw new InvalidOperationException("Missing about text: " + name);
                var margin = label.margin;
                margin.z = Mathf.Max(margin.z, 118f);
                label.margin = margin;
            }

            var icon = new GameObject("AboutGameIcon", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(RawImage), typeof(LayoutElement));
            icon.transform.SetParent(page, false);
            var rect = (RectTransform)icon.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-8, -8);
            rect.sizeDelta = new Vector2(96, 96);
            icon.GetComponent<LayoutElement>().ignoreLayout = true;
            var image = icon.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        [MenuItem("Tools/EachOneCoin/设置/添加关于页面图标")]
        public static void ApplyAboutIcon()
        {
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                RectTransform page = null;
                foreach (var rect in root.GetComponentsInChildren<RectTransform>(true))
                    if (rect.name == "AboutPage") { page = rect; break; }
                if (page == null) throw new InvalidOperationException("Missing AboutPage");
                AddAboutIcon(page);
                PrefabUtility.SaveAsPrefabAsset(root, Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Tools/EachOneCoin/设置/装配关于与恢复设置")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                Transform Find(string name)
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name == name) return t;
                    throw new InvalidOperationException("Missing " + name);
                }

                void Clear(Button button)
                {
                    while (button.onClick.GetPersistentEventCount() > 0)
                        UnityEventTools.RemovePersistentListener(button.onClick, 0);
                }

                var tabs = root.GetComponent<SettingsTabsView>();
                var existingTabs = new SerializedObject(tabs);
                var entries = existingTabs.FindProperty("tabs");
                if (Find("SettingsTabs").Find("AboutTab") != null || root.GetComponent<ResetSettingsView>() != null)
                    throw new InvalidOperationException("Setup already exists; refusing to replace it.");

                var otherPage = Find("OtherPage");
                var template = Find("TutorialButton");
                var reset = UnityEngine.Object.Instantiate(template.gameObject, otherPage, false);
                reset.name = "ResetSettingsButton";
                var resetButton = reset.GetComponent<Button>();
                Clear(resetButton);
                var resetTexts = reset.GetComponentsInChildren<TMP_Text>(true);
                foreach (var label in resetTexts)
                    if (label.name == "Label") label.text = "恢复所有设置";
                    else if (label.name == "SubLabel") label.text = "保留按键绑定与触屏位置";
                reset.GetComponent<GamepadFocusItem>().SetOrder(105);

                var modal = UnityEngine.Object.Instantiate(Find("HistoryConfirmation").gameObject, root.transform, false);
                modal.name = "ResetSettingsConfirmation";
                modal.SetActive(false);
                Button cancel = null, confirm = null;
                foreach (var t in modal.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "CancelButton") cancel = t.GetComponent<Button>();
                    if (t.name == "ConfirmButton") confirm = t.GetComponent<Button>();
                    var label = t.GetComponent<TMP_Text>();
                    if (label == null) continue;
                    if (t.name == "Warning") label.text = "恢复音量、显示、操作提示、辅助瞄准与摇杆模式。\n自定义按键绑定和触屏按键位置将保留。\n昵称、外观、成就、教程进度和录像不会改变。";
                    else if (t.name == "HeaderTitle") label.text = "恢复所有设置";
                    else if (t.name == "EnLabel") label.text = "RESET";
                    else if (t.name == "Label" && t.parent.name == "ContentRow") label.text = "确认恢复";
                }
                if (cancel == null || confirm == null) throw new InvalidOperationException("Missing confirmation buttons");
                Clear(cancel);
                Clear(confirm);
                var resetView = root.AddComponent<ResetSettingsView>();
                var resetData = new SerializedObject(resetView);
                resetData.FindProperty("resetButton").objectReferenceValue = resetButton;
                resetData.FindProperty("confirmationPanel").objectReferenceValue = modal;
                resetData.FindProperty("cancelButton").objectReferenceValue = cancel;
                resetData.FindProperty("confirmButton").objectReferenceValue = confirm;
                resetData.ApplyModifiedPropertiesWithoutUndo();

                var body = otherPage.parent;
                var aboutPage = new GameObject("AboutPage", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                aboutPage.transform.SetParent(body, false);
                var vertical = aboutPage.GetComponent<VerticalLayoutGroup>();
                vertical.spacing = 6;
                vertical.childControlWidth = true;
                vertical.childControlHeight = true;
                vertical.childForceExpandWidth = true;
                vertical.childForceExpandHeight = false;
                var font = Find("Title").GetComponent<TMP_Text>().font;
                TMP_Text Label(string name, string value, float height)
                {
                    var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
                    obj.transform.SetParent(aboutPage.transform, false);
                    var label = obj.GetComponent<TextMeshProUGUI>();
                    label.font = font;
                    label.text = value;
                    label.fontSize = 16;
                    label.color = UiPaperKitCommon.InkPrimary;
                    label.raycastTarget = false;
                    obj.GetComponent<LayoutElement>().preferredHeight = height;
                    return label;
                }
                Label("AboutTeam", "Eachone", 32);
                Label("AboutMembers", "", 110);
                Label("AboutVersion", "", 26);
                AddAboutIcon((RectTransform)aboutPage.transform);
                var linkObj = UnityEngine.Object.Instantiate(template.gameObject, aboutPage.transform, false);
                linkObj.name = "AboutRepositoryButton";
                var link = linkObj.GetComponent<Button>();
                Clear(link);
                foreach (var label in linkObj.GetComponentsInChildren<TMP_Text>(true))
                    if (label.name == "Label") label.text = "项目仓库";
                    else if (label.name == "SubLabel") label.text = "github.com/Akiord/EachOneCoin";
                linkObj.GetComponent<GamepadFocusItem>().SetOrder(10);
                var about = root.AddComponent<AboutPageView>();
                UnityEventTools.AddPersistentListener(link.onClick, about.OpenRepository);
                aboutPage.SetActive(false);

                var strip = Find("SettingsTabs");
                var tabObj = UnityEngine.Object.Instantiate(Find("OtherTab").gameObject, strip, false);
                tabObj.name = "AboutTab";
                var tabButton = tabObj.GetComponent<Button>();
                Clear(tabButton);
                var tabLabel = tabObj.GetComponentInChildren<TMP_Text>(true);
                tabLabel.text = "关于我们";
                tabLabel.characterSpacing = 2;
                tabObj.GetComponent<LayoutElement>().preferredWidth = 80;
                entries.arraySize++;
                var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("button").objectReferenceValue = tabButton;
                entry.FindPropertyRelative("label").objectReferenceValue = tabLabel;
                entry.FindPropertyRelative("underline").objectReferenceValue = tabObj.transform.Find("Underline").GetComponent<Image>();
                entry.FindPropertyRelative("content").objectReferenceValue = aboutPage;
                existingTabs.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
