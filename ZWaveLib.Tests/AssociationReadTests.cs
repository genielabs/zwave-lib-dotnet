using System;
using System.Linq;
using NUnit.Framework;
using ZWaveLib.CommandClasses;
using ZWaveLib.Values;

namespace ZWaveLib.Tests;

public class AssociationReadTests
{
    private readonly ZWaveNode node = new ZWaveNode();
    private NodeEvent Receive(params byte[] frame) =>
        CommandClassFactory.GetCommandClass(frame[0]).GetEvent(node, frame);

    [Test]
    public void GetRequestsUseTheReadOnlyCommands()
    {
        using var controller = new ZWaveController();
        var target = new ZWaveNode(controller, 2);
        static string Payload(ZWaveMessage m) => BitConverter.ToString(m.RawData, 6, m.RawData[5]);
        Assert.That(Payload(ZWavePlusInfo.Get(target)), Is.EqualTo("5E-01"));
        Assert.That(Payload(AssociationGroupInformation.GetName(target, 3)), Is.EqualTo("59-01-03"));
        Assert.That(Payload(AssociationGroupInformation.GetInfo(target, 3)), Is.EqualTo("59-03-00-03"));
        Assert.That(Payload(AssociationGroupInformation.GetAllInfo(target)), Is.EqualTo("59-03-40-00"));
        Assert.That(Payload(AssociationGroupInformation.GetCommandList(target, 3)), Is.EqualTo("59-05-00-03"));
        Assert.That(Payload(MultiChannelAssociation.GetGroupCount(target)), Is.EqualTo("8E-05"));
        Assert.That(Payload(MultiChannelAssociation.Get(target, 3)), Is.EqualTo("8E-02-03"));
    }

    [Test]
    public void PlusInfoSupportsBothLayouts()
    {
        var v1 = (ZWavePlusInfoReport)Receive(0x5e, 2, 1, 5, 0).Value;
        Assert.That(v1.RoleType, Is.EqualTo(5));
        Assert.That(v1.UserIcon, Is.Null);
        var v2 = (ZWavePlusInfoReport)Receive(0x5e, 2, 1, 5, 0, 7, 1, 8, 2).Value;
        Assert.That(v2.InstallerIcon, Is.EqualTo(0x0701));
        Assert.That(v2.UserIcon, Is.EqualTo(0x0802));
        Assert.That(Receive(0x5e, 2, 1, 5, 0, 7), Is.Null);
    }

    [Test]
    public void GroupReportsDecodeNamesProfilesAndExtendedCommandClasses()
    {
        var name = (AssociationGroupNameReport)Receive(0x59, 2, 1, 2, 0xc3, 0xa8).Value;
        Assert.That(name.Name, Is.EqualTo("è"));
        var info = (AssociationGroupInfoReport)Receive(0x59,4,0xc2, 1,0,0,1,0,0,0, 2,0,0x20,1,0,0x12,0x34).Value;
        Assert.That(info.Groups.Length, Is.EqualTo(2));
        Assert.That(info.ListMode && info.DynamicInfo, Is.True);
        Assert.That(info.Groups[1].Profile, Is.EqualTo(0x2001));
        Assert.That(info.Groups[1].EventCode, Is.EqualTo(0x1234));
        var commands = (AssociationGroupCommandListReport)Receive(0x59,6,1,5,0x20,1,0xf1,0x23,2).Value;
        Assert.That(commands.Commands[1].CommandClassId, Is.EqualTo(0xf123));
        Assert.That(commands.Commands[1].CommandId, Is.EqualTo(2));
        Assert.That(Receive(0x59,6,1,2,0xf1,0x23), Is.Null);
        Assert.That(Receive(0x59,4,2,1,0,0,1,0,0,0), Is.Null);
        Assert.That(Receive(0x59,2,1,5,65), Is.Null);
    }

    [Test]
    public void QbinoMeterReportsLifelineToController()
    {
        var plus = (ZWavePlusInfoReport)Receive(0x5e, 2, 1, 5, 0, 0x17, 0, 0x17, 0).Value;
        Assert.That(plus.Version, Is.EqualTo(1));
        Assert.That(plus.UserIcon, Is.EqualTo(0x1700));
        var name = (AssociationGroupNameReport)Receive(0x59, 2, 1, 8, 108, 105, 102, 101, 108, 105, 110, 101).Value;
        Assert.That(name.Name, Is.EqualTo("lifeline"));
        var info = (AssociationGroupInfoReport)Receive(0x59, 4, 1, 1, 0, 0, 1, 0, 0, 0).Value;
        Assert.That(info.Groups.Single().Profile, Is.EqualTo(1));
        var commands = (AssociationGroupCommandListReport)Receive(0x59, 6, 1, 6, 0x5a, 1, 0x25, 3, 0x32, 2).Value;
        Assert.That(commands.Commands.Select(c => (c.CommandClassId << 8) | c.CommandId),
            Is.EqualTo(new[] { 0x5a01, 0x2503, 0x3202 }));
        Assert.That(Receive(0x8e, 6, 1).Value, Is.EqualTo(1));
        var group = (MultiChannelAssociationReport)Receive(0x8e, 3, 1, 1, 0, 1, 0).Value;
        Assert.That(group.Nodes, Is.EqualTo(new byte[] { 1 }));
        Assert.That(group.Endpoints, Is.Empty);
    }

    [Test]
    public void MultiChannelReportsKeepGroupsSeparateAndJoinFragments()
    {
        Assert.That(Receive(0x8e,6,3).Value, Is.EqualTo(3));
        Assert.That(Receive(0x8e,3,1,5,1,3,0,9,2), Is.Null);
        var empty = (MultiChannelAssociationReport)Receive(0x8e,3,2,3,0).Value;
        Assert.That(empty.Nodes, Is.Empty);
        var report = (MultiChannelAssociationReport)Receive(0x8e,3,1,5,0,0,4,0x85).Value;
        Assert.That(report.MaxNodes, Is.EqualTo(5));
        Assert.That(report.Nodes, Is.EqualTo(new byte[] {3}));
        Assert.That(report.Endpoints.Select(e => (e.NodeId,e.Endpoint)), Is.EqualTo(new[] {((byte)9,(byte)2),((byte)4,(byte)1),((byte)4,(byte)3)}));
        Assert.That(Receive(0x8e,3,1,5,0,0,9), Is.Null);
    }
}
