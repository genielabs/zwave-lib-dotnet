using System;
using System.Linq;
using NUnit.Framework;
using ZWaveLib.CommandClasses;
using ZWaveLib.Values;

namespace ZWaveLib.Tests;

public class SensorMultilevelTests
{
    private readonly ZWaveNode node = new();
    private NodeEvent Read(string hex) => new SensorMultilevel().GetEvent(node, Convert.FromHexString(hex));

    [Test]
    public void TypesAreOneBasedAndIncludeTypesUnknownToTheLibrary()
    {
        var evt = Read("310281010020");
        Assert.That(evt.Parameter, Is.EqualTo(EventParameter.SensorMultilevelSupportedTypes));
        Assert.That(((SensorMultilevelSupportedTypes)evt.Value).Types, Is.EqualTo(new byte[] { 1, 8, 9, 30 }));
        Assert.That(((SensorMultilevelSupportedTypes)Read("310200").Value).Types, Is.Empty);
    }

    [TestCase("31061EFA", new byte[] { 1, 3 })]
    [TestCase("31061E01", new byte[] { 0 })]
    [TestCase("31061EF0", new byte[] {})]
    public void ScaleMaskBelongsToItsSensorType(string hex, byte[] expected)
    {
        var evt = Read(hex);
        Assert.That(evt.Parameter, Is.EqualTo(EventParameter.SensorMultilevelSupportedScales));
        var report = (SensorMultilevelSupportedScales)evt.Value;
        Assert.That(report.SensorType, Is.EqualTo(30));
        Assert.That(report.Scales, Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("31")]
    [TestCase("3102")]
    [TestCase("3106")]
    [TestCase("310601")]
    [TestCase("31060001")]
    [TestCase("320201")]
    [TestCase("310501")]
    [TestCase("3105012200")]
    [TestCase("31050100")]
    public void InvalidFramesAreIgnored(string hex) => Assert.That(Read(hex), Is.Null);

    [TestCase("3105010944", EventParameter.SensorTemperature, 20d)]
    [TestCase("31050122FFCE", EventParameter.SensorTemperature, -5d)]
    [TestCase("3105040107", EventParameter.MeterPower, 7d)]
    [TestCase("3105046400000000", EventParameter.MeterPower, 0d)]
    [TestCase("3105046400000550", EventParameter.MeterPower, 1.36d)]
    [TestCase("31051E0107", EventParameter.SensorGeneric, 7d)]
    public void MigMeasurementEventsRetainTheirParameterAndDoubleValue(string hex, EventParameter parameter, double value)
    {
        var evt = Read(hex);
        Assert.That(evt.Parameter, Is.EqualTo(parameter));
        Assert.That((double)evt.Value, Is.EqualTo(value));
    }

    [TestCase("600D0200310201", EventParameter.SensorMultilevelSupportedTypes)]
    [TestCase("600D020031060103", EventParameter.SensorMultilevelSupportedScales)]
    public void EndpointCapabilitiesAreNotPublishedAsMeasurements(string hex, EventParameter parameter)
    {
        var evt = new MultiInstance().GetEvent(node, Convert.FromHexString(hex));
        Assert.That(evt.Instance, Is.EqualTo(2));
        Assert.That(evt.Parameter, Is.EqualTo(parameter));
        Assert.That(evt.NestedEvent, Is.Null);
        var measurement = new MultiInstance().GetEvent(node, Convert.FromHexString("600D02003105010114"));
        Assert.That(measurement.NestedEvent.Parameter, Is.EqualTo(EventParameter.MultiinstanceSensorMultilevel));
        Assert.That((double)measurement.NestedEvent.Value, Is.EqualTo(20d));
    }

    [Test]
    public void GetCommandsUseTheCorrectVersionAndWireFormat()
    {
        using var controller = new ZWaveController();
        var sensor = new ZWaveNode(controller, 3);
        var cc = new NodeCommandClass(0x31, 5);
        sensor.CommandClasses.Add(cc);
        static byte[] Payload(ZWaveMessage msg) => msg.RawData.Skip(6).Take(msg.RawData[5]).ToArray();
        Assert.That(Payload(SensorMultilevel.GetSupportedTypes(sensor)), Is.EqualTo(new byte[] { 0x31, 1 }));
        Assert.That(Payload(SensorMultilevel.GetSupportedScales(sensor, 30)), Is.EqualTo(new byte[] { 0x31, 3, 30 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => SensorMultilevel.GetSupportedScales(sensor, 0));
        Assert.That(Payload(SensorMultilevel.Get(sensor, ZWaveSensorParameter.Temperature, 1)),
            Is.EqualTo(new byte[] { 0x31, 4, 1, 8 }));
        cc.Version = 4;
        Assert.Throws<NotSupportedException>(() => SensorMultilevel.GetSupportedTypes(sensor));
        Assert.Throws<NotSupportedException>(() => SensorMultilevel.GetSupportedScales(sensor, 1));
        Assert.That(Payload(SensorMultilevel.Get(sensor)), Is.EqualTo(new byte[] { 0x31, 4 }));
    }
}
