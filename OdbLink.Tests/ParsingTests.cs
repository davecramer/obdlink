using OdbLink.Core;

namespace OdbLink.Tests;

public class ParsingTests
{
    [Theory]
    [InlineData("7E8", 0x7E8u, false, "")]
    [InlineData("7E803410C", 0x7E8u, false, "03410C")]
    [InlineData("0C90011223344556677", 0x0C9u, false, "0011223344556677")]
    [InlineData("18DAF110", 0x18DAF110u, true, "")]
    [InlineData("18DAF11003410C", 0x18DAF110u, true, "03410C")]
    public void ReadsFrames(string line, uint id, bool extended, string data)
    {
        Assert.True(CanFrame.TryParse(line, out CanFrame? frame));
        Assert.Equal(id, frame!.Id);
        Assert.Equal(extended, frame.IsExtended);
        Assert.Equal(data, Convert.ToHexString(frame.Data));
    }

    [Theory]
    [InlineData("")]
    [InlineData("7E")]
    [InlineData("STOPPED")]
    [InlineData("BUFFER FULL")]
    [InlineData("CAN ERROR")]
    [InlineData("7E803410C<RX ERROR")]
    [InlineData("FFF00")]
    [InlineData("FFFFFFFF00")]
    [InlineData("7E8001122334455667788")]
    public void RejectsOtherLines(string line) =>
        Assert.False(CanFrame.TryParse(line, out _));

    [Theory]
    [InlineData(FilterKind.Pass, "7E8", "", "STFPA 07E8,07FF")]
    [InlineData(FilterKind.Pass, "7e0", "7f0", "STFPA 07E0,07F0")]
    [InlineData(FilterKind.Block, "C9", null, "STFBA 00C9,07FF")]
    [InlineData(FilterKind.Pass, "18DAF110", "", "STFPA 18DAF110,1FFFFFFF")]
    [InlineData(FilterKind.Pass, "0100", "", "STFPA 00000100,1FFFFFFF")]
    public void BuildsFilterCommands(
        FilterKind kind, string id, string? mask, string command) =>
        Assert.Equal(command, CanFilter.Parse(kind, id, mask).Command);

    [Theory]
    [InlineData("", "")]
    [InlineData("XYZ", "")]
    [InlineData("800", "")]
    [InlineData("7E8", "FFF")]
    [InlineData("FFFFFFFF", "")]
    public void RejectsBadFilters(string id, string mask) =>
        Assert.Throws<FormatException>(
            () => CanFilter.Parse(FilterKind.Pass, id, mask));
}
