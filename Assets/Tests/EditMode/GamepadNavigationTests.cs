using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace EachOneCoin.Tests
{
    public class GamepadNavigationTests
    {
        [Test]
        public void Configure_SkipsInputFieldsDisabledButtonsAndControlsOutsidePage()
        {
            var navigationType = Type.GetType("GamepadNavigation, Assembly-CSharp", true);
            var buttonType = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI", true);
            var inputType = Type.GetType("TMPro.TMP_InputField, Unity.TextMeshPro", true);
            var page = new GameObject("page", typeof(RectTransform));
            var outside = new GameObject("outside", typeof(RectTransform));
            try
            {
                Component CreateControl(string name, Type type, Transform parent, float y)
                {
                    var go = new GameObject(name, typeof(RectTransform));
                    go.transform.SetParent(parent, false);
                    go.transform.position = new Vector3(0f, y, 0f);
                    return go.AddComponent(type);
                }
                var top = CreateControl("top", buttonType, page.transform, 30f);
                var input = CreateControl("input", inputType, page.transform, 20f);
                var bottom = CreateControl("bottom", buttonType, page.transform, 10f);
                CreateControl("outsideButton", buttonType, outside.transform, 25f);
                var configure = navigationType.GetMethod("Configure");
                object Navigation(Component c) => c.GetType().GetProperty("navigation").GetValue(c);
                object Down(Component c) => Navigation(c).GetType().GetProperty("selectOnDown").GetValue(Navigation(c));

                configure.Invoke(null, new object[] { page });
                Assert.That(Down(top), Is.SameAs(bottom));
                Assert.That(Navigation(input).GetType().GetProperty("mode").GetValue(Navigation(input)).ToString(), Is.EqualTo("None"));

                buttonType.GetProperty("interactable").SetValue(bottom, false);
                configure.Invoke(null, new object[] { page });
                Assert.That(Down(top), Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(page);
                UnityEngine.Object.DestroyImmediate(outside);
            }
        }

        private static readonly Type ButtonType = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI", true);
        private static readonly Type SliderType = Type.GetType("UnityEngine.UI.Slider, UnityEngine.UI", true);

        private static void ConfigurePage(GameObject root)
            => Type.GetType("GamepadNavigation, Assembly-CSharp", true).GetMethod("Configure").Invoke(null, new object[] { root });

        private static Component Neighbour(Component source, string direction)
        {
            var navigation = source.GetType().GetProperty("navigation").GetValue(source);
            return (Component)navigation.GetType().GetProperty("selectOn" + direction).GetValue(navigation);
        }

        private static Component Add(GameObject parent, string name, Type type, float x, float y)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent.transform, false);
            var rect = (RectTransform)obj.transform;
            rect.sizeDelta = new Vector2(80, 32);
            rect.anchoredPosition = new Vector2(x, y);
            return obj.AddComponent(type);
        }

        [Test]
        public void DisabledBehavioursCanvasGroupsAndOptedOutButtons_AreSkippedEvenAfterRebuild()
        {
            var page = new GameObject("Page", typeof(RectTransform));
            try
            {
                var source = Add(page, "source", ButtonType, 0, 0);
                var disabled = (Behaviour)Add(page, "disabled", ButtonType, 0, -40);
                var group = Add(page, "group", ButtonType, 0, -80);
                group.gameObject.AddComponent<CanvasGroup>().interactable = false;
                var excluded = Add(page, "excluded", ButtonType, 0, -120);
                var navigation = ButtonType.GetProperty("navigation");
                var value = navigation.GetValue(excluded);
                var mode = value.GetType().GetProperty("mode");
                mode.SetValue(value, Enum.Parse(mode.PropertyType, "None"));
                navigation.SetValue(excluded, value);
                var last = Add(page, "last", ButtonType, 0, -160);
                ConfigurePage(page);
                Assert.That(Neighbour(source, "Down"), Is.SameAs(disabled));
                disabled.enabled = false;
                ConfigurePage(page);
                Assert.That(Neighbour(source, "Down"), Is.SameAs(last));
                Assert.That(mode.GetValue(navigation.GetValue(excluded)).ToString(), Is.EqualTo("None"));
            }
            finally { UnityEngine.Object.DestroyImmediate(page); }
        }

        [Test]
        public void HorizontalSlider_KeepsValueAxisAndCanLeaveVertically()
        {
            var page = new GameObject("Page", typeof(RectTransform));
            try
            {
                var slider = Add(page, "volume", SliderType, 0, 0);
                Add(page, "left", ButtonType, -100, 0);
                Add(page, "right", ButtonType, 100, 0);
                var next = Add(page, "music", SliderType, 0, -45);
                ConfigurePage(page);
                Assert.That(Neighbour(slider, "Left"), Is.Null);
                Assert.That(Neighbour(slider, "Right"), Is.Null);
                Assert.That(Neighbour(slider, "Down"), Is.SameAs(next));
                Assert.That(Neighbour(next, "Up"), Is.SameAs(slider));
            }
            finally { UnityEngine.Object.DestroyImmediate(page); }
        }

        [Test]
        public void SinglePlayerPrefab_ShortRowsClampColumnAndNeverWrapRight()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/SinglePlayerPanel.prefab");
            var page = UnityEngine.Object.Instantiate(prefab);
            try
            {
                page.SetActive(true);
                var viewType = Type.GetType("MatchDifficultyDropdownView, Assembly-CSharp", true);
                var view = page.GetComponentInChildren(viewType, true);
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                Component Option(string axis, int index)
                {
                    var row = viewType.GetField(axis, flags).GetValue(view);
                    var buttons = (Array)row.GetType().GetField("optionButtons", flags).GetValue(row);
                    return (Component)buttons.GetValue(index);
                }
                var highestPaint = Option("paintView", 3);
                var highestCoins = Option("coinView", 2);
                var highestHealth = Option("healthView", 3);
                ConfigurePage(page);
                Assert.That(Neighbour(highestPaint, "Down"), Is.SameAs(highestCoins));
                Assert.That(Neighbour(highestHealth, "Up"), Is.SameAs(highestCoins));
                Assert.That(Neighbour(highestCoins, "Right"), Is.Null);
                Assert.That(Neighbour(highestCoins, "Left"), Is.SameAs(Option("coinView", 1)));
                Assert.That(Neighbour(highestCoins, "Up"), Is.SameAs(Option("paintView", 2)));
                Assert.That(Neighbour(highestCoins, "Down"), Is.SameAs(Option("healthView", 2)));
                Assert.That(Neighbour(Option("aiView", 2), "Right"), Is.Null);
                Assert.That(Neighbour(highestHealth, "Down")?.name, Is.EqualTo("StartMatchButton"));
            }
            finally { UnityEngine.Object.DestroyImmediate(page); }
        }

        [TestCase("Boot")]
        [TestCase("Arena")]
        public void Settings_UpDownTraversesEveryAvailableRowInBothDirections(string owner)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/UI/{owner}/SettingsPanel.prefab");
            var root = UnityEngine.Object.Instantiate(asset);
            try
            {
                root.SetActive(true);
                var controls = root.GetComponentsInChildren<Selectable>(true)
                    .Where(c => c.GetComponent("GamepadFocusItem") != null).ToDictionary(c => c.name);
                var names = new[]
                {
                    "VolumeSlider", "MusicVolumeSlider", "ResolutionDropdown",
                    "FrameRateDropdown", "FullScreenToggle", "AimSeg0",
                    "PromptsToggle", "KeyboardBindingsButton", "TouchLayoutButton",
                    "TutorialButton", "ClearHistoryButton", "BackButton"
                };
                var bodies = root.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "Body");
                Assert.That(bodies.childCount, Is.EqualTo(owner == "Boot" ? 5 : 3));
                var path = new List<Selectable>();
                void OpenGroup(int section, int from, int length)
                {
                    for (int i = 0; i < bodies.childCount; i++) bodies.GetChild(i).gameObject.SetActive(i == section);
                    path.Clear();
                    foreach (string name in names.Skip(from).Take(length).Append(names.Last()))
                    {
                        var control = controls[name];
                        control.gameObject.SetActive(true);
                        control.interactable = true;
                        Assert.That(control.gameObject.activeInHierarchy, Is.True, name);
                        path.Add(control);
                    }
                }
                void Verify()
                {
                    ConfigurePage(root);
                    for (int i = 0; i < path.Count; i++)
                    {
                        var up = i == 0 ? null : path[i - 1];
                        var down = i + 1 == path.Count ? null : path[i + 1];
                        Assert.That(path[i].navigation.selectOnUp, Is.SameAs(up), path[i].name + " up");
                        Assert.That(path[i].navigation.selectOnDown, Is.SameAs(down), path[i].name + " down");
                    }
                }
                OpenGroup(0, 0, 2);
                Verify();
                OpenGroup(1, 2, 3);
                Verify();
                controls["ResolutionDropdown"].gameObject.SetActive(false);
                path.Remove(controls["ResolutionDropdown"]);
                Verify();
                controls["FrameRateDropdown"].interactable = false;
                path.Remove(controls["FrameRateDropdown"]);
                Verify();
                OpenGroup(2, 5, 4);
                Verify();
                Assert.That(controls["AimSeg0"].navigation.selectOnRight, Is.SameAs(controls["AimSeg1"]));
                Assert.That(controls["AimSeg3"].navigation.selectOnDown, Is.SameAs(path[1]));
                if (owner == "Boot")
                {
                    OpenGroup(3, 9, 2);
                    controls["ResetSettingsButton"].gameObject.SetActive(true);
                    path.Insert(path.Count - 1, controls["ResetSettingsButton"]);
                    Verify();
                    OpenGroup(4, 0, 0);
                    controls["AboutRepositoryButton"].gameObject.SetActive(true);
                    path.Insert(0, controls["AboutRepositoryButton"]);
                    Verify();
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void Wardrobe_ShortPageKeepsPagingAndColorsReachable()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/WardrobePanel.prefab");
            var root = UnityEngine.Object.Instantiate(asset);
            try
            {
                root.SetActive(true);
                var buttons = root.GetComponentsInChildren<Button>(true).ToDictionary(b => b.name);
                for (int i = 0; i < 5; i++) buttons["PresetButton_" + i].gameObject.SetActive(i < 2);
                ConfigurePage(root);
                Assert.That(buttons["PrevButton"].navigation.selectOnRight, Is.SameAs(buttons["NextButton"]));
                Assert.That(buttons["NextButton"].navigation.selectOnDown, Is.SameAs(buttons["PresetButton_0"]));
                Assert.That(buttons["PresetButton_1"].navigation.selectOnDown, Is.SameAs(buttons["ColorButton_0"]));
                Assert.That(buttons["ColorButton_3"].navigation.selectOnUp, Is.SameAs(buttons["PresetButton_1"]));
                buttons["NextButton"].interactable = buttons["PrevButton"].interactable = false;
                ConfigurePage(root);
                Assert.That(buttons["PresetButton_0"].navigation.selectOnUp, Is.SameAs(buttons["SaveNameButton"]));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void SettingsPrefab_HorizontalSlidersReserveLeftAndRight()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/SettingsPanel.prefab");
            var page = UnityEngine.Object.Instantiate(prefab);
            try
            {
                page.SetActive(true);
                ConfigurePage(page);
                var sliders = page.GetComponentsInChildren(SliderType, false);
                Assert.That(sliders.Length, Is.GreaterThanOrEqualTo(2));
                foreach (var slider in sliders)
                {
                    Assert.That(Neighbour(slider, "Left"), Is.Null, slider.name);
                    Assert.That(Neighbour(slider, "Right"), Is.Null, slider.name);
                    Assert.That(Neighbour(slider, "Up") ?? Neighbour(slider, "Down"), Is.Not.Null, slider.name);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(page); }
        }

        [Test]
        public void StartPanel_ModeRowAndButtonsUseAuthoredOrder()
        {
            var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/StartPanel.prefab"));
            try
            {
                root.SetActive(true);
                ConfigurePage(root);
                var controls = root.GetComponentsInChildren<Button>().ToDictionary(button => button.name);
                var solo = controls["SoloTab"];
                var lan = controls["LanTab"];
                Assert.That(solo.navigation.selectOnRight, Is.SameAs(lan));
                Assert.That(lan.navigation.selectOnLeft, Is.SameAs(solo));
                Assert.That(lan.navigation.selectOnRight, Is.Null);
                Assert.That(lan.navigation.selectOnDown, Is.SameAs(controls["StartButton"]));
                Assert.That(controls["StartButton"].navigation.selectOnUp, Is.SameAs(solo));
                controls["ReplayButton"].interactable = false;
                ConfigurePage(root);
                Assert.That(controls["StartButton"].navigation.selectOnDown, Is.SameAs(controls["SettingsButton"]));
                Assert.That(controls["SettingsButton"].navigation.selectOnDown, Is.SameAs(controls["QuitButton"]));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void CornerHold_RequiresContinuousInputAndReleaseBetweenActions()
        {
            var root = new GameObject("FoldHold");
            root.SetActive(false);
            try
            {
                var type = Type.GetType("EachOneCoin.Gameplay.Boot.BootMenuNavigator, Assembly-CSharp", true);
                var navigator = root.AddComponent(type);
                var advance = type.GetMethod("AdvanceFoldHold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                int Step(float left, float right, float dt)
                    => (int)advance.Invoke(navigator, new object[] { left, right, dt });
                Assert.That(Step(1, 0, 0.3f), Is.Zero);
                Assert.That(Step(0, 0, 0.1f), Is.Zero);
                Assert.That(Step(1, 0, 0.3f), Is.Zero);
                Assert.That(Step(1, 0, 0.21f), Is.EqualTo(-1));
                Assert.That(Step(1, 0, 1f), Is.Zero);
                Step(0, 0, 0f);
                Assert.That(Step(1, 1, 1f), Is.Zero);
                Assert.That(Step(0, 1, 1f), Is.Zero);
                Step(0, 0, 0f);
                Assert.That(Step(0, 1, 0.51f), Is.EqualTo(1));
                var side = type.GetField("returnSide", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                foreach (int allowed in new[] { 1, -1 })
                {
                    side.SetValue(navigator, allowed);
                    Assert.That(Step(1, 0, 1f), Is.Zero, "A trigger held across the transition must release first");
                    Step(0, 0, 0f);
                    Assert.That(Step(allowed > 0 ? 1 : 0, allowed < 0 ? 1 : 0, 1f), Is.Zero);
                    Step(0, 0, 0f);
                    Assert.That(Step(allowed < 0 ? 1 : 0, allowed > 0 ? 1 : 0, 0.51f), Is.EqualTo(allowed));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [TestCase("Boot/StartPanel")]
        [TestCase("Boot/QuitConfirmPanel")]
        [TestCase("Boot/SinglePlayerPanel")]
        [TestCase("Boot/SettingsPanel")]
        [TestCase("Boot/WardrobePanel")]
        [TestCase("Common/KeyboardBindingsPanel")]
        [TestCase("Arena/PausePanel")]
        [TestCase("Arena/ReplayControls")]
        public void Prefab_EveryActiveButtonCanBeReachedFromDefault(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/" + path + ".prefab");
            var canvas = new GameObject("NavigationCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var page = UnityEngine.Object.Instantiate(prefab, canvas.transform, false);
                page.SetActive(true);
                ConfigurePage(page);
                var enabled = page.GetComponentsInChildren<Selectable>()
                    .Where(c => c.isActiveAndEnabled && c.IsInteractable() && c.navigation.mode == Navigation.Mode.Explicit).ToArray();
                Assert.That(enabled, Is.Not.Empty, path);
                var visited = new HashSet<Selectable>();
                var todo = new Queue<Selectable>();
                todo.Enqueue(enabled[0]);
                while (todo.Count > 0)
                {
                    var current = todo.Dequeue();
                    if (!visited.Add(current)) continue;
                    var nav = current.navigation;
                    foreach (var neighbour in new[] { nav.selectOnUp, nav.selectOnDown, nav.selectOnLeft, nav.selectOnRight })
                    {
                        if (neighbour == null) continue;
                        Assert.That(enabled, Does.Contain(neighbour), current.name);
                        todo.Enqueue(neighbour);
                    }
                }
                var missed = enabled.OfType<Button>().Where(b => !visited.Contains(b)).Select(b => b.name).ToArray();
                Assert.That(missed, Is.Empty, path + " unreachable buttons: " + string.Join(", ", missed));
            }
            finally { UnityEngine.Object.DestroyImmediate(canvas); }
        }

    }
}
