using ZWaveLib.Values;

namespace ZWaveLib.CommandClasses
{
    public class Powerlevel : ICommandClass
    {
        public CommandClass GetClassId() => CommandClass.Powerlevel;

        public static ZWaveMessage Get(ZWaveNode node) =>
            node.SendDataRequest(new byte[] { (byte)CommandClass.Powerlevel, 0x02 });

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 4 || message[1] != 0x03 || message[2] > 9)
                return null;

            var report = new PowerlevelReport {
                AttenuationDb = message[2],
                RemainingSeconds = message[2] == 0 ? (byte)0 : message[3]
            };
            return new NodeEvent(node, EventParameter.PowerlevelReport, report, 0);
        }
    }
}
