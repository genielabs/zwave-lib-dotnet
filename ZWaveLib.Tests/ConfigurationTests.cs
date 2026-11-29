using System;
using System.Linq;
using NUnit.Framework;
using ZWaveLib.CommandClasses;
using ZWaveLib.Values;

namespace ZWaveLib.Tests;

[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class ConfigurationTests
{
    private readonly ZWaveNode node = new();
    private NodeEvent Read(string hex) => new Configuration().GetEvent(node, Convert.FromHexString(hex));

    [TestCase("700628F1FF", 40, 255u)]
    [TestCase("70062AE28001", 42, 32769u)]
    [TestCase("70065004FFFFFFFF", 80, uint.MaxValue)]
    [TestCase("7006280101", 40, 1u)]
    [TestCase("70062A02003C", 42, 60u)]
    [TestCase("7006500102000000", 80, 2u)]
    public void ClassicReportPreservesMigEvent(string frame, int number, uint value)
    {
        var evt = Read(frame);
        Assert.That(evt.Parameter, Is.EqualTo(EventParameter.Configuration));
        Assert.That(evt.Instance, Is.EqualTo(number));
        Assert.That((uint)evt.Value, Is.EqualTo(value));
    }

    [TestCase("")]
    [TestCase("70")]
    [TestCase("7106280101")]
    [TestCase("700628")]
    [TestCase("70062800")]
    [TestCase("70062803445566")]
    [TestCase("700628040102")]
    public void MalformedReportLeavesCachedSizeIntact(string hex)
    {
        Assert.That(Read(hex), Is.Null);
        Assert.That(node.GetData("ConfigParamsLength"), Is.Null);
        using var controller = new ZWaveController();
        var target = new ZWaveNode(controller, 3);
        var cc = new Configuration();
        cc.GetEvent(target, Convert.FromHexString("700628020001"));
        Assert.That(cc.GetEvent(target, Convert.FromHexString(hex)), Is.Null);
        // Inspect the generated Set locally; no serial controller is connected.
        Assert.That(Payload(Configuration.Set(target, 40, 0x1234)), Is.EqualTo(Convert.FromHexString("700428021234")));
    }

    [TestCase("700F012301807FFF0456", ConfigurationValueFormat.SignedInteger, -128L, 127L, -1L)]
    [TestCase("700F01230280007FFFFFFF0456", ConfigurationValueFormat.SignedInteger, -32768L, 32767L, -1L)]
    [TestCase("700F012304800000007FFFFFFFFFFFFFFF0456", ConfigurationValueFormat.SignedInteger, -2147483648L, 2147483647L, -1L)]
    [TestCase("700F01230C00000000FFFFFFFF800000000456", ConfigurationValueFormat.UnsignedInteger, 0L, 4294967295L, 2147483648L)]
    [TestCase("700F01231100FF800456", ConfigurationValueFormat.Enumerated, 0L, 255L, 128L)]
    [TestCase("700F0123190081010456", ConfigurationValueFormat.BitField, 0L, 129L, 1L)]
    public void V3PropertiesDecodeTheDeclaredFormat(string frame, ConfigurationValueFormat format,
        long min, long max, long initial)
    {
        node.CommandClasses.Add(new NodeCommandClass(0x70, 3));
        var evt = Read(frame);
        Assert.That(evt.Parameter, Is.EqualTo(EventParameter.ConfigurationPropertiesReport));
        var report = (ConfigurationPropertiesReport)evt.Value;
        Assert.That(report.Parameter, Is.EqualTo(0x123));
        Assert.That(report.NextParameter, Is.EqualTo(0x456));
        Assert.That(report.Format, Is.EqualTo(format));
        Assert.That(report.Minimum, Is.EqualTo(min));
        Assert.That(report.Maximum, Is.EqualTo(max));
        Assert.That(report.DefaultValue, Is.EqualTo(initial));
        Assert.That(report.IsReadOnly, Is.Null);
    }

    [Test]
    public void UnassignedParameterReturnsOnlyTheNextNumber()
    {
        var report = (ConfigurationPropertiesReport)Read("700F0000000100").Value;
        Assert.That(report.Size, Is.Zero);
        Assert.That(report.NextParameter, Is.EqualTo(256));
        Assert.That(report.Minimum, Is.Null);
        Assert.That(report.Maximum, Is.Null);
        Assert.That(report.DefaultValue, Is.Null);
    }

    [Test]
    public void V4FlagsAreReadOnlyFromACompleteV4Report()
    {
        var cc = new NodeCommandClass(0x70, 4);
        node.CommandClasses.Add(cc);
        const string frame = "700F000AC1007F01000003";
        var report = (ConfigurationPropertiesReport)Read(frame).Value;
        Assert.That(report.NextParameter, Is.Zero);
        Assert.That(report.IsReadOnly, Is.True);
        Assert.That(report.AltersCapabilities, Is.True);
        Assert.That(report.IsAdvanced, Is.True);
        Assert.That(report.NoBulkSupport, Is.True);
        Assert.That(Read(frame[..^2]), Is.Null);
        cc.Version = 3;
        Assert.That(((ConfigurationPropertiesReport)Read(frame).Value).IsReadOnly, Is.Null);
    }

    [TestCase("700F00000001")]
    [TestCase("700F0001030000000000000000000000")]
    [TestCase("700F0001040000000000")]
    [TestCase("700F0001210003010000")]
    public void InvalidPropertiesAreIgnored(string frame) => Assert.That(Read(frame), Is.Null);

    private static byte[] Payload(ZWaveMessage msg) => msg.RawData.Skip(6).Take(msg.RawData[5]).ToArray();

    [Test]
    public void PropertiesGetUses16BitNumbersAndRequiresV3()
    {
        using var controller = new ZWaveController();
        var target = new ZWaveNode(controller, 2);
        var cc = new NodeCommandClass(0x70, 3);
        target.CommandClasses.Add(cc);
        Assert.That(Payload(Configuration.GetProperties(target, 0)), Is.EqualTo(Convert.FromHexString("700E0000")));
        Assert.That(Payload(Configuration.GetProperties(target, 0x1234)), Is.EqualTo(Convert.FromHexString("700E1234")));
        cc.Version = 2;
        Assert.Throws<NotSupportedException>(() => Configuration.GetProperties(target, 40));
        Assert.That(Payload(Configuration.Get(target, 40)), Is.EqualTo(Convert.FromHexString("700528")));
    }
}
