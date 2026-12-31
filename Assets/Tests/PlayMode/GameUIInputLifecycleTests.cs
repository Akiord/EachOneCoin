using System;
using System.Reflection;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class GameUIInputLifecycleTests
    {
#if UNITY_EDITOR
        private static void AssertSettingsTabInk(Transform strip, int selected)
        {
            var buttons = strip.GetComponentsInChildren<Button>();
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var rule = button.transform.Find("Underline").GetComponent<Image>();
                var label = button.transform.Find("Label").GetComponent<Graphic>();
                Assert.That(button.image.color.a, Is.Zero, button.name + " must stay transparent");
                Assert.That(rule.enabled, Is.EqualTo(i == selected), button.name);
                Assert.That(rule.raycastTarget || label.raycastTarget, Is.False);
                Assert.That(rule.rectTransform.rect.size, Is.EqualTo(new Vector2(button.name == "AboutTab" ? 80f : 54f, 2f)));
                if (i == selected)
                    Assert.That(label.color, Is.EqualTo(rule.color));
                else
                    Assert.That(label.color.b - label.color.r, Is.LessThan(0.10f), "Inactive tab uses the ink color");
            }
        }

        [UnityTest]
        public IEnumerator Settings_TouchRaycastsHitEveryTabAndKeepTheCardContentVisible()
        {
            var holder = new GameObject("Settings touch surface", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var temp = EventSystem.current == null ? new GameObject("Settings touch", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var previous = events.currentSelectedGameObject;
            bool navigation = events.sendNavigationEvents;
            try
            {
                var canvas = holder.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var raycaster = holder.GetComponent<GraphicRaycaster>();
                events.sendNavigationEvents = false;
                events.SetSelectedGameObject(null);
                foreach (var owner in new[] { "Boot", "Arena" })
                {
                    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/UI/{owner}/SettingsPanel.prefab");
                    var page = UnityEngine.Object.Instantiate(asset, holder.transform, false);
                    page.SetActive(true);
                    yield return null;
                    var tabs = page.GetComponent("SettingsTabsView");
                    var type = tabs.GetType();
                    type.GetMethod("ApplyTouchLayout", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tabs, null);
                    var rects = page.GetComponentsInChildren<RectTransform>(true);
                    RectTransform Get(string name) => Array.Find(rects, rect => rect.name == name);
                    var card = Get("ModalCard");
                    var strip = Get("SettingsTabs");
                    var hit = new System.Collections.Generic.List<RaycastResult>();
                    var controls = strip.GetComponentsInChildren<Button>();
                    AssertSettingsTabInk(strip, 0);
                    var fit = strip.GetComponentInParent(Type.GetType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter, Assembly-CSharp", true));
                    Assert.That(fit, Is.Not.Null);
                    var stage = (RectTransform)fit.transform;
                    Assert.That(stage.rect.size, Is.EqualTo(new Vector2(1600, 900)));
                    var reference = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Common/KeyboardBindingsPanel.prefab");
                    var referenceRects = reference.GetComponentsInChildren<RectTransform>(true);
                    var bindingsCard = Array.Find(referenceRects, rect => rect.name == "ModalCard");
                    var device = Array.Find(referenceRects, rect => rect.name == "DeviceButton");
                    Assert.That(strip.parent, Is.SameAs(Get("Header")));
                    Assert.That(strip.GetSiblingIndex(), Is.EqualTo(strip.parent.childCount - 1));
                    Assert.That(controls.Length, Is.EqualTo(owner == "Boot" ? 4 : 3));
                    float firstHeight = 0f;
                    for (int i = 0; i < controls.Length; i++)
                    {
                        Canvas.ForceUpdateCanvases();
                        var target = (RectTransform)controls[i].transform;
                        Assert.That(card.rect.size, Is.EqualTo(bindingsCard.rect.size));
                        Assert.That(target.rect.size, Is.EqualTo(device.rect.size));
                        Assert.That(controls[i].image.raycastPadding, Is.EqualTo(new Vector4(-4, -7, -4, -7)));
                        var local = target.rect;
                        var click = new PointerEventData(events) { pointerId = 0 };
                        GameObject Hit(Vector2 sample)
                        {
                            click.position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(sample));
                            hit.Clear();
                            raycaster.Raycast(click, hit);
                            Assert.That(hit, Is.Not.Empty, owner + " " + target.name);
                            return ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit[0].gameObject);
                        }
                        Assert.That(Hit(new Vector2(local.xMin + 2f, local.yMax + 4f)), Is.SameAs(target.gameObject));
                        Assert.That(Hit(new Vector2(local.xMax - 2f, local.yMin - 4f)), Is.SameAs(target.gameObject));
                        var receiver = Hit(local.center);
                        Assert.That(receiver, Is.SameAs(target.gameObject));
                        ExecuteEvents.Execute(receiver, click, ExecuteEvents.pointerClickHandler);
                        yield return null;
                        Assert.That(type.GetProperty("ActiveIndex").GetValue(tabs), Is.EqualTo(i));
                        AssertSettingsTabInk(strip, i);
                        Assert.IsNull(events.currentSelectedGameObject);
                        Assert.That(Get("ShoulderHint").gameObject.activeSelf, Is.False);
                        if (i == 0) firstHeight = card.rect.height;
                        Assert.That(card.rect.height, Is.EqualTo(firstHeight).Within(0.5f), owner + " footer must stay still");
                        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(card, strip);
                        Assert.That(bounds.max.x, Is.EqualTo(card.rect.xMax - 30f).Within(0.5f));
                        Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(card.rect.xMin - 0.5f), owner);
                        Assert.That(bounds.max.x, Is.LessThanOrEqualTo(card.rect.xMax + 0.5f), owner);
                        Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(card.rect.yMin - 0.5f), owner);
                        Assert.That(bounds.max.y, Is.LessThanOrEqualTo(card.rect.yMax + 0.5f), owner);
                        var root = Get("Body");
                        var content = root.GetChild(i);
                        Assert.That(content.gameObject.activeSelf, Is.True);
                        foreach (RectTransform row in content)
                            if (row.gameObject.activeSelf)
                                Assert.That(row.rect.size, Is.EqualTo(new Vector2(700, 42)));
                        Assert.That(((RectTransform)root.GetChild(i)).rect.height, Is.LessThanOrEqualTo(root.rect.height + 0.5f));
                        Assert.That(Get("BackButton").gameObject.activeInHierarchy, Is.True);
                    }
                    UnityEngine.Object.DestroyImmediate(page);
                }

                var bindings = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Common/KeyboardBindingsPanel.prefab");
                var panel = UnityEngine.Object.Instantiate(bindings, holder.transform, false);
                panel.SetActive(true);
                var viewType = Type.GetType("EachOneCoin.Gameplay.KeyboardBindingsPanel, Assembly-CSharp", true);
                var bindingsView = panel.GetComponent(viewType);
                viewType.GetMethod("Open").Invoke(bindingsView, null);
                yield return null;
                var hits = new System.Collections.Generic.List<RaycastResult>();
                foreach (var name in new[] { "DeviceButton", "KeyboardTabButton" })
                {
                    var button = Array.Find(panel.GetComponentsInChildren<Button>(), b => b.name == name);
                    var rect = (RectTransform)button.transform;
                    var pointer = new PointerEventData(events) { pointerId = 0 };
                    foreach (var edge in new[] { -1, 1 })
                    {
                        pointer.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(new Vector2(0, edge * 20)));
                        hits.Clear();
                        raycaster.Raycast(pointer, hits);
                        Assert.That(hits, Is.Not.Empty);
                        Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject), Is.SameAs(button.gameObject));
                    }
                    ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                    Assert.That(button.transform.Find("Underline").GetComponent<Image>().enabled, Is.True);
                }
                UnityEngine.Object.DestroyImmediate(panel);
            }
            finally
            {
                events.sendNavigationEvents = navigation;
                events.SetSelectedGameObject(previous);
                UnityEngine.Object.DestroyImmediate(holder);
                if (temp != null) UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        [UnityTest]
        public IEnumerator AimAssist_ReenteringKeepsCurrentStrength()
        {
            var settingsType = Type.GetType("EachOneCoin.Gameplay.AimAssistSettings, Assembly-CSharp", true);
            var strength = settingsType.GetProperty("Strength");
            var original = strength.GetValue(null);
            var holder = new GameObject("Aim navigation", typeof(RectTransform), typeof(Canvas));
            var temporary = EventSystem.current == null ? new GameObject("Aim events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var previous = events.currentSelectedGameObject;
            bool navigation = events.sendNavigationEvents;
            try
            {
                events.sendNavigationEvents = true;
                foreach (string owner in new[] { "Boot", "Arena" })
                {
                    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/UI/{owner}/SettingsPanel.prefab");
                    var page = UnityEngine.Object.Instantiate(prefab, holder.transform, false);
                    page.SetActive(true);
                    yield return null;
                    var tabs = page.GetComponent("SettingsTabsView");
                    var change = tabs.GetType().GetMethod("ChangeTab");
                    change.Invoke(tabs, new object[] { 1 });
                    change.Invoke(tabs, new object[] { 1 });
                    var controls = page.GetComponentsInChildren<Button>(true);
                    Button Find(string name) => Array.Find(controls, item => item.name == name);
                    var prompts = Array.Find(page.GetComponentsInChildren<Selectable>(true), item => item.name == "PromptsToggle");
                    var segmented = Find("AimSeg0").GetComponentInParent(Type.GetType("EachOneCoin.Gameplay.UI.AimAssistSegmentedView, Assembly-CSharp", true));
                    var scope = page.GetComponent(Type.GetType("GamepadFocusScope, Assembly-CSharp", true));
                    for (int i = 0; i < 4; i++)
                    {
                        strength.SetValue(null, Enum.ToObject(strength.PropertyType, i));
                        segmented.GetType().GetMethod("RefreshFromSettings").Invoke(segmented, null);
                        scope.GetType().GetMethod("Rebuild").Invoke(scope, null);
                        events.SetSelectedGameObject(prompts.gameObject);
                        ExecuteEvents.Execute(events.currentSelectedGameObject, new AxisEventData(events) { moveDir = MoveDirection.Up }, ExecuteEvents.moveHandler);
                        Assert.That(events.currentSelectedGameObject, Is.SameAs(Find("AimSeg" + i).gameObject), owner);
                        Assert.That(Convert.ToInt32(strength.GetValue(null)), Is.EqualTo(i), owner);
                    }
                    events.SetSelectedGameObject(Find("AimSeg0").gameObject);
                    ExecuteEvents.Execute(events.currentSelectedGameObject, new AxisEventData(events) { moveDir = MoveDirection.Right }, ExecuteEvents.moveHandler);
                    Assert.That(Convert.ToInt32(strength.GetValue(null)), Is.EqualTo(1), owner);
                    events.SetSelectedGameObject(prompts.gameObject);
                    ExecuteEvents.Execute(events.currentSelectedGameObject, new AxisEventData(events) { moveDir = MoveDirection.Up }, ExecuteEvents.moveHandler);
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(Find("AimSeg1").gameObject), owner);
                    change.Invoke(tabs, new object[] { -1 });
                    change.Invoke(tabs, new object[] { 1 });
                    Assert.That(Convert.ToInt32(strength.GetValue(null)), Is.EqualTo(1), owner);
                    UnityEngine.Object.DestroyImmediate(page);
                }
            }
            finally
            {
                strength.SetValue(null, original);
                events.SetSelectedGameObject(previous);
                events.sendNavigationEvents = navigation;
                UnityEngine.Object.DestroyImmediate(holder);
                if (temporary != null) UnityEngine.Object.DestroyImmediate(temporary);
            }
        }

        [UnityTest]
        public IEnumerator Settings_DirectionEventsVisitDisplayControlsAndSkipHiddenRows()
        {
            var holder = new GameObject("Settings navigation", typeof(RectTransform), typeof(Canvas));
            var temp = EventSystem.current == null ? new GameObject("Settings events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var previous = events.currentSelectedGameObject;
            bool navigation = events.sendNavigationEvents;
            try
            {
                holder.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                foreach (string owner in new[] { "Boot", "Arena" })
                {
                    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/UI/{owner}/SettingsPanel.prefab");
                    var page = UnityEngine.Object.Instantiate(prefab, holder.transform, false);
                    page.SetActive(true);
                    yield return null;
                    var view = page.GetComponent("SettingsTabsView");
                    int Tab() => (int)view.GetType().GetProperty("ActiveIndex").GetValue(view);
                    bool Step(int direction) => (bool)view.GetType().GetMethod("ChangeTab").Invoke(view, new object[] { direction });
                    var controls = page.GetComponentsInChildren<Selectable>(true);
                    var path = new[] { "VolumeSlider", "MusicVolumeSlider", "ResolutionDropdown", "FrameRateDropdown", "FullScreenToggle" };
                    GameObject At(int i) => Array.Find(controls, c => c.name == path[i]).gameObject;
                    for (int i = 0; i < path.Length; i++)
                    {
                        At(i).SetActive(true);
                        At(i).GetComponent<Selectable>().interactable = true;
                    }
                    var type = Type.GetType("GamepadNavigation+PageFocus, Assembly-CSharp", true);
                    var focus = Activator.CreateInstance(type);
                    void Tick() => type.GetMethod("Maintain").Invoke(focus, new object[] { page, true });
                    void Move(MoveDirection direction, int index)
                    {
                        ExecuteEvents.Execute(events.currentSelectedGameObject, new AxisEventData(events) { moveDir = direction },
                            ExecuteEvents.moveHandler);
                        Tick();
                        Assert.That(events.currentSelectedGameObject, Is.SameAs(At(index)), owner + " " + direction + " " + path[index]);
                    }
                    events.sendNavigationEvents = true;
                    Tick();
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(At(0)));
                    Move(MoveDirection.Down, 1);
                    var strip = Array.Find(controls, c => c.name == "AudioTab").transform.parent;
                    Assert.That(Step(1), Is.True);
                    Assert.That(Tab(), Is.EqualTo(1));
                    AssertSettingsTabInk(strip, 1);
                    Tick();
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(At(2)));
                    Assert.That(At(0).activeInHierarchy, Is.False, "Inactive tab must not own focus");
                    Move(MoveDirection.Down, 3);
                    Move(MoveDirection.Down, 4);
                    Move(MoveDirection.Up, 3);
                    Assert.That(Step(-1), Is.True);
                    Tick();
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(At(1)), "audio must remember the music slider");
                    Assert.That(Step(1), Is.True);
                    Tick();
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(At(3)), "display must remember the frame rate");
                    Move(MoveDirection.Up, 2);
                    At(2).SetActive(false);
                    yield return null;
                    Tick();
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(At(3)));
                    Move(MoveDirection.Down, 4);
                    Move(MoveDirection.Up, 3);
                    int last = owner == "Boot" ? 4 : 2;
                    Assert.That(Step(1), Is.True);
                    Assert.That(Tab(), Is.EqualTo(2));
                    var opener = Array.Find(controls, c => c.name == "KeyboardBindingsButton");
                    events.SetSelectedGameObject(opener.gameObject);
                    Tick();
                    page.SetActive(false);
                    Assert.That(Step(1), Is.False, "A hidden panel cannot steal captured keys.");
                    page.SetActive(true);
                    Tick();
                    Assert.That(Tab(), Is.EqualTo(2));
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(opener.gameObject));
                    if (owner == "Boot")
                    {
                        Assert.That(Step(1), Is.True);
                        Assert.That(Tab(), Is.EqualTo(3));
                        Assert.That(Step(1), Is.True);
                    }
                    Assert.That(Tab(), Is.EqualTo(last));
                    Assert.That(Step(1), Is.True);
                    Assert.That(Tab(), Is.Zero);
                    Assert.That(Step(-1), Is.True);
                    Assert.That(Tab(), Is.EqualTo(last));
                    var audioTab = Array.Find(controls, c => c.name == "AudioTab").GetComponent<Button>();
                    events.sendNavigationEvents = false;
                    events.SetSelectedGameObject(null);
                    // Touch and mouse dispatch the same pointer click, without a gamepad selection.
                    ExecuteEvents.Execute(audioTab.gameObject, new PointerEventData(events)
                    {
                        button = PointerEventData.InputButton.Left, pointerId = 0
                    }, ExecuteEvents.pointerClickHandler);
                    Assert.IsNull(events.currentSelectedGameObject);
                    Assert.That(audioTab.image.raycastTarget, Is.True);
                    Assert.That(Tab(), Is.Zero);
                    Assert.That(At(0).activeInHierarchy, Is.True);
                    yield return null;
                    var hint = Array.Find(page.GetComponentsInChildren<RectTransform>(true), r => r.name == "ShoulderHint");
                    Assert.IsFalse(hint.gameObject.activeSelf);
                    events.sendNavigationEvents = true;
                    Tick();
                    yield return null;
                    Assert.IsTrue(hint.gameObject.activeSelf);
                    Assert.IsTrue(Step(1));
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(At(3)));
                    if (owner == "Boot")
                    {
                        Assert.IsTrue(Step(1));
                        Assert.IsTrue(Step(1));
                        var history = page.GetComponent("PlayerHistorySettingsView");
                        var prompt = (GameObject)history.GetType().GetProperty("ConfirmationPanel").GetValue(history);
                        prompt.SetActive(true);
                        Assert.IsFalse(Step(-1));
                        Assert.IsFalse(Step(1));
                        audioTab.onClick.Invoke();
                        Assert.That(Tab(), Is.EqualTo(3));
                        prompt.SetActive(false);
                    }

                    UnityEngine.Object.DestroyImmediate(page);
                }
            }
            finally
            {
                events.SetSelectedGameObject(previous);
                events.sendNavigationEvents = navigation;
                UnityEngine.Object.DestroyImmediate(holder);
                if (temp != null) UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        [UnityTest]
        public IEnumerator Settings_ExpandedDropdownAndUnavailableTabsAreSkipped()
        {
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/SettingsPanel.prefab");
            var canvas = new GameObject("Tabs", typeof(RectTransform), typeof(Canvas));
            var temp = EventSystem.current == null ? new GameObject("Tab events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var old = events.currentSelectedGameObject;
            try
            {
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var page = UnityEngine.Object.Instantiate(source, canvas.transform, false);
                var view = page.GetComponent("SettingsTabsView");
                bool Step(int direction) => (bool)view.GetType().GetMethod("ChangeTab").Invoke(view, new object[] { direction });
                int Tab() => (int)view.GetType().GetProperty("ActiveIndex").GetValue(view);
                page.SetActive(true);
                yield return null;
                Assert.IsTrue(Step(1));
                var fps = Array.Find(page.GetComponentsInChildren<Selectable>(), c => c.name == "FrameRateDropdown");
                yield return null;
                events.SetSelectedGameObject(fps.gameObject);
                ExecuteEvents.Execute(fps.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
                yield return null;
                Assert.That(events.currentSelectedGameObject.GetComponent<Toggle>(), Is.Not.Null);
                Assert.IsFalse(Step(1));
                Assert.IsFalse(Step(-1));
                Assert.That(Tab(), Is.EqualTo(1));
                ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.cancelHandler);
                for (int n = 0; n < 10 && events.currentSelectedGameObject != fps.gameObject; n++) yield return null;
                Assert.That(events.currentSelectedGameObject, Is.SameAs(fps.gameObject));
                page.SetActive(false);
                // Simulate a platform with no display controls.
                foreach (string key in new[] { "ResolutionDropdown", "FrameRateDropdown", "FullScreenToggle" })
                    Array.Find(page.GetComponentsInChildren<Selectable>(true), c => c.name == key).interactable = false;
                var displayType = Type.GetType("EachOneCoin.Gameplay.DisplaySettingsView, Assembly-CSharp", true);
                ((Behaviour)page.GetComponent(displayType)).enabled = false;
                page.SetActive(true);
                Assert.That(Tab(), Is.EqualTo(2));
                Assert.IsTrue(Step(-1));
                Assert.That(Tab(), Is.Zero);
                Assert.IsTrue(Step(1));
                Assert.That(Tab(), Is.EqualTo(2));
            }
            finally
            {
                events.SetSelectedGameObject(old);
                UnityEngine.Object.DestroyImmediate(canvas);
                if (temp != null) UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        [UnityTest]
        public IEnumerator Wardrobe_ShouldersWrapAndDoNotEquipTheBrowsedAppearance()
        {
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/WardrobePanel.prefab");
            var host = new GameObject("Wardrobe paging", typeof(RectTransform), typeof(Canvas));
            var temporary = EventSystem.current == null ? new GameObject("Wardrobe paging events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var previous = events.currentSelectedGameObject;
            try
            {
                var panel = UnityEngine.Object.Instantiate(source, host.transform, false);
                var type = Type.GetType("WardrobeUI, Assembly-CSharp", true);
                var view = host.AddComponent(type);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var buttons = panel.GetComponentsInChildren<Button>(true);
                Button Named(string name) => Array.Find(buttons, c => c.name == name);
                void Assign(string name, object data) => type.GetField(name, flags).SetValue(view, data);
                Assign("panel", panel);
                Assign("presetButtons", new[] { Named("PresetButton_0"), Named("PresetButton_1"),
                    Named("PresetButton_2"), Named("PresetButton_3"), Named("PresetButton_4") });
                Assign("prevButton", Named("PrevButton"));
                Assign("nextButton", Named("NextButton"));
                var catalog = type.GetField("catalog", flags);
                catalog.SetValue(view, UnityEditor.AssetDatabase.LoadAssetAtPath("Assets/Data/Characters/Appearances/DefaultAppearanceCatalog.asset", catalog.FieldType));
                type.GetMethod("Open").Invoke(view, new object[] { false });
                yield return null;
                int Read(string key) => (int)type.GetProperty(key).GetValue(view);
                bool Step(int direction) => (bool)type.GetMethod("ChangePage").Invoke(view, new object[] { direction });
                int pages = Read("TotalPages");
                int selected = Read("SelectedIndex");
                Assert.That(pages, Is.GreaterThan(1));
                events.SetSelectedGameObject(Named("PresetButton_1").gameObject);
                for (int i = 0; i < pages; i++)
                {
                    int current = Read("CurrentPage");
                    Assert.That(Step(1), Is.True);
                    Assert.That(Read("CurrentPage"), Is.EqualTo((current + 1) % pages));
                    Assert.That(Read("SelectedIndex"), Is.EqualTo(selected));
                    Assert.That(events.currentSelectedGameObject, Is.SameAs(Named("PresetButton_1").gameObject));
                }
                int saved = Read("CurrentPage");
                Assert.That(Step(-1), Is.True);
                Assert.That(Read("CurrentPage"), Is.EqualTo((saved + pages - 1) % pages));
                Named("NextButton").onClick.Invoke();
                Assert.That(Read("CurrentPage"), Is.EqualTo(saved));
                panel.SetActive(false);
                Assert.IsFalse(Step(1));
            }
            finally
            {
                events.SetSelectedGameObject(previous);
                UnityEngine.Object.DestroyImmediate(host);
                if (temporary != null) UnityEngine.Object.DestroyImmediate(temporary);
            }
        }

        [UnityTest]
        public IEnumerator Wardrobe_HiddenSlotFallsForwardAndFocusRingTracksTheNewTarget()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/WardrobePanel.prefab");
            var holder = new GameObject("Wardrobe navigation", typeof(RectTransform), typeof(Canvas));
            var temp = EventSystem.current == null ? new GameObject("Wardrobe events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var previous = events.currentSelectedGameObject;
            bool navigation = events.sendNavigationEvents;
            try
            {
                holder.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var panel = UnityEngine.Object.Instantiate(asset, holder.transform, false);
                panel.SetActive(true);
                var buttons = panel.GetComponentsInChildren<Button>(true);
                Button ButtonNamed(string name) => Array.Find(buttons, b => b.name == name);
                var next = ButtonNamed("NextButton");
                var slot = ButtonNamed("PresetButton_2");
                slot.gameObject.SetActive(true);
                var type = Type.GetType("GamepadNavigation+PageFocus, Assembly-CSharp", true);
                var focus = Activator.CreateInstance(type);
                void Tick() => type.GetMethod("Maintain").Invoke(focus, new object[] { panel, true });
                events.sendNavigationEvents = true;
                Tick();
                events.SetSelectedGameObject(next.gameObject);
                Tick();
                ButtonNamed("PresetButton_3").gameObject.SetActive(false);
                ButtonNamed("PresetButton_4").gameObject.SetActive(false);
                yield return null;
                Tick();
                Assert.That(events.currentSelectedGameObject, Is.SameAs(next.gameObject));
                events.SetSelectedGameObject(slot.gameObject);
                Tick();
                slot.gameObject.SetActive(false);
                Tick();
                Assert.That(events.currentSelectedGameObject, Is.SameAs(ButtonNamed("ColorButton_0").gameObject));
                yield return null;
                Canvas.ForceUpdateCanvases();
                var ring = panel.transform.Find("GamepadFocusRing").GetComponent<Graphic>();
                Assert.That(ring.raycastTarget, Is.False);
                var mesh = new Mesh();
                try
                {
                    using (var geometry = new VertexHelper())
                    {
                        ring.GetType().GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic,
                            null, new[] { typeof(VertexHelper) }, null).Invoke(ring, new object[] { geometry });
                        geometry.FillMesh(mesh);
                    }
                    Assert.That(mesh.vertexCount, Is.GreaterThan(0));
                }
                finally { UnityEngine.Object.DestroyImmediate(mesh); }
            }
            finally
            {
                events.SetSelectedGameObject(previous);
                events.sendNavigationEvents = navigation;
                UnityEngine.Object.DestroyImmediate(holder);
                if (temp != null) UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        [UnityTest]
        public IEnumerator MainMenu_ModeSwitchAndVerticalReturnRespectSelectedTab()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/StartPanel.prefab");
            var root = UnityEngine.Object.Instantiate(prefab);
            var temporary = EventSystem.current == null ? new GameObject("Menu events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var previous = events.currentSelectedGameObject;
            try
            {
                root.SetActive(true);
                yield return null;
                var type = Type.GetType("GamepadNavigation, Assembly-CSharp", true);
                type.GetMethod("Configure").Invoke(null, new object[] { root });
                var tabs = root.GetComponentsInChildren<Button>();
                var solo = Array.Find(tabs, b => b.name == "SoloTab");
                var lan = Array.Find(tabs, b => b.name == "LanTab");
                var view = solo.transform.parent.GetComponent(Type.GetType("EachOneCoin.Gameplay.Boot.BootStartModeToggleView, Assembly-CSharp", true));
                var mode = view.GetType().GetProperty("CurrentMode");
                events.SetSelectedGameObject(solo.gameObject);
                void Move(MoveDirection direction) => ExecuteEvents.Execute(events.currentSelectedGameObject,
                    new AxisEventData(events) { moveDir = direction }, ExecuteEvents.moveHandler);
                Move(MoveDirection.Right);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(lan.gameObject));
                Assert.That(mode.GetValue(view).ToString(), Is.EqualTo("Lan"));
                Move(MoveDirection.Down);
                Assert.That(events.currentSelectedGameObject.name, Is.EqualTo("StartButton"));
                Move(MoveDirection.Left);
                Assert.That(mode.GetValue(view).ToString(), Is.EqualTo("Lan"));
                Move(MoveDirection.Up);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(lan.gameObject));
                Move(MoveDirection.Left);
                Assert.That(mode.GetValue(view).ToString(), Is.EqualTo("Solo"));
            }
            finally
            {
                events.SetSelectedGameObject(previous);
                UnityEngine.Object.DestroyImmediate(root);
                if (temporary != null) UnityEngine.Object.DestroyImmediate(temporary);
            }
        }

        [UnityTest]
        public IEnumerator Dropdown_OpenAtLastValue_MoveScrollCancelAndCommit()
        {
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/SettingsPanel.prefab");
            var dropdownType = Type.GetType("TMPro.TMP_Dropdown, Unity.TextMeshPro", true);
            var source = Array.Find(settings.GetComponentsInChildren(dropdownType, true), c => c.name == "ResolutionDropdown");
            var canvas = new GameObject("Dropdown test", typeof(RectTransform), typeof(Canvas));
            var temporary = EventSystem.current == null ? new GameObject("UI events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            var previous = events.currentSelectedGameObject;
            bool navigation = events.sendNavigationEvents;
            try
            {
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var control = UnityEngine.Object.Instantiate(source, canvas.transform, false);
                control.gameObject.SetActive(true);
                yield return null; // TMP initializes its fade tween in Start.
                ((Selectable)control).interactable = true;
                var values = new System.Collections.Generic.List<string>();
                for (int i = 0; i < 32; i++) values.Add(i.ToString());
                dropdownType.GetMethod("ClearOptions").Invoke(control, null);
                dropdownType.GetMethod("AddOptions", new[] { values.GetType() }).Invoke(control, new object[] { values });
                var value = dropdownType.GetProperty("value");
                value.SetValue(control, 31);
                dropdownType.GetProperty("alphaFadeSpeed").SetValue(control, 0f);
                var back = Type.GetType("GamepadDropdownFocus, Assembly-CSharp", true).GetMethod("HandleBack");
                events.sendNavigationEvents = true;
                events.SetSelectedGameObject(control.gameObject);
                var focusType = Type.GetType("GamepadNavigation+PageFocus, Assembly-CSharp", true);
                var focus = Activator.CreateInstance(focusType);
                var activeScope = focusType.GetProperty("ActiveScope", BindingFlags.NonPublic | BindingFlags.Instance);
                var pageScope = canvas.AddComponent(Type.GetType("GamepadFocusScope, Assembly-CSharp", true));
                void Maintain() => focusType.GetMethod("Maintain").Invoke(focus, new object[] { canvas, true });
                Maintain();
                Assert.That(activeScope.GetValue(focus), Is.SameAs(pageScope));
                void Submit() => ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
                void Move(MoveDirection direction) => ExecuteEvents.Execute(events.currentSelectedGameObject,
                    new AxisEventData(events) { moveDir = direction }, ExecuteEvents.moveHandler);
                void CheckVisible()
                {
                    var current = events.currentSelectedGameObject;
                    Assert.That(current.GetComponent<Toggle>(), Is.Not.Null);
                    var scroll = current.GetComponentInParent<ScrollRect>();
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, current.transform);
                    Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(scroll.viewport.rect.yMin - 1f));
                    Assert.That(bounds.max.y, Is.LessThanOrEqualTo(scroll.viewport.rect.yMax + 1f));
                }
                Submit();
                yield return null;
                Maintain();
                var child = (Component)activeScope.GetValue(focus);
                Assert.That(child, Is.Not.Null);
                Assert.That(child, Is.Not.SameAs(pageScope));
                Assert.That(events.currentSelectedGameObject.transform.IsChildOf(child.transform), Is.True);
                CheckVisible();
                Assert.That(events.currentSelectedGameObject.GetComponent<Toggle>().isOn, Is.True);
                for (int i = 0; i < 23; i++) Move(MoveDirection.Up);
                yield return null;
                CheckVisible();
                Assert.That(value.GetValue(control), Is.EqualTo(31));
                Assert.That(back.Invoke(null, new object[] { canvas }), Is.True);
                yield return null;
                yield return null;
                Maintain();
                Assert.That(activeScope.GetValue(focus), Is.SameAs(pageScope));
                Assert.That(events.currentSelectedGameObject, Is.SameAs(control.gameObject));
                Assert.That(value.GetValue(control), Is.EqualTo(31));
                Submit();
                Move(MoveDirection.Up);
                Submit();
                Assert.That(value.GetValue(control), Is.EqualTo(30));
                yield return null;
                yield return null;
                foreach (int index in new[] { 0, 16 })
                {
                    value.SetValue(control, index);
                    Submit();
                    yield return null;
                    CheckVisible();
                    Assert.That(events.currentSelectedGameObject.GetComponent<Toggle>().isOn, Is.True);
                    for (int i = 0; i < 14; i++) Move(MoveDirection.Down);
                    yield return null;
                    CheckVisible();
                    Submit();
                    Assert.That(value.GetValue(control), Is.EqualTo(index + 14));
                    yield return null;
                    yield return null;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas);
                events.sendNavigationEvents = navigation;
                events.SetSelectedGameObject(previous);
                if (temporary != null) UnityEngine.Object.DestroyImmediate(temporary);
            }
        }

        [UnityTest]
        public IEnumerator BindingCapture_SuspendsNavigationUntilCancelHasBeenProcessed()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Common/KeyboardBindingsPanel.prefab");
            var panel = UnityEngine.Object.Instantiate(prefab);
            var temporaryEvents = EventSystem.current == null ? new GameObject("Binding events", typeof(EventSystem)) : null;
            var events = EventSystem.current;
            bool previous = events.sendNavigationEvents;
            try
            {
                var type = Type.GetType("EachOneCoin.Gameplay.KeyboardBindingsPanel, Assembly-CSharp", true);
                var view = panel.GetComponentInChildren(type, true);
                type.GetMethod("Open").Invoke(view, null);
                const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
                var buttons = (Button[])type.GetField("bindingButtons", instance).GetValue(view);
                Button Find(string name) => Array.Find(panel.GetComponentsInChildren<Button>(true), b => b.name == name);
                var keyboard = Find("KeyboardTabButton");
                var gamepad = Find("DeviceButton");
                Assert.That(buttons[0].navigation.selectOnUp, Is.SameAs(keyboard));
                Assert.That(keyboard.navigation.selectOnRight, Is.SameAs(gamepad));
                Assert.That(gamepad.navigation.selectOnLeft, Is.SameAs(keyboard));
                Assert.That(gamepad.navigation.selectOnDown, Is.SameAs(buttons[0]));
                Assert.IsNotNull(panel.GetComponentInChildren(Type.GetType("GamepadFocusRing, Assembly-CSharp", true), true));
                events.sendNavigationEvents = true;
                events.SetSelectedGameObject(keyboard.gameObject);
                void Step(int step) => type.GetMethod("StepDevice").Invoke(view, new object[] { step });
                var keyboardLine = keyboard.transform.Find("Underline").GetComponent<Image>();
                var gamepadLine = gamepad.transform.Find("Underline").GetComponent<Image>();
                events.SetSelectedGameObject(gamepad.gameObject);
                Assert.IsTrue(keyboardLine.enabled, "Focus alone must not activate a tab");
                Assert.IsFalse(gamepadLine.enabled);
                events.SetSelectedGameObject(keyboard.gameObject);
                Step(1);
                Assert.IsFalse(keyboardLine.enabled);
                Assert.IsTrue(gamepadLine.enabled);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(gamepad.gameObject));
                Step(-1);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(keyboard.gameObject));
                events.SetSelectedGameObject(buttons[8].gameObject);
                Step(1);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(buttons[0].gameObject));
                Assert.That(buttons[5].gameObject.activeSelf, Is.False);
                Assert.That(buttons[4].navigation.selectOnDown, Is.Not.SameAs(buttons[5]));

                events.sendNavigationEvents = true;
                buttons[0].onClick.Invoke();
                Assert.That(type.GetProperty("IsCapturing").GetValue(view), Is.True);
                Assert.That(events.sendNavigationEvents, Is.False);
                Step(-1);
                Assert.That(type.GetProperty("IsCapturing").GetValue(view), Is.True);
                type.GetMethod("Back").Invoke(view, null);
                Step(-1);
                Assert.That(buttons[5].gameObject.activeSelf, Is.False, "Capture owns the release frame");
                Assert.That(events.sendNavigationEvents, Is.False);
                yield return null;
                Assert.That(type.GetProperty("IsCapturing").GetValue(view), Is.False);
                Assert.That(type.GetField("suspendedEvents", instance).GetValue(view), Is.Null);
                Assert.That(view.gameObject.activeInHierarchy, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(panel);
                events.sendNavigationEvents = previous;
                if (temporaryEvents != null) UnityEngine.Object.DestroyImmediate(temporaryEvents);
            }
        }
