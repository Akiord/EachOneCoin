using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Tutorial
{
    public sealed class TutorialController : MonoBehaviour
    {
        [SerializeField] private MatchCoordinator match;
        [SerializeField] private TutorialTextConfig textConfig;
        [SerializeField] private GameObject introduction;
        [SerializeField] private TMP_Text introductionText;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private GameObject prompt;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private GameObject normalMatchClock;
        [SerializeField] private GameObject normalParticipantStrip;
        private readonly TutorialProgress progress = new TutorialProgress();
        [SerializeField] private TutorialLessonConfig lesson;
        private float previousX, targetReset;
        private bool clearCoins, resetTarget;
        private ArenaCharacter Player => match.Characters[0];
        private ArenaCharacter Target => match.Characters[1];
        public TutorialStep Step => progress.Step;
        private GridPosition PlayerCell => match.Grid.WorldToCellUnclamped(Player.transform.position);
        private static GridPosition Cell(Vector2Int p) => new GridPosition(p.x, p.y);
        private bool ready;
        private InputDeviceKind lastDevice;
        public bool IsModalOpen => isActiveAndEnabled && ((introduction != null && introduction.activeInHierarchy) || (!ready && match != null && match.IsTutorial));

        private IEnumerator Start()
        {
            if (match == null) { gameObject.SetActive(false); yield break; }
            while (match.Model == null && match.enabled) yield return null;
            if (!match.IsTutorial || match.Model == null) { gameObject.SetActive(false); yield break; }
            if (textConfig == null || lesson == null)
            {
                Debug.LogError("教程配置未绑定，无法开始练习。", this);
                match.Resume();
                gameObject.SetActive(false);
                yield break;
            }
            if (normalMatchClock != null) normalMatchClock.SetActive(false);
            if (normalParticipantStrip != null) normalParticipantStrip.SetActive(false);
            for (int i = 1; i < match.Characters.Length; i++) SetPracticeVisibility(match.Characters[i], false);
            match.CellPainted += OnPainted;
            match.FeedEventRaised += OnFeed;
            match.AttackLanded += OnAttack;
            continueButton.onClick.AddListener(Continue);
            introduction.SetActive(true);
            prompt.SetActive(false);
            introductionText.text = textConfig.introduction;
            continueLabel.text = textConfig.startButton;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
            ready = true;
        }

        private static void SetPracticeVisibility(ArenaCharacter character, bool visible)
        {
            character.gameObject.SetActive(visible);
            // GroundShadow owns a sibling renderer, outside the character hierarchy.
            var shadow = character.GetComponent<GroundShadow>();
            if (shadow != null) shadow.SetVisible(visible);
        }

        private void OnDestroy()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
            if (match == null) return;
            match.CellPainted -= OnPainted;
            match.FeedEventRaised -= OnFeed;
            match.AttackLanded -= OnAttack;
        }

        public void Continue()
        {
            if (!ready) return;
            if (progress.Step == TutorialStep.Complete)
            {
                if (SceneTransitionOverlay.BlocksGameplay) return;
                TutorialSession.MarkCompleted();
                SceneTransitionOverlay.Load("BootScene");
                return;
            }
            if (Step != TutorialStep.Introduction) return;
            introduction.SetActive(false);
            prompt.SetActive(true);
            match.SuppressGamepadActionsUntilReleased();
            match.Resume();
            Advance(TutorialStep.Introduction);
        }

        private void Advance(TutorialStep step)
        {
            if (!progress.Complete(step)) return;
            EnterStep();
        }

        private void EnterStep()
        {
            switch (Step)
            {
                case TutorialStep.DelayedPaint:
                    // A rival cuts the single-width connection behind the player.
                    // The next tile must be claimed through the normal PaintProgress timer.
                    match.Rules.TryPaint(1, Cell(lesson.paintLane[1]));
                    var pad = Cell(lesson.delayedPad);
                    if (match.Model.Grid.OwnerAt(pad) == 0) match.Rules.TryPaint(1, pad);
                    match.Grid.Refresh(match.Model.Grid);
                    break;
                case TutorialStep.MineWarning:
                    if (!match.Coins.BeginTutorialWarning(lesson.mineIndex))
                        Debug.LogError("教学金矿无法预警，请检查矿点和可用落点。", this);
                    break;
                case TutorialStep.Sprint:
                    clearCoins = true;
                    previousX = Player.transform.position.x;
                    break;
                case TutorialStep.Attack:
                    SetPracticeVisibility(Target, true);
                    Target.SetDisplayName(textConfig.targetName);
                    ResetTarget();
                    break;
                case TutorialStep.Complete:
                    prompt.SetActive(false);
                    introduction.SetActive(true);
                    introductionText.text = textConfig.completion;
                    continueLabel.text = textConfig.returnButton;
                    match.Pause();
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
                    return;
            }
            RefreshPrompt();
        }

        // Observe the completed movement, stamina and collection tick, independent of Update order.
        private void LateUpdate()
        {
            if (!ready || match.IsPaused || SceneTransitionOverlay.BlocksGameplay) return;
            if (clearCoins)
            {
                clearCoins = false;
                match.Coins.ClearTutorialCoins();
            }
            if (resetTarget) TickTarget();
            if (match.Model.Participants[0].Status != ParticipantStatus.Active) return;
            var cell = PlayerCell;
            var point = new Vector2Int(cell.X, cell.Y);
            switch (Step)
            {
                case TutorialStep.Movement:
                    if (point == lesson.paintLane[0]) Advance(TutorialStep.Movement);
                    break;
                case TutorialStep.ConnectedPaint:
                    var lane = lesson.paintLane;
                    if (point == lane[lane.Length - 1] && LaneConnected()) Advance(TutorialStep.ConnectedPaint);
                    else if (point.y > lane[lane.Length - 1].y) RetryCurrentStep();
                    break;
                case TutorialStep.DelayedPaint:
                    if (point.y > lesson.delayedPad.y || point.y <= lesson.paintLane[1].y)
                        RetryCurrentStep();
                    break;
                case TutorialStep.Sprint:
                    float x = Player.transform.position.x;
                    if (lesson.sprintLane.Contains(point) && match.Stamina.IsSprinting &&
                        match.Stamina.Current < match.Stamina.Maximum && Player.LastTeleportFrame != Time.frameCount)
                        progress.AddSprintDistance(x - previousX);
                    previousX = x;
                    if (progress.SprintDistance >= lesson.sprintDistance) Advance(TutorialStep.Sprint);
                    else if (point.x >= lesson.sprintExit.x && point.y < lesson.sprintLane.yMin) RetryCurrentStep();
                    break;
                case TutorialStep.Recovery:
                    if (!match.LocalInput.SprintHeld && match.Stamina.Current >= match.Stamina.Maximum &&
                        (point - lesson.sprintExit).sqrMagnitude <= 2) Advance(TutorialStep.Recovery);
                    break;
                case TutorialStep.RouteChoice:
                    if (!progress.PassedFork && point == lesson.fork)
                    {
                        progress.PassFork();
                        RefreshPrompt();
                    }
                    if (progress.PassedFork && point == lesson.finish) Advance(TutorialStep.RouteChoice);
                    break;
            }
            if (Device != lastDevice) RefreshPrompt();
        }

        private bool LaneConnected()
        {
            foreach (var tile in lesson.paintLane)
                if (!match.Model.Grid.IsConnected(0, Cell(tile))) return false;
            return true;
        }

        private void OnPainted(int id)
        {
            if (id != 0 || Step != TutorialStep.DelayedPaint) return;
            var pad = Cell(lesson.delayedPad);
            if (PlayerCell.Equals(pad) && match.Model.Grid.OwnerAt(pad) == 0 && !match.Model.Grid.IsConnected(0, pad))
                Advance(TutorialStep.DelayedPaint);
        }

        private void OnFeed(MatchFeedEvent evt)
        {
            if (evt.Type == MatchFeedEventType.CoinSpawned && evt.MineIndex == lesson.mineIndex)
                Advance(TutorialStep.MineWarning);
            if (evt.PrimarySlot != 0) return;
            if (evt.Type == MatchFeedEventType.CoinCollected) Advance(TutorialStep.Pickup);
            if (evt.Type == MatchFeedEventType.PlayerRespawned) RetryCurrentStep();
        }

        private void OnAttack(int attacker, int target, float charge)
        {
            if (attacker != 0 || target != 1 || (Step != TutorialStep.Attack && Step != TutorialStep.ChargedAttack)) return;
            resetTarget = true;
            targetReset = lesson.targetResetDelay;
            Advance(CombatController.IsFullCharge(charge) ? TutorialStep.ChargedAttack : TutorialStep.Attack);
        }

        private void TickTarget()
        {
            if (Target.IsKnockedBack || match.Model.Participants[1].Status != ParticipantStatus.Active) return;
            targetReset -= Time.deltaTime;
            if (targetReset > 0f) return;
            if (Step == TutorialStep.RouteChoice)
            {
                SetPracticeVisibility(Target, false);
                resetTarget = false;
            }
            else ResetTarget();
        }

        private void ResetTarget()
        {
            Target.Teleport(match.Grid.CellToWorld(match.Spawns[1]));
            resetTarget = false;
        }

        private void RetryCurrentStep()
        {
            progress.ResetExercise();
            Vector2Int checkpoint;
            switch (Step)
            {
                case TutorialStep.ConnectedPaint: checkpoint = lesson.paintLane[0]; break;
                case TutorialStep.DelayedPaint:
                    checkpoint = lesson.paintLane[lesson.paintLane.Length - 1];
                    EnterStep();
                    break;
                case TutorialStep.MineWarning:
                case TutorialStep.Pickup: checkpoint = lesson.delayedPad; break;
                case TutorialStep.Sprint: checkpoint = lesson.sprintStart; break;
                case TutorialStep.Recovery: checkpoint = lesson.sprintExit; break;
                case TutorialStep.Attack:
                case TutorialStep.ChargedAttack: checkpoint = lesson.attackStart; break;
                case TutorialStep.RouteChoice: checkpoint = lesson.fork; break;
                default: return;
            }
            Player.Teleport(match.Grid.CellToWorld(Cell(checkpoint)));
            previousX = Player.transform.position.x;
            RefreshPrompt();
        }

        private static InputDeviceKind Device => InputDeviceTracker.Instance != null
            ? InputDeviceTracker.Instance.CurrentDevice : InputDeviceKind.KeyboardMouse;

        private string Control(string keyboard, string gamepad, string touch, KeyboardAction key, GamepadAction button)
        {
            if (lastDevice == InputDeviceKind.Touch) return touch;
            if (lastDevice == InputDeviceKind.Gamepad)
                return gamepad.Replace("{key}", GameplayGamepadBindings.FormatButton(GameplayGamepadBindings.GetButton(button)));
            return keyboard.Replace("{key}", GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey(key)));
        }

        private void RefreshPrompt()
        {
            lastDevice = Device;
            switch (Step)
            {
                case TutorialStep.Movement:
                    string Key(KeyboardAction key) => GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey(key));
                    string keys = $"{Key(KeyboardAction.MoveUp)} / {Key(KeyboardAction.MoveLeft)} / {Key(KeyboardAction.MoveDown)} / {Key(KeyboardAction.MoveRight)}";
                    string move = lastDevice == InputDeviceKind.Touch ? textConfig.touchMovement :
                        lastDevice == InputDeviceKind.Gamepad ? textConfig.gamepadMovement : textConfig.keyboardMovement.Replace("{keys}", keys);
                    promptText.text = textConfig.movement.Replace("{control}", move);
                    break;
                case TutorialStep.ConnectedPaint: promptText.text = textConfig.paint; break;
                case TutorialStep.DelayedPaint:
                    promptText.text = textConfig.delayedPaint.Replace("{seconds}", MatchDifficultySettings.PaintDurationFor(match.Model.PaintRule).ToString("0.#"));
                    break;
                case TutorialStep.MineWarning: promptText.text = textConfig.warning; break;
                case TutorialStep.Pickup: promptText.text = textConfig.pickup; break;
                case TutorialStep.Sprint:
                    var sprint = Control(textConfig.keyboardSprint, textConfig.gamepadSprint, textConfig.touchSprint, KeyboardAction.Sprint, GamepadAction.Sprint);
                    promptText.text = textConfig.sprint.Replace("{control}", sprint).Replace("{distance}", lesson.sprintDistance.ToString("0.#"));
                    break;
                case TutorialStep.Recovery: promptText.text = textConfig.recovery; break;
                case TutorialStep.Attack:
                case TutorialStep.ChargedAttack:
                    var attack = Control(textConfig.keyboardAttack, textConfig.gamepadAttack, textConfig.touchAttack, KeyboardAction.Attack, GamepadAction.Attack);
                    promptText.text = (Step == TutorialStep.Attack ? textConfig.attack : textConfig.chargedAttack).Replace("{control}", attack);
                    break;
                case TutorialStep.RouteChoice: promptText.text = progress.PassedFork ? textConfig.route : textConfig.fork; break;
            }
        }
    }
}
