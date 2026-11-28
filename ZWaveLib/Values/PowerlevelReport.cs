namespace ZWaveLib.Values
{
    public sealed class PowerlevelReport
    {
        public byte AttenuationDb { get; internal set; }
        public byte RemainingSeconds { get; internal set; }
    }
}
