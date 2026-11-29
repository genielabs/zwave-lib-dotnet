using System;
using System.Linq;
using NUnit.Framework;
using ZWaveLib.CommandClasses;
using ZWaveLib.Values;

namespace ZWaveLib.Tests;

public class MeterReadingTests
{
    private static NodeEvent Read(int version, params byte[] report)
    {
        var node = new ZWaveNode();
        node.CommandClasses.Add(new NodeCommandClass(0x32, version));
        return new Meter().GetEvent(node, report);
    }

    [TestCase(0x21, 0x11, 2, EventParameter.MeterWatt)]
    [TestCase(0xa1, 0x01, 4, EventParameter.MeterAcVolt)]
    [TestCase(0xa1, 0x09, 5, EventParameter.MeterAcCurrent)]
    [TestCase(0xa1, 0x11, 6, EventParameter.MeterPower)]
    public void ThirdScaleBitSelectsTheCorrectQuantity(int properties, int format, int scale, EventParameter parameter)
    {
        var report = (MeterReadingEvent)Read(4, 0x32, 2, (byte)properties, (byte)format, 42);
        Assert.That(report.Parameter, Is.EqualTo(parameter));
        Assert.That(report.Value, Is.EqualTo(42d));
        Assert.That(report.Reading.Scale, Is.EqualTo(scale));
        Assert.That(report.Reading.RateType, Is.EqualTo(MeterRateType.Import));
    }

    [Test]
    public void ExtendedScaleFollowsDeltaAndPreviousSignedValue()
    {
        var report = (MeterReadingEvent)Read(4, 0x32, 2, 0xc1, 0x3a, 0xff, 0x85, 0, 5, 0, 90, 1);
        Assert.That(report.Reading.Parameter, Is.EqualTo(ZWaveEnergyScaleType.ReactiveEnergy));
        Assert.That(report.Reading.Value, Is.EqualTo(-12.3));
        Assert.That(report.Reading.RateType, Is.EqualTo(MeterRateType.Export));
        Assert.That(report.Parameter, Is.EqualTo(EventParameter.MeterReading));
        Assert.That(((MeterReadingEvent)Read(4, 0x32, 2, 0xa1, 0x19, 1, 0, 0, 0)).Reading.Scale, Is.EqualTo(7));
        Assert.That(Read(4, 0x32, 2, 0xa1, 0x19, 1, 0, 0), Is.Null);
        Assert.That(Read(4, 0x32, 2, 0xa1, 0x1a, 0, 1, 0, 5, 0), Is.Null);
    }

    [TestCase("32022124000004a8000000000000", 0, 119.2, MeterRateType.Import)]
    [TestCase("3202412400000000000000000000", 0, 0, MeterRateType.Export)]
    [TestCase("3202a1240000099b000000000000", 4, 245.9, MeterRateType.Import)]
    [TestCase("3202a13c0000020f00000000000000", 7, 52.7, MeterRateType.Import)]
    [TestCase("320221640030883c000000000000", 0, 3180.604, MeterRateType.Import)]
    public void DecodesReportsCapturedFromTheController(string wire, int scale, double value, MeterRateType rate)
    {
        var evt = (MeterReadingEvent)Read(4, Convert.FromHexString(wire));
        Assert.That(evt.Reading.Scale, Is.EqualTo(scale));
        Assert.That(evt.Value, Is.EqualTo(value));
        Assert.That(evt.Reading.RateType, Is.EqualTo(rate));
    }

    [Test]
    public void ExtendedScaleAfterPaddedPreviousValueIsPreserved()
    {
        var evt = (MeterReadingEvent)Read(4, 0x32, 2, 0xa1, 0x19, 42, 0, 0, 0, 1);
        Assert.That(evt.Reading.Parameter, Is.EqualTo(ZWaveEnergyScaleType.ReactiveEnergy));
    }

    [Test]
    public void WaterAndExportDoNotPublishElectricalConsumption()
    {
        var water = (MeterReadingEvent)Read(2, 0x32, 2, 3, 0x11, 7);
        Assert.That(water.Parameter, Is.EqualTo(EventParameter.MeterReading));
        Assert.That(water.Reading.MeterType, Is.EqualTo(3));
        var export = (MeterReadingEvent)Read(4, 0x32, 2, 0x41, 1, 7);
        Assert.That(export.Parameter, Is.EqualTo(EventParameter.MeterReading));
        Assert.That(export.Reading.Parameter, Is.EqualTo(ZWaveEnergyScaleType.kWh));
    }

    [Test]
    public void LegacyVersionsIgnoreReservedBits()
    {
        var watt = (MeterReadingEvent)Read(1, 0x32, 2, 0xe1, 0x11, 7);
        Assert.That(watt.Reading.RateType, Is.EqualTo(MeterRateType.Unspecified));
        Assert.That(watt.Parameter, Is.EqualTo(EventParameter.MeterWatt));
        Assert.That(((MeterReadingEvent)Read(3, 0x32, 2, 0xa1, 0x19, 1, 0, 0)).Reading.Scale, Is.EqualTo(7));
        Assert.That(EnergyValue.Parse(new byte[] {0x32, 2, 1, 0x64, 0xff, 0xff, 0xfc, 0x18})!.Value, Is.EqualTo(-1));
    }

    [Test]
    public void GetReadingSelectsVersionScaleAndRate()
    {
        using var controller = new ZWaveController();
        var node = new ZWaveNode(controller, 2);
        var cc = new NodeCommandClass(0x32, 4);
        node.CommandClasses.Add(cc);
        static byte[] Payload(ZWaveMessage msg) => msg.RawData.Skip(6).Take(msg.RawData[5]).ToArray();
        Assert.That(Payload(Meter.GetReading(node, 7, MeterRateType.Import)), Is.EqualTo(new byte[] {0x32,1,0x78,0}));
        Assert.That(Payload(Meter.GetReading(node, 8, MeterRateType.Export)), Is.EqualTo(new byte[] {0x32,1,0xb8,1}));
        Assert.That(Payload(Meter.Get(node, 0x10)), Is.EqualTo(new byte[] {0x32,1,0x10}));
        cc.Version = 3;
        Assert.That(Payload(Meter.GetReading(node, 7)), Is.EqualTo(new byte[] {0x32,1,0x38}));
        cc.Version = 2;
        Assert.Throws<NotSupportedException>(() => Meter.GetReading(node, 4));
        cc.Version = 1;
        Assert.That(Payload(Meter.GetReading(node, 0)), Is.EqualTo(new byte[] {0x32,1}));
    }
}
