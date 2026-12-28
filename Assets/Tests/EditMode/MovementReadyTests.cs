using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public sealed class MovementReadyTests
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
        private object queue;
        private object connection;
        private IDictionary connections;
        private FieldInfo transport;
        private object previousTransport;
        private ushort version;
        private const int Id = -517;

        [SetUp]
        public void SetUp()
        {
            var server = Type.GetType("Mirror.NetworkServer, Mirror", true);
            Assert.That(server.GetProperty("active").GetValue(null), Is.False);
            connections = (IDictionary)server.GetField("connections").GetValue(null);
            Assert.That(connections.Contains(Id), Is.False);
            root = new GameObject("MovementReadyTests");
            root.SetActive(false);
            transport = Type.GetType("Mirror.Transport, Mirror", true).GetField("active");
            previousTransport = transport.GetValue(null);
            // The inactive EditMode fixture needs a packet size without starting a socket or running Awake.
            transport.SetValue(null, root.AddComponent(Type.GetType("Mirror.TelepathyTransport, Mirror.Transports", true)));
            manager = root.AddComponent(Networking("LanNetworkManager"));
            controller = root.AddComponent(Networking("NetworkMatchController"));
            queue = Field(manager, "earlyReady");
            var room = Activator.CreateInstance(Networking("RoomState"));
            Set(manager, "room", room);
            Call(room, "Add", 0);
            Assert.That(Call(room, "Add", Id), Is.EqualTo(1));
            manager.GetType().GetProperty("MatchStarted").SetValue(manager, true);
            connection = Connection(Id);
            connections.Add(Id, connection);
            version = (ushort)Networking("MatchRulesProtocol").GetField("Version").GetRawConstantValue();
        }

        [TearDown]
        public void TearDown()
        {
            if (connection != null) connections.Remove(Id);
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            if (transport != null) transport.SetValue(null, previousTransport);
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
            Set(controller, "authoritativeRules", rules);
            Set(controller, "hasAuthoritativeRules", true);
            Call(manager, "OnHostRulesInitialized", controller);
        }

        private bool Pending => (bool)Call(Field(manager, "pendingRules"), "IsPending", Id);

        [TestCase(true)]
        [TestCase(false)]
        public void Ready_InEitherOrder_OffersOnceAndRequiresConfirmation(bool early)
        {
            if (!early) InitializeRules();
            Ready();
            Assert.That(Pending, Is.EqualTo(!early));
            Ready();
            if (early) InitializeRules();
            Assert.That(Pending, Is.True);
            Assert.That(Call(manager, "IsGameplayReady", connection), Is.False);
            var ack = Activator.CreateInstance(Networking("MatchRulesAcknowledged"));
            var rules = Field(controller, "authoritativeRules");
            foreach (var field in ack.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                field.SetValue(ack, Field(rules, field.Name));
            Call(manager, "OnMatchRulesAcknowledged", connection, ack);
            Ready();
            Assert.That(Pending, Is.False);
            Assert.That(Call(manager, "IsGameplayReady", connection), Is.True);
        }

        [Test]
        public void DuplicateAndSecondPlayer_DoNotExtendFirstDeadline()
        {
            Assert.That(Call(queue, "Enqueue", connection, 1, 2d), Is.True);
            Assert.That(Call(queue, "Enqueue", connection, 1, 8d), Is.False);
            Assert.That(Call(queue, "Enqueue", Connection(0), 0, 9d), Is.True);
            Assert.That(Call(queue, "HasTimedOut", 11.99d), Is.False);
            Assert.That(Call(queue, "HasTimedOut", 12d), Is.True);
            Assert.That(((Array)Call(queue, "Drain")).Length, Is.EqualTo(2));
            Assert.That(Call(queue, "HasTimedOut", 13d), Is.False);
        }

        [Test]
        public void RemovedSeat_IsSkippedWhenHostFinishesInitialization()
        {
            Ready();
            Call(Field(manager, "room"), "Remove", Id);
            InitializeRules();
            Assert.That(Pending, Is.False);
            Assert.That(((Array)Call(queue, "Drain")).Length, Is.Zero);
        }

        [Test]
        public void ReusedId_DoesNotReceiveOldOffer()
        {
            Ready();
            connections[Id] = Connection(Id);
            InitializeRules();
            Assert.That(Pending, Is.False);
            connection = connections[Id];
            Ready();
            Assert.That(Pending, Is.True);
        }

        [Test]
        public void Disconnect_RemovesWaitingRequestAndResetsDeadline()
        {
            Call(queue, "Enqueue", connection, 1, 0d);
            Call(manager, "RemoveRuleHandshake", Id);
            Assert.That(Call(queue, "HasTimedOut", 11d), Is.False);
            Assert.That(Call(queue, "Enqueue", Connection(Id), 1, 12d), Is.True);
            Assert.That(Call(queue, "HasTimedOut", 13d), Is.False);
        }

        [Test]
        public void NewMatch_DiscardsQueuedAndOfferedRules()
        {
            Ready();
            Call(manager, "ClearRuleHandshake");
            InitializeRules();
            Assert.That(Pending, Is.False);
            Ready();
            Assert.That(Pending, Is.True);
            Call(manager, "ClearRuleHandshake");
            Ready();
            Assert.That(Pending, Is.False);
            InitializeRules();
            Assert.That(Pending, Is.True);
        }
    }
}
