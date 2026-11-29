/*
  This file is part of ZWaveLib (https://github.com/genielabs/zwave-lib-dotnet)

  Copyright (2012-2018) G-Labs (https://github.com/genielabs)

  Licensed under the Apache License, Version 2.0 (the "License");
  you may not use this file except in compliance with the License.
  You may obtain a copy of the License at

    http://www.apache.org/licenses/LICENSE-2.0

  Unless required by applicable law or agreed to in writing, software
  distributed under the License is distributed on an "AS IS" BASIS,
  WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
  See the License for the specific language governing permissions and
  limitations under the License.
*/

/*
 *     Author: Generoso Martello <gene@homegenie.it>
 *     Project Homepage: https://github.com/genielabs/zwave-lib-dotnet
 */

namespace ZWaveLib.Values
{
    public enum ZWaveEnergyScaleType : int
    {
        kWh = 0x00,
        kVAh = 0x01,
        Watt = 0x02,
        Pulses = 0x03,
        ACVolt = 0x04,
        ACCurrent = 0x05,
        PowerFactor = 0x06,
        ReactivePower = 7,
        ReactiveEnergy = 8,
        Unknown = 0xFF
    }

    public enum MeterRateType
    {
        Unspecified = 0,
        Import = 1,
        Export = 2
    }

    public class EnergyValue
    {
        public EventParameter EventType = EventParameter.MeterReading;
        public ZWaveEnergyScaleType Parameter = ZWaveEnergyScaleType.Unknown;
        public double Value;
        public int MeterType { get; private set; }
        public int Scale { get; private set; }
        public MeterRateType RateType { get; private set; }

        public static EnergyValue Parse(byte[] message)
        {
            return Parse(message, 0);
        }

        internal static EnergyValue Parse(byte[] message, int version)
        {
            if (message == null || message.Length < 4 || message[0] != (byte)CommandClass.Meter ||
                message[1] != (byte)Command.MeterReport) return null;
            int size = message[3] & 7;
            int offset = 4 + size;
            if ((size != 1 && size != 2 && size != 4) || message.Length < offset) return null;

            var number = ZWaveValue.ExtractValueFromBytes(message, 4);
            int scale = number.Scale;
            if (version <= 0 || version >= 3) scale |= (message[2] & 0x80) >> 5;
            // In V4+ scale 7 is an escape. Scale 2 follows delta time and any previous value.
            if (scale == 7 && (version >= 4 || (version <= 0 && message.Length > offset)))
            {
                if (message.Length < offset + 2) return null;
                int delta = (message[offset] << 8) | message[offset + 1];
                offset += 2;
                // Some meters transmit a full-width previous-value slot even when delta is zero.
                if (delta != 0 || message.Length == offset + size + 1) offset += size;
                if (message.Length == offset + 1)
                    scale += message[offset];
                else if (version >= 4 || message.Length != offset)
                    return null;
            }

            var result = new EnergyValue
            {
                MeterType = message[2] & 0x1f,
                RateType = version == 1 ? MeterRateType.Unspecified : (MeterRateType)((message[2] >> 5) & 3),
                Scale = scale,
                Value = number.Value
            };
            if (result.MeterType != 1 || scale > 8) return result;
            result.Parameter = (ZWaveEnergyScaleType)scale;
            // Keep legacy consumption events numeric. Export readings must not overwrite consumption.
            if (result.RateType == MeterRateType.Export || (int)result.RateType > 2) return result;
            switch (result.Parameter)
            {
                case ZWaveEnergyScaleType.kWh: result.EventType = EventParameter.MeterKwHour; break;
                case ZWaveEnergyScaleType.kVAh: result.EventType = EventParameter.MeterKvaHour; break;
                case ZWaveEnergyScaleType.Watt: result.EventType = EventParameter.MeterWatt; break;
                case ZWaveEnergyScaleType.Pulses: result.EventType = EventParameter.MeterPulses; break;
                case ZWaveEnergyScaleType.ACVolt: result.EventType = EventParameter.MeterAcVolt; break;
                case ZWaveEnergyScaleType.ACCurrent: result.EventType = EventParameter.MeterAcCurrent; break;
                case ZWaveEnergyScaleType.PowerFactor: result.EventType = EventParameter.MeterPower; break;
            }
            return result;
        }
    }
}
