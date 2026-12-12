using System;
using System.Collections.Generic;
using System.Linq;
using EachOneCoin;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class TutorialMapDesignTests
{
    [Test]
    public void FirstPage_LessonsAreReachableAndShortcutIsShorterThanDetour()
    {
        var map = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/TutorialMap.asset");
        var lesson = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Tutorial/TutorialLessonConfig.asset"));
        var validator = Type.GetType("EachOneCoin.Gameplay.ArenaMapValidator, Assembly-CSharp", true);
        object[] args = { map, null };
        Assert.That(validator.GetMethod("TryValidate").Invoke(null, args), Is.True, args[1] as string);
        var data = new SerializedObject(map);
        Assert.That(data.FindProperty("width").intValue, Is.EqualTo(17));
        Assert.That(data.FindProperty("height").intValue, Is.EqualTo(13));
        var cells = data.FindProperty("cells");
        var floor = new HashSet<Vector2Int>();
        for (int i = 0; i < cells.arraySize; i++)
        {
            var terrain = cells.GetArrayElementAtIndex(i).FindPropertyRelative("terrain");
            if (terrain.enumNames[terrain.enumValueIndex] == "Ground") floor.Add(new Vector2Int(i / 13, i % 13));
        }
        var mines = (Vector2Int[])map.GetType().GetProperty("Mines").GetValue(map);
        floor.ExceptWith(mines);
        var start = data.FindProperty("spawns").GetArrayElementAtIndex(0).vector2IntValue;
        var directions = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        Dictionary<Vector2Int, int> Explore(Vector2Int origin)
        {
            var distance = new Dictionary<Vector2Int, int> { [origin] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(origin);
            while (queue.Count > 0)
            {
                var from = queue.Dequeue();
                foreach (var d in directions)
                {
                    var to = from + d;
                    if (!floor.Contains(to) || distance.ContainsKey(to)) continue;
                    distance[to] = distance[from] + 1;
                    queue.Enqueue(to);
                }
            }
            return distance;
        }
        var reachable = Explore(start);
        Vector2Int Anchor(string key) => lesson.FindProperty(key).vector2IntValue;
        foreach (var key in new[] { "delayedPad", "sprintStart", "sprintExit", "attackStart", "fork", "finish" })
            Assert.That(reachable.ContainsKey(Anchor(key)), Is.True, key);
        var lane = lesson.FindProperty("paintLane");
        for (int i = 0; i < lane.arraySize; i++)
            Assert.That(reachable.ContainsKey(lane.GetArrayElementAtIndex(i).vector2IntValue), Is.True);
        var mine = mines[lesson.FindProperty("mineIndex").intValue];
        foreach (var offset in new[] { new Vector2Int(0, 2), new Vector2Int(1, -1), new Vector2Int(-1, -1) })
            Assert.That(reachable.ContainsKey(mine + offset), Is.True, "coin landing");
        var shortcut = Explore(Anchor("fork"))[Anchor("finish")];
        Assert.That(floor.Remove(new Vector2Int(10, 3)), Is.True);
        Assert.That(Explore(Anchor("fork"))[Anchor("finish")], Is.GreaterThan(shortcut));
    }
}

public class ArenaMapDesignTests
{
    private const string Folder = "Assets/Data/Maps/";
    private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
    private ScriptableObject map;
    private Vector2Int[] spawns, mines;
    private readonly HashSet<Vector2Int> walkable = new HashSet<Vector2Int>();

    [SetUp]
    public void LoadPlaza()
    {
        map = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Folder + "FoldedPlazaMap.asset");
        Assert.That(map, Is.Not.Null);
        var type = map.GetType();
        spawns = (Vector2Int[])type.GetProperty("Spawns").GetValue(map);
        mines = (Vector2Int[])type.GetProperty("Mines").GetValue(map);
        Assert.That(type.GetProperty("Width").GetValue(map), Is.EqualTo(17));
        Assert.That(type.GetProperty("Height").GetValue(map), Is.EqualTo(17));
        var data = new SerializedObject(map);
        var cells = data.FindProperty("cells");
        walkable.Clear();
        // On this flat map only walls and the four mine cores block travel.
        for (int i = 0; i < cells.arraySize; i++)
        {
            var cell = cells.GetArrayElementAtIndex(i);
            var terrain = cell.FindPropertyRelative("terrain");
            var name = terrain.enumNames[terrain.enumValueIndex];
            Assert.That(name, Is.EqualTo("Ground").Or.EqualTo("Wall"));
            Assert.That(cell.FindPropertyRelative("height").intValue, Is.Zero);
            if (name == "Ground") walkable.Add(new Vector2Int(i / 17, i % 17));
        }
        walkable.ExceptWith(mines);
    }

    [Test]
    public void FoldedPlaza_ResolvesFromCatalogByNetworkIdAndFingerprint()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Folder + "ArenaMapCatalog.asset");
        var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true);
        var hash = fingerprint.GetMethod("Compute").Invoke(null, new object[] { map });
        object[] args = { "folded-plaza", hash, null };
        Assert.That(catalog.GetType().GetMethod("TryResolveNetworkMap").Invoke(catalog, args), Is.True);
        Assert.That(args[2], Is.SameAs(map));
    }

    [Test]
    public void FoldedPlaza_QuarterTurnsPreserveRoutesSpawnsAndMines()
    {
        Vector2Int Rotate(Vector2Int p) => new Vector2Int(16 - p.y, p.x);
        CollectionAssert.AreEquivalent(spawns, spawns.Select(Rotate));
        CollectionAssert.AreEquivalent(mines, mines.Select(Rotate));
        CollectionAssert.AreEquivalent(walkable, walkable.Select(Rotate));
    }

    [Test]
    public void FoldedPlaza_AllSpawnsReachEveryFloorAndHaveTwoEquallyCloseMines()
    {
        Assert.That(walkable.Count, Is.EqualTo(261));
        foreach (var spawn in spawns)
        {
            var distance = new Dictionary<Vector2Int, int> { [spawn] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(spawn);
            while (queue.Count > 0)
            {
                var from = queue.Dequeue();
                foreach (var direction in Directions)
                {
                    var next = from + direction;
                    if (!walkable.Contains(next) || distance.ContainsKey(next)) continue;
                    distance.Add(next, distance[from] + 1);
                    queue.Enqueue(next);
                }
            }
            Assert.That(distance.Count, Is.EqualTo(walkable.Count), spawn.ToString());
            Assert.That(distance[new Vector2Int(8, 8)], Is.EqualTo(11));
            var approaches = mines.Select(mine => Directions.Min(d => distance[mine + d]));
            CollectionAssert.AreEquivalent(new[] { 6, 6, 14, 14 }, approaches, spawn.ToString());
        }
    }

    [Test]
    public void FoldedPlaza_EachMineHasRoomForFourDispersedCoinsOnTheInnerRing()
    {
        foreach (var mine in mines)
        {
            var candidates = Directions.Select(d => mine + d * 2).ToArray();
            Assert.That(candidates.Length, Is.EqualTo(CoinSpawnSchedule.MaximumCoinsPerEvent));
            foreach (var cell in candidates)
            {
                Assert.That(walkable.Contains(cell), Is.True, cell.ToString());
                CollectionAssert.DoesNotContain(spawns, cell);
            }
        }
    }
}
