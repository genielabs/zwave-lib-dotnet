namespace ZWaveLib.CommandClasses
{
    public class DeviceResetLocally : ICommandClass
    {
        public CommandClass GetClassId() => CommandClass.DeviceResetLocally;

        public NodeEvent GetEvent(ZWaveNode node, byte[] message) =>
            message != null && message.Length >= 2 && message[1] == 0x01
                ? new NodeEvent(node, EventParameter.DeviceResetLocally, 1, 0) : null;
    }
}
