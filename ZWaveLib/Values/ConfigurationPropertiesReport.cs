namespace ZWaveLib.Values
{
    public enum ConfigurationValueFormat
    {
        SignedInteger, UnsignedInteger, Enumerated, BitField
    }

    public sealed class ConfigurationPropertiesReport
    {
        public ushort Parameter { get; internal set; }
        public int Size { get; internal set; }
        public ConfigurationValueFormat Format { get; internal set; }
        public long? Minimum { get; internal set; }
        public long? Maximum { get; internal set; }
        public long? DefaultValue { get; internal set; }
        public ushort NextParameter { get; internal set; }
        public bool? AltersCapabilities { get; internal set; }
        public bool? IsReadOnly { get; internal set; }
        public bool? IsAdvanced { get; internal set; }
        public bool? NoBulkSupport { get; internal set; }
    }
}
