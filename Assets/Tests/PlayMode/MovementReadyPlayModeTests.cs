using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public sealed class MovementReadyPlayModeTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static Type Networking(string name) => Type.GetType("EachOneCoin.Networking." + name + ", Assembly-CSharp", true);
        private static object Field(object target, string name) => target.GetType().GetField(name, Instance).GetValue(target);
        private static void Set(object target, string name, object value) => target.GetType().GetField(name, Instance).SetValue(target, value);
        private static object Call(object target, string name, params object[] args)
            => target.GetType().GetMethod(name, Instance).Invoke(target, args);

        private GameObject root;
        private object manager;
        private object controller;
        private object connection;
        private IDictionary connections;
        private FieldInfo transport;
        private object previousTransport;
        private ushort version;
        private const int Id = -518;
        private Scene previousScene;
        private Scene temporaryBoot;

        [SetUp]
        public void SetUp()
        {
            var server = Type.GetType("Mirror.NetworkServer, Mirror", true);
            Assert.That(server.GetProperty("active").GetValue(null), Is.False);
            connections = (IDictionary)server.GetField("connections").GetValue(null);
            Assert.That(connections.Contains(Id), Is.False);
            root = new GameObject("MovementReadyPlayModeTests");
            root.SetActive(false);
            transport = Type.GetType("Mirror.Transport, Mirror", true).GetField("active");
            previousTransport = transport.GetValue(null);
            // Keep the fixture inactive so Mirror can batch messages without opening a socket.
            transport.SetValue(null, root.AddComponent(Type.GetType("Mirror.TelepathyTransport, Mirror.Transports", true)));
            manager = root.AddComponent(Networking("LanNetworkManager"));
            controller = root.AddComponent(Networking("NetworkMatchController"));
            var room = Activator.CreateInstance(Networking("RoomState"));
            Set(manager, "room", room);
            Call(room, "Add", 0);
            Assert.That(Call(room, "Add", Id), Is.EqualTo(1));
            manager.GetType().GetProperty("MatchStarted").SetValue(manager, true);
            connection = Connection(Id);
            connections.Add(Id, connection);
            version = (ushort)Networking("MatchRulesProtocol").GetField("Version").GetRawConstantValue();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (connection != null) connections.Remove(Id);
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            if (transport != null) transport.SetValue(null, previousTransport);
            if (temporaryBoot.IsValid())
            {
                SceneManager.SetActiveScene(previousScene);
                yield return SceneManager.UnloadSceneAsync(temporaryBoot);
            }
        }

        private static object Connection(int id)
        {
            var conn = Activator.CreateInstance(Type.GetType("Mirror.NetworkConnectionToClient, Mirror", true), id, "localhost");
            Set(conn, "isAuthenticated", true);
            return conn;
        }

        private void Ready()
        {
            var message = Activator.CreateInstance(Networking("MovementReady"));
            Set(message, "protocolVersion", version);
            Call(manager, "OnMovementReady", connection, message);
        }

        private void InitializeRules()
        {
            var rules = Activator.CreateInstance(Networking("MatchRulesMessage"));
            Set(rules, "protocolVersion", version);
            Set(rules, "coinsToWin", 6);
            Set(rules, "durationSeconds", 120f);
            Set(rules, "mapFingerprint", new string('a', 64));
            Set(rules, "paintDifficulty", (byte)PaintDifficulty.Connected);
            Set(rules, "coinDifficulty", (byte)CoinDifficulty.Hard);
            Set(rules, "healthDifficulty", (byte)HealthDifficulty.Hard);
            Set(rules, "npcDifficulty", (byte)2);
            Set(controller, "authoritativeRules", rules);
            Set(controller, "hasAuthoritativeRules", true);
            Call(manager, "OnHostRulesInitialized", controller);
        }

        private bool Pending => (bool)Call(Field(manager, "pendingRules"), "IsPending", Id);

        [UnityTest]
        public IEnumerator EarlyReady_WaitsAcrossFramesAndRequiresHighestDifficultyAcknowledgement()
        {
            Ready();
            yield return null;
            Ready();
            yield return null;
            Assert.That(Pending, Is.False);
            Assert.That(Call(manager, "IsGameplayReady", connection), Is.False);

            InitializeRules();
            yield return null;
            Assert.That(Pending, Is.True);
            Assert.That(Call(manager, "IsGameplayReady", connection), Is.False);
            var ack = Networking("MatchRulesProtocol").GetMethod("Acknowledge")
                .Invoke(null, new[] { Field(controller, "authoritativeRules") });
            Call(manager, "OnMatchRulesAcknowledged", connection, ack);
            yield return null;
            Assert.That(Pending, Is.False);
            Assert.That(Call(manager, "IsGameplayReady", connection), Is.True);
        }

        [UnityTest]
        public IEnumerator MissingHostRules_LoadingTimeoutClearsQueueAndPreservesReason()
        {
            // The real failure path clears the reconnect session and returns to BootScene.
            var sessionPath = (string)Networking("ReconnectSessionStore").GetProperty("FilePath",
                BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            if (System.IO.File.Exists(sessionPath)) Assert.Ignore("保留当前项目已保存的重连会话。");
            previousScene = SceneManager.GetActiveScene();
            if (previousScene.name != "BootScene")
            {
                Assert.That(SceneManager.GetSceneByName("BootScene").isLoaded, Is.False);
                temporaryBoot = SceneManager.CreateScene("BootScene");
                Assert.That(SceneManager.SetActiveScene(temporaryBoot), Is.True);
            }
            Ready();
            var loading = (IEnumerator)Call(manager, "LoadingTimeout");
            Assert.That(loading.MoveNext(), Is.True);
            yield return null;
            Assert.That(Pending, Is.False);
            var queue = Field(manager, "earlyReady");
            // Move only the queue deadline into the past to exercise the actual next-frame timeout branch.
            Set(queue, "deadline", Time.realtimeSinceStartupAsDouble - 1d);
            Assert.That(loading.MoveNext(), Is.False);
            Assert.That(manager.GetType().GetProperty("MatchStarted").GetValue(manager), Is.False);
            Assert.That(manager.GetType().GetProperty("Status").GetValue(manager), Does.Contain("超时"));
            Assert.That(((Array)Call(queue, "Drain")).Length, Is.Zero);
            Assert.That(Pending, Is.False);
        }
    }
}
