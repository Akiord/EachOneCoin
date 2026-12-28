using System.Collections.Generic;

namespace EachOneCoin.Networking
{
    public sealed class MatchRulesHandshake
    {
        private readonly Dictionary<int, MatchRulesMessage> pending = new Dictionary<int, MatchRulesMessage>();

        public bool Offer(int connectionId, MatchRulesMessage rules)
        {
            // Transport connection IDs are opaque signed integers (KCP hashes endpoints).
            if (!MatchRulesProtocol.IsValid(rules)) return false;
            pending[connectionId] = rules;
            return true;
        }

        public bool IsPending(int connectionId) => pending.ContainsKey(connectionId);

        public bool Confirm(int connectionId, MatchRulesAcknowledged acknowledgement)
            => TryConfirm(connectionId, acknowledgement, out _);

        public bool TryConfirm(int connectionId, MatchRulesAcknowledged acknowledgement, out string error)
        {
            if (!pending.TryGetValue(connectionId, out var rules))
            {
                error = "该连接没有待确认的规则";
                return false;
            }
            error = MatchRulesProtocol.ConfirmationError(rules, acknowledgement);
            if (error != null) return false;
            pending.Remove(connectionId);
            return true;
        }

        public void Remove(int connectionId) => pending.Remove(connectionId);
        public void Clear() => pending.Clear();
    }
}
