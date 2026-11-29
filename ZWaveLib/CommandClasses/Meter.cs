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

using System;
using ZWaveLib.Values;

namespace ZWaveLib.CommandClasses
{
    public class Meter : ICommandClass
    {
        public CommandClass GetClassId()
        {
            return CommandClass.Meter;
        }

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 2)
                return null;
            if (message[1] == (byte)Command.MeterSupportedReport)
            {
                int version = node.GetCommandClass(CommandClass.Meter)?.Version ?? -1;
                var report = MeterSupportedReport.Parse(message, version);
                return report == null ? null : new NodeEvent(node, EventParameter.MeterSupportedReport, report, 0);
            }
            var reading = EnergyValue.Parse(message, node.GetCommandClass(CommandClass.Meter)?.Version ?? 0);
            return reading == null ? null : new MeterReadingEvent(node, reading);
        }

        // scaleType is the wire-format selector, retained for existing callers.
        public static ZWaveMessage Get(ZWaveNode node, byte scaleType)
        {
            return node.SendDataRequest(new byte[] { 
                (byte)CommandClass.Meter, 
                (byte)Command.MeterGet,
                scaleType
            });
        }

        public static ZWaveMessage GetReading(ZWaveNode node, int scale, MeterRateType rate = MeterRateType.Unspecified)
        {
            if (scale < 0 || scale > 262) throw new ArgumentOutOfRangeException(nameof(scale));
            if ((uint)rate > 2) throw new ArgumentOutOfRangeException(nameof(rate));
            int version = node.GetCommandClass(CommandClass.Meter)?.Version ?? 0;
            if (version == 1)
            {
                if (scale != 0 || rate != MeterRateType.Unspecified)
                    throw new NotSupportedException("Meter V1 does not support selecting a scale or rate.");
                return node.SendDataRequest(new byte[] { (byte)CommandClass.Meter, (byte)Command.MeterGet });
            }
            if ((version == 2 && scale > 3) || (version == 3 && scale > 7) ||
                (version > 0 && version < 4 && rate != MeterRateType.Unspecified))
                throw new NotSupportedException("Scale or rate unavailable for this Meter version.");

            byte selector = (byte)(((int)rate << 6) | (Math.Min(scale, 7) << 3));
            if (scale < 7 || version == 3) return Get(node, selector);
            return node.SendDataRequest(new byte[] { (byte)CommandClass.Meter, (byte)Command.MeterGet,
                selector, (byte)(scale - 7) });
        }

        public static ZWaveMessage GetSupported(ZWaveNode node)
        {
            return node.SendDataRequest(new byte[] { 
                (byte)CommandClass.Meter, 
                (byte)Command.MeterSupportedGet
            });
        }

        public static ZWaveMessage Reset(ZWaveNode node)
        {
            return node.SendDataRequest(new byte[] { 
                (byte)CommandClass.Meter, 
                (byte)Command.MeterReset
            });
        }
    }
}

