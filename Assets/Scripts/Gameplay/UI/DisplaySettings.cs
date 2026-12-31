using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EachOneCoin.Gameplay
{
    public static class DisplaySettings
    {
        private const string FrameRateKey = "Display.FrameRate";
        private const string WidthKey = "Display.Width";
        private const string HeightKey = "Display.Height";
        private const string FullScreenKey = "Display.FullScreen";
        private const string WebResolutionKey = "Display.WebRenderHeight";
        private static readonly int[] MobileRates = { 30, 60 };
        private static readonly int[] DesktopRates = { 30, 60, 90, 120, 144, 180 };
        private static readonly Vector2Int[] WebResolutions = { new Vector2Int(640, 360), new Vector2Int(960, 540), new Vector2Int(1280, 720), new Vector2Int(1920, 1080) };
        private static int webLastWidth, webLastHeight;
        private static Vector2Int initialResolution;
        private static bool initialFullScreen;

        public static bool IsMobile => Application.isMobilePlatform;
        public static bool IsWebGL => Application.platform == RuntimePlatform.WebGLPlayer;
        public static bool IsDesktop => Application.platform == RuntimePlatform.WindowsPlayer ||
                                        Application.platform == RuntimePlatform.OSXPlayer ||
                                        Application.platform == RuntimePlatform.LinuxPlayer || Application.isEditor;

        public static int[] FrameRates(bool mobile) => (int[])(mobile ? MobileRates : DesktopRates).Clone();

        public static int ValidFrameRate(int value, bool mobile)
        {
            foreach (int rate in mobile ? MobileRates : DesktopRates)
                if (rate == value) return rate;
            return 60;
        }

        public static int FrameRate => ValidFrameRate(PlayerPrefs.GetInt(FrameRateKey, 60), IsMobile);
        public static bool FullScreen => PlayerPrefs.GetInt(FullScreenKey, Screen.fullScreen ? 1 : 0) != 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (!IsMobile && !IsDesktop && !IsWebGL) return;
            initialResolution = new Vector2Int(Screen.width, Screen.height);
            initialFullScreen = Screen.fullScreen;
            ApplyFrameRate();
            if (IsWebGL)
            {
                RenderPipelineManager.beginFrameRendering -= UpdateWebRenderScale;
                RenderPipelineManager.beginFrameRendering += UpdateWebRenderScale;
                ApplyWebRenderScale();
            }
            if (IsDesktop && (PlayerPrefs.HasKey(WidthKey) || PlayerPrefs.HasKey(FullScreenKey))) ApplyDisplay();
        }

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(FrameRateKey);
            PlayerPrefs.DeleteKey(WidthKey);
            PlayerPrefs.DeleteKey(HeightKey);
            PlayerPrefs.DeleteKey(FullScreenKey);
            PlayerPrefs.DeleteKey(WebResolutionKey);
            PlayerPrefs.Save();
            ApplyFrameRate();
            if (IsWebGL) ApplyWebRenderScale();
            else if (IsDesktop && initialResolution.x > 0 && initialResolution.y > 0)
                Screen.SetResolution(initialResolution.x, initialResolution.y,
                    initialFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        private static void ApplyFrameRate()
        {
            if (IsDesktop) QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRate;
        }

        public static void SetFrameRate(int value)
        {
            PlayerPrefs.SetInt(FrameRateKey, ValidFrameRate(value, IsMobile));
            PlayerPrefs.Save();
            ApplyFrameRate();
        }

        public static Vector2Int[] Resolutions()
        {
            if (IsWebGL) return (Vector2Int[])WebResolutions.Clone();
            var result = new List<Vector2Int>();
            foreach (Resolution resolution in Screen.resolutions)
            {
                var size = new Vector2Int(resolution.width, resolution.height);
                if (size.x > 0 && size.y > 0 && !result.Contains(size)) result.Add(size);
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            if (current.x > 0 && current.y > 0 && !result.Contains(current)) result.Add(current);
            result.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return result.ToArray();
        }

        public static Vector2Int SelectedResolution()
        {
            if (IsWebGL)
            {
                int height = PlayerPrefs.GetInt(WebResolutionKey, 720);
                foreach (var size in WebResolutions) if (size.y == height) return size;
                return new Vector2Int(1280, 720);
            }
            var available = Resolutions();
            var saved = new Vector2Int(PlayerPrefs.GetInt(WidthKey, Screen.width), PlayerPrefs.GetInt(HeightKey, Screen.height));
            foreach (var size in available) if (size == saved) return size;
            return new Vector2Int(Screen.width, Screen.height);
        }

        public static void SetResolution(Vector2Int size)
        {
            if (!IsDesktop && !IsWebGL) return;
            bool supported = false;
            foreach (var option in Resolutions()) if (option == size) { supported = true; break; }
            if (!supported) return;
            if (IsWebGL)
            {
                PlayerPrefs.SetInt(WebResolutionKey, size.y);
                PlayerPrefs.Save();
                ApplyWebRenderScale();
                return;
            }
            PlayerPrefs.SetInt(WidthKey, size.x);
            PlayerPrefs.SetInt(HeightKey, size.y);
            PlayerPrefs.Save();
            ApplyDisplay();
        }

        public static void SetFullScreen(bool value)
        {
            if (!IsDesktop) return;
            PlayerPrefs.SetInt(FullScreenKey, value ? 1 : 0);
            PlayerPrefs.Save();
            ApplyDisplay();
        }

        private static void ApplyDisplay()
        {
            var size = SelectedResolution();
            Screen.SetResolution(size.x, size.y, FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        private static void UpdateWebRenderScale(ScriptableRenderContext context, Camera[] cameras)
        {
            if (webLastWidth != Screen.width || webLastHeight != Screen.height) ApplyWebRenderScale();
        }

        private static void ApplyWebRenderScale()
        {
            webLastWidth = Screen.width;
            webLastHeight = Screen.height;
            int targetHeight = SelectedResolution().y;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline && webLastHeight > 0)
                pipeline.renderScale = Mathf.Clamp((float)targetHeight / webLastHeight, 0.1f, 2f);
        }
    }
}
