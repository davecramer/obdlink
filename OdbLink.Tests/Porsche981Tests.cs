using OdbLink.Core;

namespace OdbLink.Tests;

public class Porsche981Tests
{
    [Fact]
    public void CountsBitsLikeTheRaceChronoGuide()
    {
        // The guide's example: bitsToUintLe(raw, 28, 16) = 0xB896.
        var signal = new CanSignal(0, "", 28, 16, 1, 0, "");
        byte[] data = Convert.FromHexString("0123456789ABCDEF");
        Assert.Equal(0xB896, signal.Decode(data));
    }

    [Theory]
    [InlineData("1050000A00F00000000", "Engine 1000 rpm, Throttle 0 %")]
    [InlineData("105000000000000FA00", "Engine 0 rpm, Throttle 100 %")]
    [InlineData("6400040A0A500000000",
        "Oil 100 °C, Coolant 75.75 °C, Intake 0 °C")]
    [InlineData("10300006440066400",
        "Wheel FL 10.3 km/h, FR 10.3 km/h, RL 10.3 km/h")]
    [InlineData("102000000F300000000", "Gear (PDK) 3")]
    [InlineData("08600006420", "Steering angle 10 °")]
    [InlineData("08600006400", "Steering angle -10 °")]
    [InlineData("1040000000019", "Clutch 0 %")]
    [InlineData("10400000000E1", "Clutch 100 %")]
    [InlineData("7E8001122", "")]
    [InlineData("105", "")]
    [InlineData("000001050000A00F00000000", "")]
    public void DescribesFrames(string line, string expected)
    {
        Assert.True(CanFrame.TryParse(line, out CanFrame? frame));
        Assert.Equal(expected, Porsche981.Describe(frame!));
    }

    [Theory]
    [InlineData(FilterKind.Pass, "105", "", "Engine, Throttle (105)")]
    [InlineData(FilterKind.Block, "105", "", "Block Engine, Throttle (105)")]
    [InlineData(FilterKind.Pass, "105", "7F0", "Pass 105 mask 7F0")]
    [InlineData(FilterKind.Pass, "7E8", "", "Pass 7E8 mask 7FF")]
    [InlineData(FilterKind.Pass, "00000105", "",
        "Pass 00000105 mask 1FFFFFFF")]
    public void LabelsFilters(
        FilterKind kind, string id, string mask, string expected) =>
        Assert.Equal(expected,
            Porsche981.Label(CanFilter.Parse(kind, id, mask)));

    [Fact]
    public void HasOneFilterForEachId()
    {
        Assert.Equal(11, Porsche981.Filters.Count);
        Assert.Contains("STFPA 0105,07FF",
            Porsche981.Filters.Select(f => f.Command));
    }
}
