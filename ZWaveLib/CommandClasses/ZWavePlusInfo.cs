using ZWaveLib.Values;

namespace ZWaveLib.CommandClasses
{
    public class ZWavePlusInfo : ICommandClass
    {
        public CommandClass GetClassId() => CommandClass.ZWavePlusInfo;

        public static ZWaveMessage Get(ZWaveNode node) =>
            node.SendDataRequest(new byte[] { (byte)CommandClass.ZWavePlusInfo, 0x01 });

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 5 || message[1] != 0x02 ||
                (message.Length > 5 && message.Length < 9))
                return null;
            var report = new ZWavePlusInfoReport {
                Version = message[2], RoleType = message[3], NodeType = message[4]
            };
            if (message.Length >= 9)
            {
                report.InstallerIcon = (ushort)((message[5] << 8) | message[6]);
                report.UserIcon = (ushort)((message[7] << 8) | message[8]);
            }
            return new NodeEvent(node, EventParameter.ZWavePlusInfoReport, report, 0);
        }
    }
}
