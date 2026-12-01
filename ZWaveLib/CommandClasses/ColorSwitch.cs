using System;
using System.Collections.Generic;
using ZWaveLib.Values;

namespace ZWaveLib.CommandClasses
{
    public class ColorSwitch : ICommandClass
    {
        private const byte ClassId = (byte)CommandClass.ColorSwitch;

        public CommandClass GetClassId() => CommandClass.ColorSwitch;

        public NodeEvent GetEvent(ZWaveNode node, byte[] message)
        {
            if (message == null || message.Length < 2 || message[0] != ClassId)
                return null;

            switch ((Command)message[1])
            {
                case Command.ColorSwitchSupportedReport:
                    if (message.Length < 3) return null;
                    var components = new List<ColorComponent>();
                    int maxComponent = Math.Min((message.Length - 2) * 8 - 1, (int)ColorComponent.IndexedColor);
                    for (int id = 0; id <= maxComponent; id++)
                    {
                        if ((message[2 + id / 8] & (1 << (id % 8))) != 0)
                            components.Add((ColorComponent)id);
                    }
                    return new NodeEvent(node, EventParameter.ColorSwitchSupportedReport,
                        new ColorSwitchSupportedReport(components), 0);

                case Command.ColorSwitchReport:
                    if (message.Length < 4 || message.Length == 5 || message[2] > (byte)ColorComponent.IndexedColor)
                        return null;

                    // Version 3 appends target and remaining duration. Color values themselves
                    // span the full byte range, including 0xFE and 0xFF.
                    byte? target = null;
                    TimeSpan? remaining = null;
                    if (message.Length >= 6)
                    {
                        target = message[4];
                        remaining = Utility.DecodeActuatorReportDuration(message[5]);
                    }
                    return new NodeEvent(node, EventParameter.ColorSwitchReport,
                        new ColorSwitchReport((ColorComponent)message[2], message[3], target, remaining), 0);

                default:
                    return null;
            }
        }

        public static ZWaveMessage GetSupportedComponents(ZWaveNode node, byte endpoint = 0)
        {
            return Send(node, new[] { ClassId, (byte)Command.ColorSwitchSupportedGet }, endpoint);
        }

        public static ZWaveMessage Get(ZWaveNode node, ColorComponent component, byte endpoint = 0)
        {
            ValidateComponent(component);
            return Send(node, new[] { ClassId, (byte)Command.ColorSwitchGet, (byte)component }, endpoint);
        }

        /// <summary>
        /// Sets the supplied channel intensities in one command. A null duration selects the device default.
        /// Duration uses the Z-Wave Set encoding: 0–127 seconds, 0x80–0xFE for 1–127 minutes, or 0xFF for default.
        /// </summary>
        /// <remarks>
        /// The root command uses the version known for the node. Supply the discovered command class
        /// version for a non-root endpoint to enable duration. An unknown version uses the version 1 format.
        /// </remarks>
        public static ZWaveMessage Set(ZWaveNode node, IReadOnlyDictionary<ColorComponent, byte> components,
            byte? duration = null, byte endpoint = 0, byte? commandClassVersion = null)
        {
            if (components == null) throw new ArgumentNullException(nameof(components));
            if (components.Count == 0 || components.Count > 31)
                throw new ArgumentException("Specify between 1 and 31 color components.", nameof(components));

            int version = commandClassVersion.HasValue ? commandClassVersion.Value
                : endpoint == 0 ? (node.GetCommandClass(CommandClass.ColorSwitch)?.Version ?? 0) : 0;
            bool includeDuration = version >= 2;
            if (!includeDuration && duration.HasValue)
                throw new NotSupportedException("Color Switch Set duration requires version 2 or later.");

            var request = new byte[3 + components.Count * 2 + (includeDuration ? 1 : 0)];
            request[0] = ClassId;
            request[1] = (byte)Command.ColorSwitchSet;
            request[2] = (byte)components.Count;
            int index = 3;
            foreach (var component in components)
            {
                ValidateComponent(component.Key);
                request[index++] = (byte)component.Key;
                request[index++] = component.Value;
            }
            if (includeDuration) request[index] = duration ?? 0xFF;
            return Send(node, request, endpoint);
        }

        private static void ValidateComponent(ColorComponent component)
        {
            if ((byte)component > (byte)ColorComponent.IndexedColor)
                throw new ArgumentOutOfRangeException(nameof(component));
        }

        private static ZWaveMessage Send(ZWaveNode node, byte[] request, byte endpoint)
        {
            if (endpoint > 0x7F) throw new ArgumentOutOfRangeException(nameof(endpoint));
            if (endpoint == 0) return node.SendDataRequest(request);

            var wrapped = new byte[4 + request.Length];
            wrapped[0] = (byte)CommandClass.MultiInstance;
            wrapped[1] = (byte)Command.MultiChannelEncapsulated;
            wrapped[2] = 0; // Source: root endpoint of the controller.
            wrapped[3] = endpoint;
            Array.Copy(request, 0, wrapped, 4, request.Length);
            return node.SendDataRequest(wrapped, CommandClass.ColorSwitch);
        }
    }
}
