using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class BootAboutAndResetTests
    {
        [Test]
        public void ResetSettings_RestoresPreferencesAndPreservesBindingsAndLayout()
        {
            string[] keys = { "Display.FrameRate", "Display.Width", "Display.Height", "Display.FullScreen",
                "Display.WebRenderHeight", "Gameplay.AimAssistStrength", "Touch.JoystickMode",
                "GameUI.ShowPrompts", "Input.Keyboard.v1.Attack" };
            var present = keys.Select(PlayerPrefs.HasKey).ToArray();
            var values = keys.Select(key => PlayerPrefs.GetInt(key)).ToArray();
            const string layoutKey = "Touch.Layout.v1";
            bool hadLayout = PlayerPrefs.HasKey(layoutKey);
            string layout = PlayerPrefs.GetString(layoutKey);
            int targetRate = Application.targetFrameRate;
            int vSync = QualitySettings.vSyncCount;
            var screenWidth = Screen.width;
            var screenHeight = Screen.height;
            var fullScreenMode = Screen.fullScreenMode;
            var aimType = Type.GetType("EachOneCoin.Gameplay.AimAssistSettings, Assembly-CSharp", true);
            var strengthProperty = aimType.GetProperty("Strength");
            object originalStrength = strengthProperty.GetValue(null);
            var root = new GameObject("ResetSettings test");
            try
            {
                PlayerPrefs.SetInt("Display.FrameRate", 30);
                PlayerPrefs.SetInt("Touch.JoystickMode", 0);
                PlayerPrefs.SetInt("GameUI.ShowPrompts", 0);
                PlayerPrefs.SetInt("Input.Keyboard.v1.Attack", (int)KeyCode.Space);
                PlayerPrefs.SetString(layoutKey, "test-layout");
                strengthProperty.SetValue(null, Enum.ToObject(strengthProperty.PropertyType, 3));
                var menuType = Type.GetType("BootMenu, Assembly-CSharp", true);
                var menu = root.AddComponent(menuType);
                menuType.GetMethod("ResetSettings").Invoke(menu, null);
                Assert.That(PlayerPrefs.HasKey("Display.FrameRate"), Is.False);
                Assert.That((int)strengthProperty.GetValue(null), Is.EqualTo(2));
                Assert.That(PlayerPrefs.GetInt("Touch.JoystickMode"), Is.EqualTo(1));
                Assert.That(PlayerPrefs.GetInt("GameUI.ShowPrompts"), Is.EqualTo(1));
                Assert.That(PlayerPrefs.GetInt("Input.Keyboard.v1.Attack"), Is.EqualTo((int)KeyCode.Space));
                Assert.That(PlayerPrefs.GetString(layoutKey), Is.EqualTo("test-layout"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                strengthProperty.SetValue(null, originalStrength);
                for (int i = 0; i < keys.Length; i++)
                    if (present[i]) PlayerPrefs.SetInt(keys[i], values[i]);
                    else PlayerPrefs.DeleteKey(keys[i]);
                if (hadLayout) PlayerPrefs.SetString(layoutKey, layout);
                else PlayerPrefs.DeleteKey(layoutKey);
                PlayerPrefs.Save();
                Application.targetFrameRate = targetRate;
                QualitySettings.vSyncCount = vSync;
                Screen.SetResolution(screenWidth, screenHeight, fullScreenMode);
            }
        }

        [Test]
        public void BootSettings_AboutTextsAndResetControlsExist()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/SettingsPanel.prefab");
            Assert.That(prefab, Is.Not.Null);
            var aboutType = Type.GetType("EachOneCoin.Gameplay.UI.AboutPageView, Assembly-CSharp", true);
            var resetType = Type.GetType("EachOneCoin.Gameplay.Boot.ResetSettingsView, Assembly-CSharp", true);
            Assert.That(prefab.GetComponent(aboutType), Is.Not.Null);
            var reset = new SerializedObject(prefab.GetComponent(resetType));
            foreach (var name in new[] { "AboutTeam", "AboutMembers", "AboutVersion" })
                Assert.That(prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name == name), Is.True, name);
            foreach (var key in new[] { "resetButton", "confirmationPanel", "cancelButton", "confirmButton" })
                Assert.That(reset.FindProperty(key).objectReferenceValue, Is.Not.Null, key);
            var resetButton = (Button)reset.FindProperty("resetButton").objectReferenceValue;
            Assert.That(resetButton.onClick.GetPersistentEventCount(), Is.Zero);
            var textType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
            var labels = prefab.GetComponentsInChildren(textType, true);
            var textProperty = textType.GetProperty("text");
            Assert.That(labels.Any(label => ((string)textProperty.GetValue(label)).Contains("自定义按键绑定和触屏按键位置将保留")), Is.True);
        }
    }
}
