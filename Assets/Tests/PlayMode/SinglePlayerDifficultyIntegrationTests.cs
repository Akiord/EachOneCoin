using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public class SinglePlayerDifficultyIntegrationTests
    {
        private const string ScenePath = "Assets/Scenes/ArenaScene.unity";
        private Scene scene;
        private Type selectionType;
        private object previous;
        private bool loaded;

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator CatalogMaps_DefaultDifficultyDeliverAllAnnouncedCoinsAtTheirReservedPositions()
        {
            const string catalogPath = "Assets/Data/Maps/ArenaMapCatalog.asset";
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>(catalogPath);
            var maps = (Array)catalog.GetType().GetProperty("Maps").GetValue(catalog);
            var mapSelection = Type.GetType("EachOneCoin.Gameplay.ArenaMapSelection, Assembly-CSharp", true).GetProperty("Selected");
            var previousMap = mapSelection.GetValue(null);
            var random = UnityEngine.Random.state;
            selectionType = Type.GetType("EachOneCoin.Gameplay.MatchDifficultySelection, Assembly-CSharp", true);
            var selection = selectionType.GetProperty("Selected");
            previous = selection.GetValue(null);
            var settings = MatchDifficultySettings.Default;
            var type = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            try
            {
                selection.SetValue(null, settings);
                foreach (ScriptableObject map in maps)
                {
                    TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
                    Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
                    mapSelection.SetValue(null, map);
                    yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
                    scene = SceneManager.GetSceneByPath(ScenePath);
                    loaded = true;
                    var match = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).Single();
                    float deadline = Time.realtimeSinceStartup + 5f;
                    while (type.GetProperty("Model").GetValue(match) == null && Time.realtimeSinceStartup < deadline) yield return null;
                    var model = (MatchModel)type.GetProperty("Model").GetValue(match);
                    Assert.That(model, Is.Not.Null, map.name);
                    Assert.That(type.GetProperty("MapDefinition").GetValue(match), Is.SameAs(map));
                    ((Behaviour)match).enabled = false;
                    Assert.That(((MatchSystem)type.GetProperty("Rules").GetValue(match)).StartMatch(), Is.True);
                    var coins = type.GetProperty("Coins").GetValue(match);
                    var advance = coins.GetType().GetMethod("AdvanceMatch");
                    var warnings = new List<GridPosition>();
                    var actual = new List<GridPosition>();
                    var expected = new List<GridPosition>();
                    double elapsed = 0;
                    for (int i = 0; i < CoinSpawnSchedule.EventCount; i++)
                    {
                        advance.Invoke(coins, new object[] { (float)(CoinSpawnSchedule.WarningStart(i) - elapsed) });
                        coins.GetType().GetMethod("CopyWarningCells").Invoke(coins, new object[] { warnings });
                        Assert.That(warnings.Count, Is.EqualTo(settings.CoinsPerEvent), $"{map.name} 第 {i + 1} 次预警");
                        foreach (var cell in warnings)
                        {
                            Assert.That(model.Grid.IsBlocked(cell), Is.False);
                            Assert.That(model.Participants.Any(p => p.Spawn.Equals(cell)), Is.False);
                        }
                        expected.AddRange(warnings);
                        Assert.That(expected, Is.Unique, map.name);
                        advance.Invoke(coins, new object[] { (float)CoinSpawnSchedule.WarningSeconds });
                        coins.GetType().GetMethod("CopyActiveCoins").Invoke(coins, new object[] { actual });
                        CollectionAssert.AreEquivalent(expected, actual, $"{map.name} 第 {i + 1} 次落币");
                        elapsed = CoinSpawnSchedule.EventTime(i);
                    }
                    yield return SceneManager.UnloadSceneAsync(scene);
                    loaded = false;
                }
            }
            finally
            {
                mapSelection.SetValue(null, previousMap);
                UnityEngine.Random.state = random;
            }
        }
#endif

        [UnityTest]
        public IEnumerator SelectedSettings_InitializeSinglePlayerMatch()
        {
            TestSessionGuard.EnsureAvailable(GameArchitecture.Interface.GetModel<MatchSessionModel>());
            Assert.That(SceneManager.GetSceneByPath(ScenePath).isLoaded, Is.False);
            selectionType = Type.GetType("EachOneCoin.Gameplay.MatchDifficultySelection, Assembly-CSharp", true);
            var selection = selectionType.GetProperty("Selected");
            previous = selection.GetValue(null);
            var settings = MatchDifficultySettings.Default;
            settings.health = HealthDifficulty.Relaxed;
            settings.coins = CoinDifficulty.Relaxed;
            selection.SetValue(null, settings);
            var operation = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            scene = SceneManager.GetSceneByPath(ScenePath);
            loaded = true;
            var type = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var match = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).Single();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (type.GetProperty("Model").GetValue(match) == null && Time.realtimeSinceStartup < deadline) yield return null;
            var model = (MatchModel)type.GetProperty("Model").GetValue(match);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.PaintRule, Is.EqualTo(PaintDifficulty.Easy));
            Assert.That(model.Participants[0].MaxHealth, Is.EqualTo(9));
            Assert.That(model.AttackDamageOverride, Is.EqualTo(3));
            Assert.That(type.GetProperty("InitialHealth").GetValue(match), Is.EqualTo(9));
            var coins = type.GetProperty("Coins").GetValue(match);
            var field = coins.GetType().GetField("coinsPerEvent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.That(field.GetValue(coins), Is.EqualTo(4));
            ((Behaviour)match).enabled = false;
            var rules = (MatchSystem)type.GetProperty("Rules").GetValue(match);
            Assert.That(rules.StartMatch(), Is.True);
            coins.GetType().GetMethod("AdvanceMatch").Invoke(coins, new object[] { 3.5f });
            var warningCells = new System.Collections.Generic.List<GridPosition>();
            coins.GetType().GetMethod("CopyWarningCells").Invoke(coins, new object[] { warningCells });
            Assert.That(warningCells.Count, Is.EqualTo(4), "首个事件应预告四个安全格。");
            Assert.That(warningCells, Is.Unique);
            coins.GetType().GetMethod("AdvanceMatch").Invoke(coins, new object[] { 1.5f });
            var actualCells = new System.Collections.Generic.List<GridPosition>();
            coins.GetType().GetMethod("CopyActiveCoins").Invoke(coins, new object[] { actualCells });
            Assert.That(actualCells.Count, Is.EqualTo(4));
            CollectionAssert.AreEquivalent(warningCells, actualCells);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (loaded && scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            if (selectionType != null) selectionType.GetProperty("Selected").SetValue(null, previous);
        }
    }
}
