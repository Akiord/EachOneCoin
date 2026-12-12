using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using EachOneCoin;
using EachOneCoin.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ArenaMapEnvironmentTests
{
#if UNITY_EDITOR
    private Scene plazaScene;
    private PropertyInfo mapSelection;
    private object previousMap;

    [UnityTest]
    public IEnumerator FoldedPlaza_BuildsPlayableSpawnsAndSolidWallsWithClearMineApproaches()
    {
        const string arenaPath = "Assets/Scenes/ArenaScene.unity";
        TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
        Assert.That(SceneManager.GetSceneByPath(arenaPath).isLoaded, Is.False);
        var plaza = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/FoldedPlazaMap.asset");
        Assert.That(plaza, Is.Not.Null);
        mapSelection = Type.GetType("EachOneCoin.Gameplay.ArenaMapSelection, Assembly-CSharp", true).GetProperty("Selected");
        previousMap = mapSelection.GetValue(null);
        mapSelection.SetValue(null, plaza);
        yield return SceneManager.LoadSceneAsync(arenaPath, LoadSceneMode.Additive);
        plazaScene = SceneManager.GetSceneByPath(arenaPath);
        var type = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
        var match = plazaScene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).Single();
        var deadline = Time.realtimeSinceStartup + 5f;
        while (type.GetProperty("Model").GetValue(match) == null && Time.realtimeSinceStartup < deadline)
            yield return null;
        var model = (MatchModel)type.GetProperty("Model").GetValue(match);
        Assert.That(model, Is.Not.Null, "折页广场未在 5 秒内完成初始化");
        Assert.That(type.GetProperty("MapDefinition").GetValue(match), Is.SameAs(plaza));
        var grid = type.GetProperty("Grid").GetValue(match);
        var characters = (Component[])type.GetProperty("Characters").GetValue(match);
        var blocksBody = type.GetMethod("IsObstacleBlockingBody");
        Physics.SyncTransforms();
        Assert.That(characters.Length, Is.EqualTo(4));
        for (int i = 0; i < characters.Length; i++)
        {
            var cell = grid.GetType().GetMethod("WorldToCellUnclamped").Invoke(grid, new object[] { characters[i].transform.position });
            Assert.That(cell, Is.EqualTo(model.Participants[i].Spawn), $"出生点 {i}");
            Assert.That(blocksBody.Invoke(match, new[] { cell }), Is.False);
        }

        int walls = 0;
        for (int x = 0; x < model.Grid.Width; x++)
        for (int y = 0; y < model.Grid.Height; y++)
        {
            var cell = new GridPosition(x, y);
            bool wall = model.Grid.IsBlocked(cell) && !model.Mines.Contains(cell);
            Assert.That(blocksBody.Invoke(match, new object[] { cell }), Is.EqualTo(wall), $"墙体碰撞 ({x},{y})");
            if (wall) walls++;
        }
        Assert.That(walls, Is.EqualTo(24));
        Assert.That(model.Mines.Count, Is.EqualTo(4));
        foreach (var mine in model.Mines)
        foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
        {
            var cell = new GridPosition(mine.X + d.x * 2, mine.Y + d.y * 2);
            Assert.That(type.GetMethod("IsObstructed").Invoke(match, new object[] { cell }), Is.False, $"落币格 ({cell.X},{cell.Y})");
        }
    }

    [UnityTearDown]
    public IEnumerator RestorePlazaSelection()
    {
        if (mapSelection == null) yield break;
        mapSelection.SetValue(null, previousMap);
        mapSelection = null;
        if (plazaScene.IsValid() && plazaScene.isLoaded) yield return SceneManager.UnloadSceneAsync(plazaScene);
    }
#endif

    [UnityTest]
    public IEnumerator BuildEnvironment_ReplacesVisualWithoutTouchingOtherObjects_AndClearsOnNull()
    {
        var scene = SceneManager.CreateScene("Environment test " + Guid.NewGuid());
        var mapType = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
        var builder = Type.GetType("EachOneCoin.Gameplay.ArenaMapBuilder, Assembly-CSharp", true).GetMethod("BuildEnvironment");
        var field = mapType.GetField("environmentPrefab", BindingFlags.Instance | BindingFlags.NonPublic);
        var map = ScriptableObject.CreateInstance(mapType);
        var visual = new GameObject("Visual source");
        var other = new GameObject("Existing tiles");
        SceneManager.MoveGameObjectToScene(other, scene);
        try
        {
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.EqualTo(1));
            field.SetValue(map, visual);
            builder.Invoke(null, new object[] { map, scene });
            var environment = scene.GetRootGameObjects().Single(root => root != other);
            Assert.That(environment.transform.childCount, Is.EqualTo(1));
            Assert.That(environment.transform.GetChild(0).position, Is.EqualTo(Vector3.zero));
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.EqualTo(2));
            Assert.That(scene.GetRootGameObjects(), Does.Contain(other));
            field.SetValue(map, null);
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.EqualTo(1));
            Assert.That(scene.GetRootGameObjects(), Does.Contain(other));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(map);
            UnityEngine.Object.DestroyImmediate(visual);
            SceneManager.UnloadSceneAsync(scene);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator BuildEnvironment_RejectsGameplayComponentsBeforeInstantiation()
    {
        var scene = SceneManager.CreateScene("Unsafe environment test " + Guid.NewGuid());
        var mapType = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
        var builder = Type.GetType("EachOneCoin.Gameplay.ArenaMapBuilder, Assembly-CSharp", true).GetMethod("BuildEnvironment");
        var map = ScriptableObject.CreateInstance(mapType);
        var visual = new GameObject("Unsafe source");
        visual.AddComponent<BoxCollider>();
        try
        {
            mapType.GetField("environmentPrefab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(map, visual);
            LogAssert.Expect(LogType.Warning, "地图环境模型只能包含视觉内容，不可包含碰撞体、刚体或脚本；已跳过环境模型。");
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.Zero);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(map);
            UnityEngine.Object.DestroyImmediate(visual);
            SceneManager.UnloadSceneAsync(scene);
        }
        yield return null;
    }
}
