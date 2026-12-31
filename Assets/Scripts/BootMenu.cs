// 主菜单 UI 解耦架构、接口契约与协作交接详见：Docs/主菜单UI解耦与架构交接报告.md
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.Codex;

public class BootMenu : MonoBehaviour, IBootUiAudioService, IBootHistoryHost, IBootSinglePlayerHost, IBootLanRoomHost, IBootReplayHost
{
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject quitConfirmPanel;
    [SerializeField] private Button quitButton;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeValueText;
    [SerializeField] private Toggle promptsToggle;
    [SerializeField] private Toggle joystickModeToggle;
    [SerializeField] private Button keyboardBindingsButton;
    [SerializeField] private KeyboardBindingsPanel keyboardBindingsPanel;
    [SerializeField] private Button touchLayoutButton;
    [SerializeField] private TouchLayoutEditorPanel touchLayoutPanel;
    [SerializeField] private ControlPromptImages promptImages;
    [SerializeField] private GameAudio gameAudio;
    private readonly BootMenuNavigationState navState = new BootMenuNavigationState();
    private InputDeviceTracker inputDevice;
    private bool usingGamepad;
    private bool showPrompts;
    private bool initialized;
    private bool webGlLanNotice;
    private IBootTransitionHost transitionHost;
    private CodexUI codexUi;
    private PlayerHistorySettingsView historySettingsView;
    private ResetSettingsView resetSettingsView;
    private GameObject paperBackdrop;
    [SerializeField] private EachOneCoin.Gameplay.Replay.ReplayBrowser replayBrowser;
    [SerializeField] private SinglePlayerMenuUI singlePlayerMenu;
    [SerializeField] private Button startButton;
    [SerializeField] private Button tutorialButton;
    private TMP_Text joystickModeLabel;
    [SerializeField] private LanRoomUI lanRoom;
    [SerializeField] private WardrobeUI wardrobe;
    [SerializeField] private Button wardrobeButton;
    public bool UsingGamepad => usingGamepad;
    public bool IsTransitionLocked => transitionHost != null && transitionHost.IsTransitionLocked;
    public BootMenuPage CurrentPage => navState.CurrentPage;
    public EachOneCoin.Gameplay.Replay.ReplayBrowser Replay => replayBrowser;
    [SerializeField] private ArenaMapCatalog mapCatalog;
    [SerializeField] private ArenaMapDefinition replayMap;
    public ArenaMapDefinition ReplayMap => replayMap;
    public ArenaMapDefinition[] ReplayMaps => singlePlayerMaps;
    public ArenaMapCatalog MapCatalog => mapCatalog;
    // 单机选图由 SinglePlayerMenuUI 管理，联机选图由房间状态管理。
    private ArenaMapDefinition[] singlePlayerMaps => mapCatalog != null ? mapCatalog.Maps : null;

