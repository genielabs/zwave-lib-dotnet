using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ZWaveLib.CommandClasses;
using ZWaveLib.Values;

namespace ZWaveLib.Tests;

public class ColorSwitchTests
{
    private readonly ZWaveNode node = new();

    private NodeEvent? Read(string hex)
    {
        var fixture = Convert.FromHexString(hex);
        return CommandClassFactory.GetCommandClass(fixture[0]).GetEvent(node, fixture);
    }

    [TestCase("33021F", new[] { ColorComponent.WarmWhite, ColorComponent.ColdWhite,
        ColorComponent.Red, ColorComponent.Green, ColorComponent.Blue })]
    [TestCase("3302E0FF", new[] { ColorComponent.Amber, ColorComponent.Cyan,
        ColorComponent.Purple, ColorComponent.IndexedColor })]
    [TestCase("33020100", new[] { ColorComponent.WarmWhite })]
    [TestCase("330200", new ColorComponent[0])]
    public void SupportedReportDecodesTheComponentMask(string hex, ColorComponent[] expected)
    {
        var evt = Read(hex)!;
        Assert.That(evt.Parameter, Is.EqualTo(EventParameter.ColorSwitchSupportedReport));
        Assert.That(((ColorSwitchSupportedReport)evt.Value).Components, Is.EqualTo(expected));
    }

    [TestCase("33040000", ColorComponent.WarmWhite, 0)]
    [TestCase("330401FE", ColorComponent.ColdWhite, 254)]
    [TestCase("330402FF", ColorComponent.Red, 255)]
    public void ClassicReportCarriesTheCurrentChannelValue(string hex, ColorComponent component, int current)
    {
        var evt = Read(hex)!;
        Assert.That(evt.Parameter, Is.EqualTo(EventParameter.ColorSwitchReport));
        var report = (ColorSwitchReport)evt.Value;
        Assert.That(report.Component, Is.EqualTo(component));
        Assert.That(report.CurrentValue, Is.EqualTo(current));
        Assert.That(report.TargetValue, Is.Null);
        Assert.That(report.RemainingDuration, Is.Null);
    }

    [TestCase("33040351FF00", 0)]
    [TestCase("33040351FF05", 5)]
    [TestCase("33040351FF7F", 127)]
    [TestCase("33040351FF80", 60)]
    [TestCase("33040351FFFD", 126 * 60)]
    [TestCase("33040351FFFE", null)]
    [TestCase("33040351FFFF", null)]
    public void VersionThreeReportCarriesTargetAndRemainingDuration(string hex, int? seconds)
    {
        var report = (ColorSwitchReport)Read(hex)!.Value;
        Assert.That(report.Component, Is.EqualTo(ColorComponent.Green));
        Assert.That(report.CurrentValue, Is.EqualTo(81));
        Assert.That(report.TargetValue, Is.EqualTo(255));
        Assert.That(report.RemainingDuration, Is.EqualTo(seconds.HasValue ? TimeSpan.FromSeconds(seconds.Value) : (TimeSpan?)null));
    }

    [TestCase("33")]
    [TestCase("3302")]
    [TestCase("3304")]
    [TestCase("330401")]
    [TestCase("3304024050")]
    [TestCase("330409FF")]
    [TestCase("33050102FF")]
    public void TruncatedOrUnrelatedFramesDoNotPublishColorReports(string hex)
    {
        Assert.That(Read(hex), Is.Null);
    }

    [TestCase("600D020033021F", EventParameter.ColorSwitchSupportedReport)]
    [TestCase("600D0200330404FEFF80", EventParameter.ColorSwitchReport)]
    [TestCase("600602330404FEFF80", EventParameter.ColorSwitchReport)]
    public void EncapsulatedReportsRetainTheirEndpoint(string hex, EventParameter parameter)
    {
        var evt = Read(hex)!;
        Assert.That(evt.Instance, Is.EqualTo(2));
        Assert.That(evt.Parameter, Is.EqualTo(parameter));
        if (evt.Value is ColorSwitchReport report)
        {
            Assert.That(report.Component, Is.EqualTo(ColorComponent.Blue));
            Assert.That(report.CurrentValue, Is.EqualTo(254));
            Assert.That(report.TargetValue, Is.EqualTo(255));
            Assert.That(report.RemainingDuration, Is.EqualTo(TimeSpan.FromMinutes(1)));
        }
    }

