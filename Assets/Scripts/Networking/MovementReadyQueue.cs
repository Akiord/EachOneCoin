using System.Collections.Generic;
using Mirror;

namespace EachOneCoin.Networking
{
    internal sealed class MovementReadyQueue
    {
        private const double TimeoutSeconds = 10d;
        private readonly Dictionary<int, Request> waiting = new Dictionary<int, Request>();
        private double deadline;

        public readonly struct Request
        {
            public readonly NetworkConnectionToClient Connection;
            public readonly int Slot;
            public readonly double ReceivedAt;

            public Request(NetworkConnectionToClient connection, int slot, double receivedAt)
            {
                Connection = connection;
                Slot = slot;
                ReceivedAt = receivedAt;
            }
        }

        public bool Enqueue(NetworkConnectionToClient connection, int slot, double now)
        {
            if (waiting.ContainsKey(connection.connectionId)) return false;
            if (waiting.Count == 0) deadline = now + TimeoutSeconds;
            waiting.Add(connection.connectionId, new Request(connection, slot, now));
            return true;
        }

        public bool HasTimedOut(double now) => waiting.Count > 0 && now >= deadline;

        public Request[] Drain()
        {
            if (waiting.Count == 0) return System.Array.Empty<Request>();
            var requests = new Request[waiting.Count];
            waiting.Values.CopyTo(requests, 0);
            waiting.Clear();
            return requests;
        }

        public void Remove(int connectionId) => waiting.Remove(connectionId);
        public void Clear() => waiting.Clear();
    }
}