    private void Awake()
    {
        if (DisplaySettings.IsWebGL && quitButton != null) quitButton.gameObject.SetActive(false);
        showPrompts = PlayerPrefs.GetInt("GameUI.ShowPrompts", 1) != 0;
        if (promptsToggle != null) promptsToggle.SetIsOnWithoutNotify(showPrompts);
        InitializeJoystickModeOption();
        inputDevice = GetComponent<InputDeviceTracker>();
        if (inputDevice != null)
        {
            usingGamepad = inputDevice.UsingGamepad;
            inputDevice.InputModeChanged += OnInputModeChanged;
        }
        else
        {
            usingGamepad = InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad;
        }
        if (wardrobe == null)
            Debug.LogWarning("[BootMenu] 换装系统组件尚未绑定，请在 Unity 菜单执行资产装配。");
        if (wardrobeButton != null) wardrobeButton.onClick.AddListener(OpenWardrobe);
        if (tutorialButton != null) tutorialButton.onClick.AddListener(StartTutorial);
        if (wardrobe != null) wardrobe.Initialize(this, lanRoom);
        if (lanRoom != null) lanRoom.Initialize(this);
        if (singlePlayerMenu != null) singlePlayerMenu.Initialize(this, mapCatalog);
        codexUi = GetComponentInChildren<CodexUI>(true);
        Transform backdropTf = transform.Find("BootPaperBackdrop");
        paperBackdrop = backdropTf != null ? backdropTf.gameObject : null;
        var navComponent = GetComponentInChildren<BootMenuNavigator>(true);
        transitionHost = navComponent != null
            ? (IBootTransitionHost)navComponent
            : GetComponentInChildren<IBootTransitionHost>(true);
        if (navComponent != null)
        {
            navComponent.BindHost(CreateHostBindings());
            navComponent.InitializeIfNeeded();
        }
        if (settingsPanel != null)
        {
            historySettingsView = settingsPanel.GetComponent<PlayerHistorySettingsView>();
            if (historySettingsView != null) historySettingsView.Initialize(this);
            resetSettingsView = settingsPanel.GetComponent<ResetSettingsView>();
            if (resetSettingsView != null) resetSettingsView.Initialize(this);
        }
        if (keyboardBindingsButton != null) keyboardBindingsButton.onClick.AddListener(OpenKeyboardBindings);
        if (keyboardBindingsPanel != null) keyboardBindingsPanel.Closed += OnKeyboardBindingsClosed;
        if (touchLayoutButton != null) { touchLayoutButton.gameObject.SetActive(TouchSettings.TouchControlsAvailable); touchLayoutButton.onClick.AddListener(OpenTouchLayout); }
        if (touchLayoutPanel != null) touchLayoutPanel.Closed += OnTouchLayoutClosed;
        Refresh();
        if (replayBrowser != null) replayBrowser.Initialize(this);
        initialized = true;
    }

    private BootMenuHostBindings CreateHostBindings()
    {
        return new BootMenuHostBindings
        {
            Audio = this,
            OpenWardrobeImmediate = OpenWardrobeImmediate,
            OpenSinglePlayerMenu = OpenSinglePlayerMenu,
            OpenLanRoom = () => { if (lanRoom != null) lanRoom.Open(); },
            ShowWebGlLanUnavailable = ShowWebGlLanUnavailable,
            OpenCodexImmediate = () => { if (codexUi != null) codexUi.Open(); },
            OnCodexOpenChanged = SetCodexOpen,
            IsUsingGamepad = () => usingGamepad,
            ResolveMapCatalog = () => mapCatalog,
            ResolveWardrobeFactionColor = () => wardrobe != null
                ? wardrobe.CurrentFactionBackgroundColor
                : new Color(0.878f, 0.196f, 0.275f, 1f),
            ResolveWardrobeIsGold = () => wardrobe != null && wardrobe.PreviewColorIndex == 3
        };
    }

    private void Start()
    {
        if (EachOneCoin.Gameplay.Tutorial.TutorialSession.ShouldAutoStart) StartTutorial();
    }

    public void StartTutorial()
    {
        if (SceneTransitionOverlay.BlocksGameplay) return;
        EachOneCoin.Gameplay.Tutorial.TutorialSession.Launch();
    }

    private void OnDestroy()
    {
        if (inputDevice != null) inputDevice.InputModeChanged -= OnInputModeChanged;
        if (wardrobeButton != null) wardrobeButton.onClick.RemoveListener(OpenWardrobe);
        if (tutorialButton != null) tutorialButton.onClick.RemoveListener(StartTutorial);
        if (keyboardBindingsButton != null) keyboardBindingsButton.onClick.RemoveListener(OpenKeyboardBindings);
        if (keyboardBindingsPanel != null) keyboardBindingsPanel.Closed -= OnKeyboardBindingsClosed;
        if (touchLayoutButton != null) touchLayoutButton.onClick.RemoveListener(OpenTouchLayout);
        if (touchLayoutPanel != null) touchLayoutPanel.Closed -= OnTouchLayoutClosed;
    }

