using Bolla.Core;

namespace Bolla.Tests;

public class AlertsTests
{
    private static readonly Connection Good = new(LinkState.Connected, "Connected"), Refused = Good with { Refused = true },
        Hiccup = new(LinkState.Failing, Connection.Unreachable), Broken = Hiccup with { Down = true };

    [Fact]
    public void OneAlertPerOutageAndNotManyWhenItKeepsComingBack()
    {
        var alerts = new Alerts();
        var start = TimeSpan.FromHours(3);
        Assert.Null(alerts.Next(Good, start));
        Assert.Null(alerts.Next(Hiccup, start)); // may be a hiccup
        Assert.Equal("Can't reach the server. Retrying.", alerts.Next(Broken, start));
        Assert.Null(alerts.Next(Broken, start));
        Assert.Null(alerts.Next(Broken, start + 2 * Alerts.OutageGap));

        Assert.Null(alerts.Next(Good, start));
        Assert.Null(alerts.Next(Broken, start + Alerts.OutageGap / 2));
        Assert.NotNull(alerts.Next(Broken, start + Alerts.OutageGap));
    }

    [Fact]
    public void SaysWhenSharingNeedsDiscord() =>
        Assert.Equal("Connect Discord to share your profile.", new Alerts().Next(Refused with { NeedsDiscord = true }, default));

    [Fact]
    public void ARefusedProfileIsToldOnce()
    {
        var alerts = new Alerts();
        Assert.NotNull(alerts.Next(Refused, default));
        Assert.Null(alerts.Next(Refused, default));
        Assert.Null(alerts.Next(Good, default));
        Assert.Null(alerts.Next(Refused, default));
    }
}
