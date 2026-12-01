using System;
using System.Collections.Generic;

namespace ZWaveLib.Values
{
    public sealed class ColorSwitchSupportedReport
    {
        public IReadOnlyList<ColorComponent> Components { get; }

        internal ColorSwitchSupportedReport(List<ColorComponent> components)
        {
            Components = components.AsReadOnly();
        }
    }

    public sealed class ColorSwitchReport
    {
        public ColorComponent Component { get; }
        public byte CurrentValue { get; }
        public byte? TargetValue { get; }
        public TimeSpan? RemainingDuration { get; }

        internal ColorSwitchReport(ColorComponent component, byte currentValue,
            byte? targetValue, TimeSpan? remainingDuration)
        {
            Component = component;
            CurrentValue = currentValue;
            TargetValue = targetValue;
            RemainingDuration = remainingDuration;
        }
    }
}
