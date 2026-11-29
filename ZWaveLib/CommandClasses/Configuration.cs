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
using System.Collections.Generic;
using System.Threading;
using ZWaveLib.Values;

namespace ZWaveLib.CommandClasses
{
    public class Configuration : ICommandClass
    {
        public CommandClass GetClassId()
        {
            return CommandClass.Configuration;
        }

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 2 || message[0] != (byte)GetClassId()) return null;
            if (message[1] == (byte)Command.ConfigurationPropertiesReport)
                return ReadProperties(node, message);
            if (message[1] != (byte)Command.ConfigurationReport || message.Length < 4) return null;

            byte parameter = message[2];
            int size = message[3] & 7;
            if (!IsValueSize(size) || message.Length < 4 + size) return null;
            uint value = ReadUnsigned(message, 4, size);
            lock (node.Data)
                GetConfigParamsData(node)[parameter] = size;
            return new NodeEvent(node, EventParameter.Configuration, value, parameter);
        }

        private static bool IsValueSize(int size) => size == 1 || size == 2 || size == 4;

        private static uint ReadUnsigned(byte[] message, int offset, int size)
        {
            uint value = 0;
            for (int i = 0; i < size; i++) value = (value << 8) | message[offset + i];
            return value;
        }

        private static long ReadValue(byte[] message, int offset, int size, ConfigurationValueFormat format)
        {
            long value = ReadUnsigned(message, offset, size);
            if (format == ConfigurationValueFormat.SignedInteger && (message[offset] & 0x80) != 0)
                value -= 1L << (8 * size);
            return value;
        }

        private static NodeEvent ReadProperties(ZWaveNode node, byte[] message)
        {
            if (message.Length < 7) return null;
            int size = message[4] & 7;
            int formatCode = (message[4] >> 3) & 7;
            if ((size != 0 && !IsValueSize(size)) || formatCode > 3) return null;
            int nextOffset = 5 + 3 * size;
            if (message.Length < nextOffset + 2) return null;
            int version = node.GetCommandClass(CommandClass.Configuration)?.Version ?? 0;
            bool hasFlags = message.Length > nextOffset + 2;
            if (version >= 4 && !hasFlags) return null;

            var report = new ConfigurationPropertiesReport
            {
                Parameter = (ushort)ReadUnsigned(message, 2, 2),
                Size = size,
                Format = (ConfigurationValueFormat)formatCode,
                NextParameter = (ushort)ReadUnsigned(message, nextOffset, 2)
            };
            if (size != 0)
            {
                report.Minimum = report.Format == ConfigurationValueFormat.BitField ? 0 : ReadValue(message, 5, size, report.Format);
                report.Maximum = ReadValue(message, 5 + size, size, report.Format);
                report.DefaultValue = ReadValue(message, 5 + 2 * size, size, report.Format);
            }
            if (hasFlags && (version <= 0 || version >= 4))
            {
                report.AltersCapabilities = (message[4] & 0x80) != 0;
                report.IsReadOnly = (message[4] & 0x40) != 0;
                report.IsAdvanced = (message[nextOffset + 2] & 1) != 0;
                report.NoBulkSupport = (message[nextOffset + 2] & 2) != 0;
            }
            return new NodeEvent(node, EventParameter.ConfigurationPropertiesReport, report, 0);
        }

        public static ZWaveMessage GetProperties(ZWaveNode node, ushort parameter)
        {
            int version = node.GetCommandClass(CommandClass.Configuration)?.Version ?? 0;
            if (version > 0 && version < 3)
                throw new NotSupportedException("Configuration Properties Get requires version 3 or later.");
            return node.SendDataRequest(new byte[] { (byte)CommandClass.Configuration,
                (byte)Command.ConfigurationPropertiesGet, (byte)(parameter >> 8), (byte)parameter });
        }

        public static ZWaveMessage Set(ZWaveNode node, byte parameter, Int32 paramValue)
        {
            if (!TryGetSize(node, parameter, out int valueLength))
            {
                Get(node, parameter);
                int retries = 0;
                // TODO: check if this can be removed by using the .Wait method 
                // TODO: in the "Get(node, parameter)" instruction above
                while (!TryGetSize(node, parameter, out valueLength) && retries++ <= 5)
                {
                    Thread.Sleep(1000);
                }
                if (valueLength == 0) valueLength = 1;
            }
            //
            byte[] value32 = BitConverter.GetBytes(paramValue);
            Array.Reverse(value32);
            //
            byte[] msg = new byte[4 + valueLength];
            msg[0] = (byte)CommandClass.Configuration;
            msg[1] = (byte)Command.ConfigurationSet;
            msg[2] = parameter;
            msg[3] = (byte)valueLength;
            switch (valueLength)
            {
            case 1:
                Array.Copy(value32, 3, msg, 4, 1);
                break;
            case 2:
                Array.Copy(value32, 2, msg, 4, 2);
                break;
            case 4:
                Array.Copy(value32, 0, msg, 4, 4);
                break;
            }
            return node.SendDataRequest(msg);
        }

        public static ZWaveMessage Get(ZWaveNode node, byte parameter)
        {
            return node.SendDataRequest(new byte[] { 
                (byte)CommandClass.Configuration, 
                (byte)Command.ConfigurationGet,
                parameter
            });
        }

        private static bool TryGetSize(ZWaveNode node, byte parameter, out int size)
        {
            lock (node.Data)
                return GetConfigParamsData(node).TryGetValue(parameter, out size);
        }

        private static Dictionary<byte, int> GetConfigParamsData(ZWaveNode node)
        {
            return (Dictionary<byte, int>)node.GetData("ConfigParamsLength", new Dictionary<byte, int>()).Value;
        }

    }
}

