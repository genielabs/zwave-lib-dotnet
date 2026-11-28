using System;
using System.Collections.Generic;
using System.Text;
using ZWaveLib.Values;

namespace ZWaveLib.CommandClasses
{
    public class AssociationGroupInformation : ICommandClass
    {
        private const byte Id = (byte)CommandClass.AssociationGroupInformation;
        public CommandClass GetClassId() => CommandClass.AssociationGroupInformation;

        private static byte Group(byte id) => id != 0 ? id : throw new ArgumentOutOfRangeException(nameof(id));

        public static ZWaveMessage GetName(ZWaveNode node, byte groupId) =>
            node.SendDataRequest(new byte[] { Id, 0x01, Group(groupId) });

        public static ZWaveMessage GetInfo(ZWaveNode node, byte groupId) =>
            node.SendDataRequest(new byte[] { Id, 0x03, 0, Group(groupId) });

        public static ZWaveMessage GetAllInfo(ZWaveNode node) =>
            node.SendDataRequest(new byte[] { Id, 0x03, 0x40, 0 });

        public static ZWaveMessage GetCommandList(ZWaveNode node, byte groupId) =>
            node.SendDataRequest(new byte[] { Id, 0x05, 0, Group(groupId) });

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 3) return null;
            switch (message[1])
            {
                case 0x02:
                    if (message.Length < 4 || message.Length < 4 + message[3]) return null;
                    var name = new AssociationGroupNameReport {
                        GroupId = message[2], Name = Encoding.UTF8.GetString(message, 4, message[3]).TrimEnd('\0')
                    };
                    return new NodeEvent(node, EventParameter.AssociationGroupNameReport, name, 0);
                case 0x04:
                    int count = message[2] & 0x3f;
                    if (message.Length < 3 + count * 7) return null;
                    var groups = new AssociationGroupInfo[count];
                    for (int i = 0; i < count; i++)
                    {
                        int offset = 3 + i * 7;
                        groups[i] = new AssociationGroupInfo {
                            GroupId = message[offset], Mode = message[offset + 1],
                            Profile = (ushort)((message[offset + 2] << 8) | message[offset + 3]),
                            EventCode = (ushort)((message[offset + 5] << 8) | message[offset + 6])
                        };
                    }
                    var info = new AssociationGroupInfoReport {
                        DynamicInfo = (message[2] & 0x40) != 0, ListMode = (message[2] & 0x80) != 0, Groups = groups
                    };
                    return new NodeEvent(node, EventParameter.AssociationGroupInfoReport, info, 0);
                case 0x06:
                    if (message.Length < 4 || message.Length < 4 + message[3]) return null;
                    int end = 4 + message[3];
                    var commands = new List<AssociationGroupCommand>();
                    for (int index = 4; index < end;)
                    {
                        ushort cc = message[index++];
                        if (cc >= 0xf1)
                        {
                            if (index == end) return null;
                            cc = (ushort)((cc << 8) | message[index++]);
                        }
                        if (index == end) return null;
                        commands.Add(new AssociationGroupCommand { CommandClassId = cc, CommandId = message[index++] });
                    }
                    var list = new AssociationGroupCommandListReport { GroupId = message[2], Commands = commands.ToArray() };
                    return new NodeEvent(node, EventParameter.AssociationGroupCommandListReport, list, 0);
                default:
                    return null;
            }
        }
    }
}
