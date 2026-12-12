#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EachOneCoin;
using EachOneCoin.Gameplay.Tutorial;
using EachOneCoin.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TutorialFlowTests
{
    private const string Arena = "Assets/Scenes/ArenaScene.unity";
    private Scene scene;
    private FieldInfo pending;
    private bool previousPending;
    private Component controller, match, player;
    private object grid;

    // The scene components live in Assembly-CSharp, outside the test asmdef.
    private static Type Gameplay(string name) => Type.GetType("EachOneCoin.Gameplay." + name + ", Assembly-CSharp", true);
    private static object Get(object instance, string property) => instance.GetType().GetProperty(property).GetValue(instance);
    private static object Call(object instance, string method, params object[] args)
        => instance.GetType().GetMethod(method).Invoke(instance, args);
    private TutorialStep Step => (TutorialStep)Get(controller, "Step");
    private void Stand(int x, int y)
        => Call(player, "Teleport", Call(grid, "CellToWorld", new GridPosition(x, y)));

    private static IEnumerator Until(Func<bool> condition, string description, float timeout = 6f)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(condition(), Is.True, description);
    }

    [UnityTest]
    public IEnumerator Tutorial_RequiresRealPaintDeliverySprintAndBothHits_BeforeFinishing()
    {
        TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
        Assert.That(SceneManager.GetSceneByPath(Arena).isLoaded, Is.False);
        pending = Gameplay("Tutorial.TutorialSession").GetField("Pending");
        previousPending = (bool)pending.GetValue(null);
        pending.SetValue(null, true);
        yield return SceneManager.LoadSceneAsync(Arena, LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByPath(Arena);
        Component Find(string name) => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(Gameplay(name), true)).Single();
        match = Find("MatchCoordinator");
        controller = Find("Tutorial.TutorialController");
        yield return Until(() => (bool)Get(match, "IsPaused") && (bool)Get(controller, "IsModalOpen"), "opening");
        yield return null;
        var model = (MatchModel)Get(match, "Model");
        Assert.That(model.PaintRule, Is.EqualTo(MatchDifficultySettings.Default.paint));
        Assert.That(pending.GetValue(null), Is.False);
        var characters = (Component[])Get(match, "Characters");
        player = characters[0];
        grid = Get(match, "Grid");
        var coins = Get(match, "Coins");
        var combat = Get(match, "Combat");
        Assert.That(characters.Skip(1).Any(c => c.gameObject.activeInHierarchy), Is.False);
        float time = model.RemainingTime;
        Call(controller, "Continue");
        Stand(4, 2);
        yield return null;
        Assert.That(Step, Is.EqualTo(TutorialStep.Movement));
        Stand(2, 2);
        Stand(2, 3);
        yield return Until(() => Step == TutorialStep.ConnectedPaint, "first seal");
        for (int y = 4; y <= 6; y++) Stand(2, y);
        yield return Until(() => Step == TutorialStep.DelayedPaint, "connected lane");
        Assert.That(model.Grid.HasConnectedNeighbor(0, new GridPosition(2, 7)), Is.False);
        Stand(2, 8);
        yield return null;
        Assert.That(Step, Is.EqualTo(TutorialStep.DelayedPaint));
        Assert.That(Call(grid, "WorldToCell", player.transform.position), Is.EqualTo(new GridPosition(2, 6)));
        Stand(2, 7);
        Assert.That(((PaintProgress)Get(player, "PaintProgress")).IsActive, Is.True);
        yield return Until(() => Step == TutorialStep.MineWarning, "delayed paint");
        var warned = new List<GridPosition>();
        var spawned = new List<GridPosition>();
        Call(coins, "CopyWarningCells", warned);
        Assert.That(warned.Count, Is.EqualTo(3));
        Call(match, "Pause");
        yield return null;
        Call(coins, "CopyActiveCoins", spawned);
        Assert.That(spawned, Is.Empty);
        Call(match, "Resume");
        yield return Until(() => Step == TutorialStep.Pickup, "announced mine delivery");
        Call(coins, "CopyActiveCoins", spawned);
        CollectionAssert.AreEquivalent(warned, spawned);
        Stand(spawned[0].X, spawned[0].Y);
        yield return Until(() => Step == TutorialStep.Sprint, "actual collection");
        yield return null;
        Call(coins, "CopyActiveCoins", spawned);
        Assert.That(spawned, Is.Empty);
        Assert.That(model.Participants[0].Coins, Is.EqualTo(1));

        Stand(6, 10);
        yield return null;
        var input = Get(match, "LocalInput");
        input.GetType().GetProperty("TouchMovement").SetValue(input, Vector2.right);
        input.GetType().GetProperty("TouchSprintHeld").SetValue(input, true);
        yield return Until(() => Step == TutorialStep.Recovery, "sprinting across the lane");
        Call(input, "CancelTouchInput");
        Stand(13, 10);
        yield return Until(() => Step == TutorialStep.Attack, "stamina recovery");
        Stand(13, 8);
        Assert.That(characters[1].gameObject.activeInHierarchy, Is.True);
        bool Swing(float charge) => (bool)Call(combat, "TrySwing", 0, Vector3.back, charge);
        Assert.That(Swing(0.2f), Is.True);
        Assert.That(Step, Is.EqualTo(TutorialStep.ChargedAttack));
        yield return Until(() => (bool)Call(combat, "CanAttack", 0) &&
            Call(grid, "WorldToCell", characters[1].transform.position).Equals(model.Participants[1].Spawn), "target reset");
        Assert.That(Swing(1f), Is.True);
        Assert.That(Step, Is.EqualTo(TutorialStep.RouteChoice));
        Stand(7, 3);
        yield return null;
        Assert.That(Step, Is.EqualTo(TutorialStep.RouteChoice), "must visit fork first");
        Stand(13, 3);
        yield return null;
        Stand(10, 2);
        Assert.That(model.Participants[0].Status, Is.EqualTo(ParticipantStatus.Respawning));
        yield return Until(() => model.Participants[0].Status == ParticipantStatus.Active, "respawn at fork");
        Assert.That(Call(grid, "WorldToCell", player.transform.position), Is.EqualTo(new GridPosition(13, 3)));
        yield return null;
        Call(player, "Move", Vector3.left * 6);
        yield return Until(() => Step == TutorialStep.Complete, "finish");
        Assert.That(model.RemainingTime, Is.EqualTo(time));
        Assert.That(Get(match, "IsPaused"), Is.True);
        Assert.That(Get(controller, "IsModalOpen"), Is.True);
    }

    [UnityTearDown]
    public IEnumerator RestoreSession()
    {
        if (pending == null) yield break;
        pending.SetValue(null, previousPending);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }
}
#endif
