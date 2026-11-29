using System.Collections.Generic;

namespace ZWaveLib.Values
{
    public sealed class SensorMultilevelSupportedTypes
    {
        public byte[] Types { get; private set; }

        internal static SensorMultilevelSupportedTypes Parse(byte[] frame)
        {
            if (frame.Length < 3) return null;
            var types = new List<byte>();
            // The first bit denotes sensor type 1. A sensor type occupies one byte.
            for (int type = 1; type <= byte.MaxValue && (type - 1) / 8 < frame.Length - 2; type++)
            {
                int bit = type - 1;
                if ((frame[2 + bit / 8] & (1 << (bit % 8))) != 0)
                    types.Add((byte)type);
            }
            return new SensorMultilevelSupportedTypes { Types = types.ToArray() };
        }
    }

    public sealed class SensorMultilevelSupportedScales
    {
        public byte SensorType { get; private set; }
        public byte[] Scales { get; private set; }

        internal static SensorMultilevelSupportedScales Parse(byte[] frame)
        {
            if (frame.Length < 4 || frame[2] == 0) return null;
            var scales = new List<byte>();
            for (byte scale = 0; scale < 4; scale++)
                if ((frame[3] & (1 << scale)) != 0) scales.Add(scale);
            return new SensorMultilevelSupportedScales { SensorType = frame[2], Scales = scales.ToArray() };
        }
    }
}
