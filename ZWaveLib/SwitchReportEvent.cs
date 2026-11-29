using System;

namespace ZWaveLib
{
    public sealed class SwitchReportEvent : NodeEvent
    {
        // Value retains the numeric current level used by existing NodeEvent subscribers.
        public byte? TargetValue { get; }
        public TimeSpan? RemainingDuration { get; }

        private SwitchReportEvent(ZWaveNode node, EventParameter parameter, byte current,
            byte? target, TimeSpan? remainingDuration) : base(node, parameter, (double)current, 0)
        {
            TargetValue = target;
            RemainingDuration = remainingDuration;
        }

        internal static NodeEvent Decode(ZWaveNode node, CommandClass commandClass, byte[] frame)
        {
            if (frame == null || frame.Length < 3 || frame[0] != (byte)commandClass)
                return null;

            bool binary = commandClass == CommandClass.SwitchBinary;
            var parameter = binary ? EventParameter.SwitchBinary : EventParameter.SwitchMultilevel;
            // Both classes use 0x01 for Set and 0x03 for Report.
            if (frame[1] == (byte)Command.SwitchBinarySet)
            {
                // Existing devices can send Set as a notification. Its optional duration
                // is a command parameter, not a report of the remaining transition time.
                byte value = frame[2];
                if (value > 99 && value != 0xff) return null;
                return new NodeEvent(node, parameter, (double)value, 0);
            }
            if (frame[1] != (byte)Command.SwitchBinaryReport || frame.Length == 4)
                return null;

            byte? current = ReportValue(frame[2], binary);
            // Unknown (0xfe) or reserved values must not update MIG's numeric Status.Level.
            if (!current.HasValue) return null;

            byte? target = null;
            TimeSpan? remaining = null;
            if (frame.Length >= 5)
            {
                target = ReportValue(frame[3], binary);
                byte duration = frame[4];
                if (duration <= 0x7f) remaining = TimeSpan.FromSeconds(duration);
                else if (duration < 0xfe) remaining = TimeSpan.FromMinutes(duration - 0x7f);
            }
            return new SwitchReportEvent(node, parameter, current.Value, target, remaining);
        }

        private static byte? ReportValue(byte value, bool binary)
        {
            if (value == 0xff) return binary ? (byte)0xff : (byte)99;
            if (value == 0 || (!binary && value <= 99)) return value;
            return null;
        }
    }
}
