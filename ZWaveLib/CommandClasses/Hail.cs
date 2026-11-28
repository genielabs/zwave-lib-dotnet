namespace ZWaveLib.CommandClasses
{
    public class Hail : ICommandClass
    {
        public CommandClass GetClassId() => CommandClass.Hail;

        public NodeEvent GetEvent(ZWaveNode node, byte[] message) =>
            message != null && message.Length >= 2 && message[1] == 0x01
                ? new NodeEvent(node, EventParameter.Hail, 1, 0) : null;

        internal static CommandClass RefreshClass(ZWaveNode node)
        {
            bool Supports(CommandClass cc) =>
                ContainsSupported(node.NodeInformationFrame, 3, cc) ||
                ContainsSupported(node.SecuredNodeInformationFrame, 0, cc);

            if (Supports(CommandClass.SwitchMultilevel)) return CommandClass.SwitchMultilevel;
            if (Supports(CommandClass.SwitchBinary)) return CommandClass.SwitchBinary;
            return CommandClass.Basic;
        }

        private static bool ContainsSupported(byte[] frame, int offset, CommandClass cc)
        {
            for (int i = offset; frame != null && i < frame.Length; i++)
            {
                if (frame[i] == 0xef) break;
                if (frame[i] == (byte)cc) return true;
                if (frame[i] >= 0xf1) i++;
            }
            return false;
        }

        internal static void RequestState(ZWaveNode node)
        {
            switch (RefreshClass(node))
            {
                case CommandClass.SwitchMultilevel: SwitchMultilevel.Get(node); break;
                case CommandClass.SwitchBinary: SwitchBinary.Get(node); break;
                default: Basic.Get(node); break;
            }
        }
    }
}