    [TestCase(-1, "33050302FF031804FE")]
    [TestCase(1, "33050302FF031804FE")]
    [TestCase(2, "33050302FF031804FEFF")]
    [TestCase(3, "33050302FF031804FEFF")]
    public void RootCommandsUseTheKnownColorSwitchVersion(int version, string expectedSet)
    {
        using var controller = new ZWaveController();
        var light = new ZWaveNode(controller, 4);
        light.CommandClasses.Add(new NodeCommandClass(0x33, version));
        var rgb = new Dictionary<ColorComponent, byte>
        {
            [ColorComponent.Red] = 255,
            [ColorComponent.Green] = 24,
            [ColorComponent.Blue] = 254
        };
        Assert.That(PayloadHex(ColorSwitch.GetSupportedComponents(light)), Is.EqualTo("3301"));
        Assert.That(PayloadHex(ColorSwitch.Get(light, ColorComponent.WarmWhite)), Is.EqualTo("330300"));
        Assert.That(PayloadHex(ColorSwitch.Set(light, rgb)), Is.EqualTo(expectedSet));
    }

    [TestCase(2, 0, "330502007F01FF00")]
    [TestCase(3, 5, "330502007F01FF05")]
    [TestCase(3, 254, "330502007F01FFFE")]
    public void SetEncodesAnExplicitDurationAndSupportsWhiteChannels(int version, byte duration, string expected)
    {
        using var controller = new ZWaveController();
        var light = new ZWaveNode(controller, 4);
        light.CommandClasses.Add(new NodeCommandClass(0x33, version));
        var white = new Dictionary<ColorComponent, byte> { [ColorComponent.WarmWhite] = 127, [ColorComponent.ColdWhite] = 255 };
        Assert.That(PayloadHex(ColorSwitch.Set(light, white, duration)), Is.EqualTo(expected));
    }

    [Test]
    public void EndpointCommandsUseMultiChannelAndTheEndpointVersion()
    {
        using var controller = new ZWaveController();
        var light = new ZWaveNode(controller, 4);
        light.CommandClasses.Add(new NodeCommandClass(0x33, 3));
        var blue = new Dictionary<ColorComponent, byte> { [ColorComponent.Blue] = 152 };

        Assert.That(PayloadHex(ColorSwitch.GetSupportedComponents(light, 2)), Is.EqualTo("600D00023301"));
        Assert.That(PayloadHex(ColorSwitch.Get(light, ColorComponent.Blue, 2)), Is.EqualTo("600D0002330304"));
        Assert.That(PayloadHex(ColorSwitch.Set(light, blue, endpoint: 2)), Is.EqualTo("600D00023305010498"));
        Assert.That(PayloadHex(ColorSwitch.Set(light, blue, 0x80, 2, commandClassVersion: 3)),
            Is.EqualTo("600D0002330501049880"));
    }

    [TestCase(0x33)]
    [TestCase(0x60)]
    public void EndpointUsesTheExistingSecurityQueueWhenEitherClassIsSecured(byte securedClass)
    {
        using var controller = new ZWaveController();
        var light = new ZWaveNode(controller, 4) { SecuredNodeInformationFrame = new[] { securedClass } };
        Assert.That(ColorSwitch.Get(light, ColorComponent.Red, 2), Is.Null);
        Assert.That(Security.GetSecurityData(light).SecurePayload.Single().message,
            Is.EqualTo(Convert.FromHexString("600D0002330302")));
    }

    [Test]
    public void InvalidCommandsFailBeforeSending()
    {
        var light = new ZWaveNode();
        light.CommandClasses.Add(new NodeCommandClass(0x33, 1));
        var red = new Dictionary<ColorComponent, byte> { [ColorComponent.Red] = 123 };
        Assert.Throws<NotSupportedException>(() => ColorSwitch.Set(light, red, duration: 0));
        Assert.Throws<ArgumentNullException>(() => ColorSwitch.Set(light, null!));
        Assert.Throws<ArgumentException>(() => ColorSwitch.Set(light, new Dictionary<ColorComponent, byte>()));
        Assert.Throws<ArgumentOutOfRangeException>(() => ColorSwitch.Get(light, (ColorComponent)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => ColorSwitch.Set(light, new Dictionary<ColorComponent, byte> { [(ColorComponent)9] = 1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => ColorSwitch.GetSupportedComponents(light, 128));
    }

    private static string PayloadHex(ZWaveMessage message) =>
        Convert.ToHexString(message.RawData.AsSpan(6, message.RawData[5]));
}