#endif

        [Test]
        public void ArenaUI_GameplayHasNoNavigationPageAndHudPauseIsNotNavigable()
        {
            var uiType = Type.GetType("EachOneCoin.Gameplay.ArenaGameUI, Assembly-CSharp", true);
            var buttonType = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI", true);
            var root = new GameObject("ArenaUIFocusTests", typeof(RectTransform));
            root.SetActive(false);
            var ui = root.AddComponent(uiType);
            GameObject hud = null, settings = null;
            foreach (var name in new[] { "hudPanel", "pausePanel", "settingsPanel", "resultPanel" })
            {
                var panel = new GameObject(name, typeof(RectTransform));
                panel.transform.SetParent(root.transform, false);
                uiType.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ui, panel);
                if (name == "hudPanel") hud = panel;
                if (name == "settingsPanel") settings = panel;
            }
            var pause = new GameObject("PauseButton", typeof(RectTransform));
            pause.transform.SetParent(hud.transform, false);
            var button = pause.AddComponent(buttonType);
            try
            {
                root.SetActive(true);
                var navigation = buttonType.GetProperty("navigation").GetValue(button);
                Assert.That(navigation.GetType().GetProperty("mode").GetValue(navigation).ToString(), Is.EqualTo("None"));
                var currentPage = uiType.GetMethod("CurrentNavigationPanel", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(currentPage.Invoke(ui, null), Is.Null);
                uiType.GetField("settingsOpen", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ui, true);
                Assert.That(currentPage.Invoke(ui, null), Is.SameAs(settings));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void ArenaUI_DeviceSubscriptionIsRemovedOnDestroy()
        {
            var trackerType = Type.GetType("InputDeviceTracker, Assembly-CSharp", true);
            var uiType = Type.GetType("EachOneCoin.Gameplay.ArenaGameUI, Assembly-CSharp", true);
            var instanceField = trackerType.GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            var previousInstance = instanceField.GetValue(null);
            var root = new GameObject("ArenaUIInputLifecycleTests");
            root.SetActive(false);
            var tracker = root.AddComponent(trackerType);
            var ui = (Behaviour)root.AddComponent(uiType);
            foreach (var name in new[] { "hudPanel", "pausePanel", "settingsPanel", "resultPanel" })
            {
                var panel = new GameObject(name);
                panel.transform.SetParent(root.transform);
                uiType.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ui, panel);
            }
            var eventField = trackerType.GetField("InputModeChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            int CountSubscriptions()
            {
                var callback = (Delegate)eventField.GetValue(tracker);
                if (callback == null) return 0;
                int count = 0;
                foreach (var item in callback.GetInvocationList()) if (ReferenceEquals(item.Target, ui)) count++;
                return count;
            }
            try
            {
                root.SetActive(true);
                Assert.That(CountSubscriptions(), Is.EqualTo(1));
                ui.enabled = false;
                Assert.That(CountSubscriptions(), Is.EqualTo(1));
                UnityEngine.Object.DestroyImmediate(ui);
                Assert.That(CountSubscriptions(), Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                instanceField.SetValue(null, previousInstance);
            }
        }

        [UnityTest]
        public IEnumerator ModalOwnsMoveEventsAndReturnsToCallerAcrossDeviceChanges()
        {
            var events = EventSystem.current;
            var root = new GameObject("GamepadNavigationPlayMode", typeof(RectTransform));
            if (events == null) events = root.AddComponent<EventSystem>();
            var previous = events.currentSelectedGameObject;
            var scopeType = Type.GetType("GamepadNavigation+PageFocus, Assembly-CSharp", true);
            var scope = Activator.CreateInstance(scopeType);
            void Refresh(GameObject page, GameObject preferred = null)
                => scopeType.GetMethod("Refresh").Invoke(scope, new object[] { page, true, preferred });
            void Maintain(GameObject page, bool canNavigate = true)
                => scopeType.GetMethod("Maintain").Invoke(scope, new object[] { page, canNavigate });
            Button AddButton(GameObject parent, string name, int y)
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Button));
                obj.transform.SetParent(parent.transform, false);
                ((RectTransform)obj.transform).anchoredPosition = new Vector2(0, y);
                return obj.GetComponent<Button>();
            }
            void Move(Selectable from, MoveDirection direction)
                => from.OnMove(new AxisEventData(events) { moveDir = direction });

            try
            {
                var top = AddButton(root, "top", 120);
                var caller = AddButton(root, "bindings", 0);
                var modal = new GameObject("confirmation", typeof(RectTransform));
                modal.transform.SetParent(root.transform, false);
                var confirm = AddButton(modal, "confirm", 160);
                var cancel = AddButton(modal, "cancel", 30);
                modal.SetActive(false);
                yield return null;
                Refresh(root);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(top.gameObject), "First gamepad focus must start on the active page.");
                Move(top, MoveDirection.Down);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(caller.gameObject));
                Maintain(root);
                modal.SetActive(true);
                Refresh(modal, cancel.gameObject);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(cancel.gameObject));
                Move(cancel, MoveDirection.Down);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(cancel.gameObject));
                Move(cancel, MoveDirection.Up);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(confirm.gameObject));
                yield return null;
                modal.SetActive(false);
                Refresh(root);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(caller.gameObject));
                Maintain(root, false);
                events.SetSelectedGameObject(null);
                yield return null;
                Maintain(root);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(caller.gameObject));
                // The replay browser explicitly restores its own row before the menu observes the new page.
                modal.SetActive(true);
                events.SetSelectedGameObject(cancel.gameObject);
                Maintain(modal);
                modal.SetActive(false);
                events.SetSelectedGameObject(top.gameObject);
                Maintain(root);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(top.gameObject));
                events.SetSelectedGameObject(caller.gameObject);
                Maintain(root);
                caller.gameObject.SetActive(false);
                Maintain(root);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(top.gameObject));
                Move(top, MoveDirection.Down);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(top.gameObject));
            }
            finally
            {
                events.SetSelectedGameObject(previous);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
