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
    public class SensorMultilevel : ICommandClass
    {
        public CommandClass GetClassId()
        {
            return CommandClass.SensorMultilevel;
        }

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 2 || message[0] != (byte)GetClassId()) return null;
            byte cmdType = message[1];
            if (cmdType == (byte)Command.SensorMultilevelSupportedSensorReport)
            {
                var types = SensorMultilevelSupportedTypes.Parse(message);
                return types == null ? null : new NodeEvent(node, EventParameter.SensorMultilevelSupportedTypes, types, 0);
            }
            if (cmdType == (byte)Command.SensorMultilevelSupportedScaleReport)
            {
                var scales = SensorMultilevelSupportedScales.Parse(message);
                return scales == null ? null : new NodeEvent(node, EventParameter.SensorMultilevelSupportedScales, scales, 0);
            }
            if (cmdType == (byte)Command.SensorMultilevelReport)
            {
                if (message.Length < 4) return null;
                int size = message[3] & 7;
                if ((size != 1 && size != 2 && size != 4) || message.Length < 4 + size) return null;
                var sensor = SensorValue.Parse(message);
                return new NodeEvent(node, sensor.EventType, sensor.Value, 0);
            }
            return null;
        }

        public static ZWaveMessage GetSupportedTypes(ZWaveNode node)
        {
            RequireCapabilityCommands(node);
            return node.SendDataRequest(new[] { (byte)CommandClass.SensorMultilevel,
                (byte)Command.SensorMultilevelSupportedGetSensor });
        }

        public static ZWaveMessage GetSupportedScales(ZWaveNode node, byte sensorType)
        {
            if (sensorType == 0) throw new ArgumentOutOfRangeException(nameof(sensorType));
            RequireCapabilityCommands(node);
            return node.SendDataRequest(new[] { (byte)CommandClass.SensorMultilevel,
                (byte)Command.SensorMultilevelSupportedGetScale, sensorType });
        }

        private static void RequireCapabilityCommands(ZWaveNode node)
        {
            int version = node.GetCommandClass(CommandClass.SensorMultilevel)?.Version ?? 0;
            if (version > 0 && version < 5)
                throw new NotSupportedException("Sensor Multilevel capability queries require version 5 or later.");
        }

        public static ZWaveMessage Get(ZWaveNode node)
        {
            return node.SendDataRequest(new[] { 
                (byte)CommandClass.SensorMultilevel, 
                (byte)Command.SensorMultilevelGet 
            });
        }

        public static ZWaveMessage Get(ZWaveNode node, ZWaveSensorParameter sensorType, byte scale = 0x00)
        {
            return node.SendDataRequest(new[] {
                (byte)CommandClass.SensorMultilevel,
                (byte)Command.SensorMultilevelGet,
                (byte)sensorType,
                (byte)(scale << 3)
            });
        }
    }
}
