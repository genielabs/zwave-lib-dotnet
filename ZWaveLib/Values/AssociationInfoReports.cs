namespace ZWaveLib.Values
{
    public sealed class ZWavePlusInfoReport
    {
        public byte Version { get; internal set; }
        public byte RoleType { get; internal set; }
        public byte NodeType { get; internal set; }
        public ushort? InstallerIcon { get; internal set; }
        public ushort? UserIcon { get; internal set; }
    }

    public sealed class AssociationGroupNameReport
    {
        public byte GroupId { get; internal set; }
        public string Name { get; internal set; }
    }

    public sealed class AssociationGroupInfoReport
    {
        public bool ListMode { get; internal set; }
        public bool DynamicInfo { get; internal set; }
        public AssociationGroupInfo[] Groups { get; internal set; }
    }

    public sealed class AssociationGroupInfo
    {
        public byte GroupId { get; internal set; }
        public byte Mode { get; internal set; }
        public ushort Profile { get; internal set; }
        public ushort EventCode { get; internal set; }
    }

    public sealed class AssociationGroupCommand
    {
        public ushort CommandClassId { get; internal set; }
        public byte CommandId { get; internal set; }
    }

    public sealed class AssociationGroupCommandListReport
    {
        public byte GroupId { get; internal set; }
        public AssociationGroupCommand[] Commands { get; internal set; }
    }

    public sealed class AssociationEndpoint
    {
        public byte NodeId { get; internal set; }
        public byte Endpoint { get; internal set; }
    }

    public sealed class MultiChannelAssociationReport
    {
        public byte GroupId { get; internal set; }
        public byte MaxNodes { get; internal set; }
        public byte[] Nodes { get; internal set; }
        public AssociationEndpoint[] Endpoints { get; internal set; }
    }
}
