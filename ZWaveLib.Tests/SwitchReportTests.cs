using System;
using NUnit.Framework;
using ZWaveLib.CommandClasses;

namespace ZWaveLib.Tests;

public class SwitchReportTests
{
    private readonly ZWaveNode node = new();

    private NodeEvent Read(string hex)
    {
        var frame = Convert.FromHexString(hex);
        return CommandClassFactory.GetCommandClass(frame[0]).GetEvent(node, frame);
    }

    [TestCase("250300", EventParameter.SwitchBinary, 0)]
    [TestCase("2503FF", EventParameter.SwitchBinary, 255)]
    [TestCase("260300", EventParameter.SwitchMultilevel, 0)]
    [TestCase("26032A", EventParameter.SwitchMultilevel, 42)]
    [TestCase("260363", EventParameter.SwitchMultilevel, 99)]
    [TestCase("2603FF", EventParameter.SwitchMultilevel, 99)]
    public void ClassicReportsKeepMigEventAndDoubleValue(string hex, EventParameter parameter, int current)
    {
        var report = (SwitchReportEvent)Read(hex);
        Assert.That(report.Parameter, Is.EqualTo(parameter));
        Assert.That((double)report.Value, Is.EqualTo(current));
        Assert.That(report.TargetValue, Is.Null);
        Assert.That(report.RemainingDuration, Is.Null);
    }

    [TestCase("26031E4605", 30, 70, 5)]
    [TestCase("2603461E7F", 70, 30, 127)]
    [TestCase("250300FF80", 0, 255, 60)]
    [TestCase("2503FF00FD", 255, 0, 126 * 60)]
    [TestCase("2603636300", 99, 99, 0)]
    public void ExtendedReportsKeepCurrentSeparateFromTargetAndTime(string hex, int current, int target, int seconds)
    {
        var report = (SwitchReportEvent)Read(hex);
        Assert.That((double)report.Value, Is.EqualTo(current));
        Assert.That(report.TargetValue, Is.EqualTo(target));
        Assert.That(report.RemainingDuration, Is.EqualTo(TimeSpan.FromSeconds(seconds)));
    }

    [TestCase("26032AFEFE")]
    [TestCase("25030064FF")]
    public void UnavailableTargetAndDurationDoNotInvalidateCurrent(string hex)
    {
        var report = (SwitchReportEvent)Read(hex);
        Assert.That(report.Value, Is.TypeOf<double>());
        Assert.That(report.TargetValue, Is.Null);
        Assert.That(report.RemainingDuration, Is.Null);
    }

    [TestCase("25")]
    [TestCase("2603")]
    [TestCase("250300FF")]
    [TestCase("26031E46")]
    [TestCase("2602FF")]
    [TestCase("250301")]
    [TestCase("260364")]
    [TestCase("2503FEFF03")]
    [TestCase("2603FE")]
    public void InvalidOrUnknownCurrentDoesNotPublishALevel(string hex) =>
        Assert.That(Read(hex), Is.Null);

    [TestCase("250101", 1)]
    [TestCase("2501FF10", 255)]
    [TestCase("2601FF", 255)]
    [TestCase("26012A81", 42)]
    public void LegacySetNotificationsKeepTheirNumericPayload(string hex, int value)
    {
        var notification = Read(hex);
        Assert.That(notification, Is.TypeOf<NodeEvent>());
        Assert.That((double)notification.Value, Is.EqualTo(value));
    }

    [Test]
    public void MultiChannelRetainsTransitionAndNumericEndpointEvent()
    {
        var report = (SwitchReportEvent)Read("600D020026031E4605");
        Assert.That(report.Instance, Is.EqualTo(2));
        Assert.That(report.TargetValue, Is.EqualTo(70));
        Assert.That(report.NestedEvent.Parameter, Is.EqualTo(EventParameter.MultiinstanceSwitchMultilevel));
        Assert.That((double)report.NestedEvent.Value, Is.EqualTo(30));
        Assert.That(Read("600D02002603FE4605"), Is.Null);
    }
}
