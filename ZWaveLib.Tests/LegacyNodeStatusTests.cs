using System;
using NUnit.Framework;
using ZWaveLib.CommandClasses;
using ZWaveLib.Values;

namespace ZWaveLib.Tests;

public class LegacyNodeStatusTests
{
    private readonly ZWaveNode node = new ZWaveNode();
    private NodeEvent Read(params byte[] frame) =>
        CommandClassFactory.GetCommandClass(frame[0]).GetEvent(node, frame);

    [Test]
    public void HailAndDeviceResetAreSeparateNotifications()
    {
        Assert.That(Read(0x82, 1).Parameter, Is.EqualTo(EventParameter.Hail));
        Assert.That(Read(0x5a, 1).Parameter, Is.EqualTo(EventParameter.DeviceResetLocally));
        Assert.That(Read(0x5a), Is.Null);
        Assert.That(Read(0x82, 2), Is.Null);
    }

    [Test]
    public void HailRefreshUsesSupportedClassesOnly()
    {
        node.NodeInformationFrame = new byte[] { 4, 0x26, 1, 0xf1, 0x26, 0x25, 0xef, 0x26 };
        Assert.That(Hail.RefreshClass(node), Is.EqualTo(CommandClass.SwitchBinary));
        node.SecuredNodeInformationFrame = new byte[] { 0x26 };
        Assert.That(Hail.RefreshClass(node), Is.EqualTo(CommandClass.SwitchMultilevel));
        node.NodeInformationFrame = new byte[] { 4, 0x26, 1, 0xef, 0x26 };
        node.SecuredNodeInformationFrame = new byte[] { 0xef, 0x25 };
        Assert.That(Hail.RefreshClass(node), Is.EqualTo(CommandClass.Basic));
    }

    [Test]
    public void PowerlevelGetAndReportUseRfAttenuation()
    {
        using var controller = new ZWaveController();
        var request = Powerlevel.Get(new ZWaveNode(controller, 2));
        Assert.That(BitConverter.ToString(request.RawData, 6, request.RawData[5]), Is.EqualTo("73-02"));
        var report = (PowerlevelReport)Read(0x73, 3, 3, 29).Value;
        Assert.That(report.AttenuationDb, Is.EqualTo(3));
        Assert.That(report.RemainingSeconds, Is.EqualTo(29));
        Assert.That(((PowerlevelReport)Read(0x73, 3, 0, 255).Value).RemainingSeconds, Is.Zero);
        Assert.That(Read(0x73, 3, 10, 1), Is.Null);
        Assert.That(Read(0x73, 3, 1), Is.Null);
    }

    [Test]
    public void Crc16VerifiesEnvelopeBeforeDeliveringTheLevelReport()
    {
        byte[] frame = { 0x56, 1, 0x26, 3, 55, 0x78, 0x4c };
        var report = Read(frame);
        Assert.That(report.Parameter, Is.EqualTo(EventParameter.SwitchMultilevel));
        Assert.That(report.Value, Is.EqualTo(55));
        frame[4]++;
        Assert.That(Read(frame), Is.Null);
        var handler = new Crc16Encapsulated();
        Assert.That(handler.GetEvent(node, null), Is.Null);
        for (int length = 0; length < 6; length++)
            Assert.That(handler.GetEvent(node, frame[..length]), Is.Null);
    }
}
