using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ZWaveLib.Values;

namespace ZWaveLib.CommandClasses
{
    public class MultiChannelAssociation : ICommandClass
    {
        private const byte Id = (byte)CommandClass.MultiChannelAssociation;
        // The factory creates a new handler for each frame. Partial reports belong to the node and group.
        private static readonly ConditionalWeakTable<ZWaveNode, Dictionary<byte, Sequence>> Pending =
            new ConditionalWeakTable<ZWaveNode, Dictionary<byte, Sequence>>();

        private sealed class Sequence
        {
            public byte Remaining;
            public byte MaxNodes;
            public readonly List<byte> Nodes = new List<byte>();
            public readonly List<AssociationEndpoint> Endpoints = new List<AssociationEndpoint>();
        }

        public CommandClass GetClassId() => CommandClass.MultiChannelAssociation;

        public static ZWaveMessage GetGroupCount(ZWaveNode node) =>
            node.SendDataRequest(new byte[] { Id, 0x05 });

        public static ZWaveMessage Get(ZWaveNode node, byte groupId)
        {
            if (groupId == 0) throw new ArgumentOutOfRangeException(nameof(groupId));
            var groups = Pending.GetOrCreateValue(node);
            lock (groups) groups.Remove(groupId);
            return node.SendDataRequest(new byte[] { Id, 0x02, groupId });
        }

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 3) return null;
            if (message[1] == 0x06)
                return new NodeEvent(node, EventParameter.MultiChannelAssociationGroupCount, message[2], 0);
            if (message[1] != 0x03 || message.Length < 5 || message[2] == 0) return null;

            byte id = message[2], maxNodes = message[3], remaining = message[4];
            var groups = Pending.GetOrCreateValue(node);
            lock (groups)
            {
                if (!groups.TryGetValue(id, out var sequence))
                    sequence = new Sequence { MaxNodes = maxNodes };
                else if (remaining + 1 != sequence.Remaining || maxNodes != sequence.MaxNodes)
                {
                    groups.Remove(id);
                    return null;
                }

                int i = 5;
                while (i < message.Length && message[i] != 0)
                    sequence.Nodes.Add(message[i++]);
                if (i < message.Length)
                {
                    i++; // End of node-only destinations
                    if ((message.Length - i) % 2 != 0)
                    {
                        groups.Remove(id);
                        return null;
                    }
                    while (i < message.Length)
                    {
                        byte target = message[i++], endpoint = message[i++];
                        if ((endpoint & 0x80) == 0)
                            sequence.Endpoints.Add(new AssociationEndpoint { NodeId = target, Endpoint = endpoint });
                        else
                            for (byte bit = 0; bit < 7; bit++)
                                if ((endpoint & (1 << bit)) != 0)
                                    sequence.Endpoints.Add(new AssociationEndpoint { NodeId = target, Endpoint = (byte)(bit + 1) });
                    }
                }
                if (remaining > 0)
                {
                    sequence.Remaining = remaining;
                    groups[id] = sequence;
                    return null;
                }
                groups.Remove(id);
                var report = new MultiChannelAssociationReport {
                    GroupId = id, MaxNodes = maxNodes, Nodes = sequence.Nodes.ToArray(),
                    Endpoints = sequence.Endpoints.ToArray()
                };
                return new NodeEvent(node, EventParameter.MultiChannelAssociationReport, report, 0);
            }
        }
    }
}