    // The row is authored in the settings panel; only its initial state and label are handled here.
    private void InitializeJoystickModeOption()
    {
        if (joystickModeToggle == null) return;
            joystickModeToggle.gameObject.SetActive(false);
        joystickModeLabel = joystickModeToggle.GetComponentInChildren<TMP_Text>(true);
        joystickModeToggle.SetIsOnWithoutNotify(TouchSettings.JoystickMode == TouchJoystickMode.Floating);
        RefreshJoystickModeLabel();
    }

    public void OnJoystickModeChanged(bool floating)
    {
        TouchSettings.JoystickMode = floating ? TouchJoystickMode.Floating : TouchJoystickMode.Fixed;
        RefreshJoystickModeLabel();
    }

    private void RefreshJoystickModeLabel()
    {
        if (joystickModeLabel != null) joystickModeLabel.text = TouchSettings.JoystickModeLabel(TouchSettings.JoystickMode);
    }

    private void OnInputModeChanged(InputDeviceKind device) { usingGamepad = device == InputDeviceKind.Gamepad; Refresh(); }
    private readonly GamepadNavigation.PageFocus navigationFocus = new GamepadNavigation.PageFocus();
    private Button quitCancelButton;

    private void Refresh()
    {
        navigationFocus.Remember();
        bool mainVisible = navState.IsMainVisible;
        bool modalOverMain = !mainVisible
            && (navState.IsPageOpen(BootMenuPage.Settings) || navState.IsPageOpen(BootMenuPage.QuitConfirm))
            && navState.ActiveSettingsSubModal != BootSettingsSubModal.TouchLayout;
        if (startPanel != null)
        {
            startPanel.SetActive(mainVisible || modalOverMain);
            var startCg = startPanel.GetComponent<CanvasGroup>();
            if (startCg == null && modalOverMain) startCg = startPanel.AddComponent<CanvasGroup>();
            if (startCg != null)
            {
                startCg.interactable = mainVisible;
                startCg.blocksRaycasts = mainVisible;
            }
        }
        if (settingsPanel != null) settingsPanel.SetActive(navState.IsPageOpen(BootMenuPage.Settings) && !navState.IsSettingsSubModalOpen);
        if (quitConfirmPanel != null) quitConfirmPanel.SetActive(navState.IsPageOpen(BootMenuPage.QuitConfirm));
        bool hidePaperBackdrop = navState.IsPageOpen(BootMenuPage.SinglePlayer)
            || navState.IsPageOpen(BootMenuPage.LanRoom)
            || navState.IsPageOpen(BootMenuPage.Replay)
            || navState.IsPageOpen(BootMenuPage.Codex)
            || navState.IsPageOpen(BootMenuPage.Wardrobe);
        if (paperBackdrop != null && paperBackdrop.activeSelf == hidePaperBackdrop)
        {
            paperBackdrop.SetActive(!hidePaperBackdrop);
        }
        if (transitionHost != null) transitionHost.NotifyMainMenuVisibility(mainVisible);
        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = usingGamepad && Application.isFocused && !CapturingBinding;
            var page = GetActiveNavigationPanel();
            if (!EditingWardrobeName)
                navigationFocus.Refresh(page, usingGamepad && Application.isFocused, page == quitConfirmPanel && quitCancelButton != null ? quitCancelButton.gameObject : null);
        }
        bool hideMainPrompts = mainVisible && !usingGamepad && transitionHost != null && (transitionHost.ThemeConfig == null || !transitionHost.ThemeConfig.showControlPromptsOnMainMenu);
        bool showBackPrompt = navState.IsPageOpen(BootMenuPage.Settings)
            || navState.IsPageOpen(BootMenuPage.QuitConfirm)
            || navState.IsPageOpen(BootMenuPage.Wardrobe)
            || navState.IsPageOpen(BootMenuPage.Codex)
            || navState.IsPageOpen(BootMenuPage.SinglePlayer);
        if (promptImages != null) promptImages.Refresh(showPrompts && !hideMainPrompts && (inputDevice == null || !inputDevice.UsingTouch), usingGamepad, false, showBackPrompt);
    }
    private GameObject GetActiveNavigationPanel()
    {
        if (resetSettingsView != null && resetSettingsView.IsConfirmOpen) return resetSettingsView.ConfirmationPanel;
        if (historySettingsView != null && historySettingsView.IsConfirmOpen) return historySettingsView.ConfirmationPanel;
        if (navState.ActiveSettingsSubModal == BootSettingsSubModal.TouchLayout && touchLayoutPanel != null) return touchLayoutPanel.gameObject;
        if (navState.ActiveSettingsSubModal == BootSettingsSubModal.KeyboardBindings && keyboardBindingsPanel != null) return keyboardBindingsPanel.gameObject;
        switch (navState.CurrentPage)
        {
            case BootMenuPage.Replay:
                return replayBrowser != null
                    ? (replayBrowser.IsDeleteConfirmOpen ? replayBrowser.DeleteConfirmationPanel : replayBrowser.Panel)
                    : null;
            case BootMenuPage.SinglePlayer: return singlePlayerMenu != null ? singlePlayerMenu.Panel : null;
            case BootMenuPage.Codex:
                return codexUi != null
                    ? (codexUi.IsAchievementZoomOpen ? codexUi.AchievementZoomPanel : codexUi.Panel)
                    : null;
            case BootMenuPage.LanRoom: return lanRoom != null ? lanRoom.Panel : null;
            case BootMenuPage.Wardrobe: return wardrobe != null && !wardrobe.IsEditingName ? wardrobe.Panel : null;
            case BootMenuPage.QuitConfirm: return quitConfirmPanel;
            case BootMenuPage.Settings: return settingsPanel;
            default: return startPanel;
        }
    }
    private bool EditingWardrobeName => navState.CurrentPage == BootMenuPage.Wardrobe && wardrobe != null && wardrobe.IsEditingName;
    private bool CapturingBinding => keyboardBindingsPanel != null && keyboardBindingsPanel.IsOpen && keyboardBindingsPanel.IsCapturing;

    private void LateUpdate()
    {
        if (CapturingBinding || EditingWardrobeName) return;
        navigationFocus.Maintain(GetActiveNavigationPanel(), usingGamepad && Application.isFocused);
    }
    private void StepMenuPage(int step)
    {
        if (step == 0 || CapturingBinding) return;
        if (navState.ActiveSettingsSubModal == BootSettingsSubModal.KeyboardBindings)
        {
            if (keyboardBindingsPanel != null) keyboardBindingsPanel.StepDevice(step);
            return;
        }
        if (navState.IsSettingsSubModalOpen) return;
        switch (navState.CurrentPage)
        {
            case BootMenuPage.Replay:
                if (replayBrowser != null) replayBrowser.ChangePage(step);
                break;
            case BootMenuPage.Wardrobe:
                if (wardrobe != null) wardrobe.ChangePage(step);
                break;
            case BootMenuPage.Codex:
                if (codexUi != null) codexUi.ChangeTab(step);
                break;
            case BootMenuPage.Settings:
                if (settingsPanel != null && GetActiveNavigationPanel() == settingsPanel
                    && settingsPanel.TryGetComponent<SettingsTabsView>(out var tabs))
                    tabs.ChangeTab(step);
                break;
        }
    }

    private void Update()
    {
        if (!Application.isFocused || SceneTransitionOverlay.BlocksGameplay) return;
        if (transitionHost != null && transitionHost.IsTransitionLocked) return;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7) || Input.GetKeyDown(KeyCode.JoystickButton1))
        {
            if (GamepadDropdownFocus.HandleBack(settingsPanel)) return;
            if (resetSettingsView != null && resetSettingsView.IsConfirmOpen)
            {
                resetSettingsView.CancelConfirmation();
            }
            else if (historySettingsView != null && historySettingsView.IsConfirmOpen)
            {
                historySettingsView.CancelConfirmation();
            }
            else if (navState.ActiveSettingsSubModal == BootSettingsSubModal.TouchLayout && touchLayoutPanel != null)
            {
                touchLayoutPanel.Cancel();
            }
            else if (navState.ActiveSettingsSubModal == BootSettingsSubModal.KeyboardBindings && keyboardBindingsPanel != null)
            {
                // Menu/Start is a valid gameplay binding; only Esc or B cancels capture.
                if (!keyboardBindingsPanel.IsCapturing || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1))
                    keyboardBindingsPanel.Back();
            }
            else
            {
                switch (navState.CurrentPage)
                {
                    case BootMenuPage.Replay:
                        if (replayBrowser != null) replayBrowser.Close();
                        break;
                    case BootMenuPage.SinglePlayer:
                        if (singlePlayerMenu != null) singlePlayerMenu.Close();
                        break;
                    case BootMenuPage.Codex:
                        if (codexUi != null) codexUi.Close();
                        break;
                    case BootMenuPage.Wardrobe:
                        if (wardrobe != null)
                        {
                            if (wardrobe.IsEditingName) wardrobe.CancelNameEditing();
                            else wardrobe.Close();
                        }
                        break;
                    case BootMenuPage.LanRoom:
                        if (lanRoom != null) lanRoom.Close();
                        break;
                    case BootMenuPage.QuitConfirm:
                        CancelQuit();
                        break;
                    case BootMenuPage.Settings:
                        CloseSettings();
                        break;
                }
            }
        }
        else
        {
            StepMenuPage(GamepadNavigation.ReadPageStep());
        }
    }
    public bool PlayUiSound(string key) => gameAudio != null && gameAudio.PlaySound(key);
    public void RequestOpenReplay(System.Action openAction)
    {
        if (openAction == null || !navState.CanOpenRootPage(BootMenuPage.Replay)) return;
        if (transitionHost != null && Application.isPlaying)
        {
            transitionHost.RequestOpenReplay(openAction);
            return;
        }
        if (initialized) PlayUiSound(BootAudioKeys.Replay);
        openAction();
    }
    public void RequestCloseReplay(System.Action closeAction)
    {
        if (closeAction == null) return;
        if (transitionHost != null && Application.isPlaying)
        {
            transitionHost.RequestCloseReplay(closeAction);
            return;
        }
        closeAction();
    }
    public void SetReplayOpen(bool open)
    {
        navState.SetPageOpen(BootMenuPage.Replay, open);
        Refresh();
    }
    public void SetLanRoomOpen(bool open) { navState.SetPageOpen(BootMenuPage.LanRoom, open); Refresh(); }
    public void RequestCloseLanRoom(System.Action closeAction)
    {
        if (closeAction == null) return;
        if (transitionHost != null && Application.isPlaying)
        {
            transitionHost.RequestCloseLanRoom(closeAction);
            return;
        }
        closeAction();
    }
    public void SetCodexOpen(bool open)
    {
        navState.SetPageOpen(BootMenuPage.Codex, open);
        Refresh();
    }
    public void OpenSinglePlayerMenu()
    {
        if (!navState.CanOpenRootPage(BootMenuPage.SinglePlayer) || singlePlayerMenu == null) return;
        singlePlayerMenu.Open();
    }
    public void RequestCloseSinglePlayer(System.Action closeAction)
    {
        if (closeAction == null) return;
        if (transitionHost != null && Application.isPlaying)
        {
            transitionHost.RequestCloseSinglePlayer(closeAction);
            return;
        }
        closeAction();
    }
    public void SetSinglePlayerOpen(bool open)
    {
        navState.SetPageOpen(BootMenuPage.SinglePlayer, open);
        Refresh();
    }
    public void OpenWardrobe()
    {
        if (!navState.CanOpenRootPage(BootMenuPage.Wardrobe) || wardrobe == null) return;
        if (transitionHost != null)
        {
            transitionHost.RequestOpenWardrobe();
            return;
        }
        OpenWardrobeImmediate();
    }
    public void OpenWardrobeImmediate()
    {
        if (!navState.CanOpenRootPage(BootMenuPage.Wardrobe) || wardrobe == null) return;
        wardrobe.Open(false);
    }
    public void SetWardrobeOpen(bool open)
    {
        navState.SetPageOpen(BootMenuPage.Wardrobe, open);
        Refresh();
    }
    public void StartGame()
    {
        if (!navState.IsMainVisible) return;
        if (transitionHost != null)
        {
            transitionHost.RequestStartCurrentMode();
            return;
        }
        if (singlePlayerMenu != null)
        {
            OpenSinglePlayerMenu();
            return;
        }
        var selected = singlePlayerMaps != null && singlePlayerMaps.Length > 0 ? singlePlayerMaps[0] : null;
        LaunchSinglePlayerMatch(selected, NpcController.Difficulty.Normal);
    }
    public void LaunchSinglePlayerMatch(ArenaMapDefinition selected, NpcController.Difficulty difficulty)
    {
        if (selected != null && !ArenaMapValidator.TryValidate(selected, out string error))
        {
            Debug.LogWarning("无法开始：" + error, selected);
            return;
        }
        ArenaMapSelection.Selected = selected;
        MatchDifficultySelection.Selected = null;
        NpcDifficultySelection.Selected = NpcController.SanitizeDifficulty((byte)difficulty);
        SceneTransitionOverlay.Load("ArenaScene");
    }

    public void LaunchSinglePlayerWithSettings(ArenaMapDefinition selected, EachOneCoin.MatchDifficultySettings settings)
    {
        if (!settings.IsValid) { Debug.LogWarning("无法开始：难度设置无效。"); return; }
        if (selected != null && !ArenaMapValidator.TryValidate(selected, out string error))
        {
            Debug.LogWarning("无法开始：" + error, selected);
            return;
        }
        ArenaMapSelection.Selected = selected;
        MatchDifficultySelection.Selected = settings;
        NpcDifficultySelection.Selected = NpcController.SanitizeDifficulty(settings.npcDifficulty);
        SceneTransitionOverlay.Load("ArenaScene");
    }
    public void OpenSettings()
    {
        if (!navState.CanOpenRootPage(BootMenuPage.Settings)) return;
        if (transitionHost != null)
        {
            transitionHost.RequestOpenSettings(OpenSettingsImmediate);
            return;
        }
        PlayUiSound(BootAudioKeys.Settings);
        OpenSettingsImmediate();
    }
    public void OpenSettingsImmediate()
    {
        if (!navState.CanOpenRootPage(BootMenuPage.Settings)) return;
        navState.SetPageOpen(BootMenuPage.Settings, true);
        float volume = gameAudio != null ? gameAudio.Volume : 0.7f;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
        UpdateVolumeLabel(volume);
        Refresh();
    }
    public void OpenKeyboardBindings()
    {
        if (keyboardBindingsPanel == null || !navState.TryOpenSettingsSubModal(BootSettingsSubModal.KeyboardBindings)) return;
        keyboardBindingsPanel.Open();
        Refresh();
    }
    private void OnKeyboardBindingsClosed() { navState.CloseSettingsSubModal(BootSettingsSubModal.KeyboardBindings); Refresh(); }
    public void OpenTouchLayout()
    {
        if (touchLayoutPanel == null || !navState.TryOpenSettingsSubModal(BootSettingsSubModal.TouchLayout)) return;
        touchLayoutPanel.Open();
        Refresh();
    }
    private void OnTouchLayoutClosed(bool saved) { navState.CloseSettingsSubModal(BootSettingsSubModal.TouchLayout); Refresh(); }
    public void RefreshHistoryNavigation() => Refresh();
    public void CloseSettings() { navState.SetPageOpen(BootMenuPage.Settings, false); Refresh(); }
    public void SetVolume(float value)
    {
        if (gameAudio != null) gameAudio.SetVolume(value);
        UpdateVolumeLabel(gameAudio != null ? gameAudio.Volume : value);
    }
    private void UpdateVolumeLabel(float value)
    {
        if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
    public void SetPromptsVisible(bool visible)
    {
        showPrompts = visible;
        PlayerPrefs.SetInt("GameUI.ShowPrompts", visible ? 1 : 0);
        PlayerPrefs.Save();
        Refresh();
    }
    public void ResetSettings()
    {
        if (gameAudio != null)
        {
            gameAudio.SetVolume(0.7f);
            gameAudio.SetMusicVolume(0.7f);
        }
        DisplaySettings.ResetToDefaults();
        AimAssistSettings.Strength = AimAssistStrength.Medium;
        TouchSettings.JoystickMode = TouchJoystickMode.Floating;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(0.7f);
        UpdateVolumeLabel(0.7f);
        if (promptsToggle != null) promptsToggle.SetIsOnWithoutNotify(true);
        if (joystickModeToggle != null) joystickModeToggle.SetIsOnWithoutNotify(true);
        if (joystickModeLabel != null) joystickModeLabel.text = TouchSettings.JoystickModeLabel(TouchSettings.JoystickMode);
        SetPromptsVisible(true);
    }
    public void OpenQuitConfirmation()
    {
        if (!navState.CanOpenRootPage(BootMenuPage.QuitConfirm)) return;
        if (transitionHost != null)
        {
            transitionHost.RequestOpenQuitConfirmation(OpenQuitConfirmationImmediate);
            return;
        }
        PlayUiSound(BootAudioKeys.Exit);
        OpenQuitConfirmationImmediate();
    }
    public void OpenQuitConfirmationImmediate()
    {
        if (!navState.CanOpenRootPage(BootMenuPage.QuitConfirm)) return;
        if (quitConfirmPanel != null && quitCancelButton == null)
        {
            foreach (var button in quitConfirmPanel.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "CancelButton") continue;
                quitCancelButton = button;
                break;
            }
        }
        navState.SetPageOpen(BootMenuPage.QuitConfirm, true);
        Refresh();
    }
    private void ShowWebGlLanUnavailable()
    {
        if (quitConfirmPanel == null || !navState.CanOpenRootPage(BootMenuPage.QuitConfirm)) return;
        webGlLanNotice = true;
        foreach (var label in quitConfirmPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.name == "Title") label.text = "联机模式在WebGL平台不可用，请使用其他方式";
            else if (label.name == "HeaderTitle") label.text = "提示";
            else if (label.name == "EnLabel") label.text = "NOTICE";
        }
        foreach (var button in quitConfirmPanel.GetComponentsInChildren<Button>(true))
        {
            if (button.name == "ConfirmButton") button.gameObject.SetActive(false);
            if (button.name == "CancelButton")
            {
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = "确定";
            }
        }
        OpenQuitConfirmationImmediate();
    }
    public void CancelQuit()
    {
        navState.SetPageOpen(BootMenuPage.QuitConfirm, false);
        Refresh();
        if (webGlLanNotice)
        {
            webGlLanNotice = false;
            if (usingGamepad && GamepadNavigation.Eligible(startButton) && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            return;
        }
        if (usingGamepad && GamepadNavigation.Eligible(quitButton) && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(quitButton.gameObject);
    }
    public void ConfirmQuit()
    {
        if (!navState.IsPageOpen(BootMenuPage.QuitConfirm)) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
