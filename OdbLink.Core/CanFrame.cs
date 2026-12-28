using System.Globalization;

namespace OdbLink.Core;

public sealed record CanFrame(uint Id, bool IsExtended, byte[] Data)
{
    /// <summary>
    /// Reads one line printed with headers on and spaces off.
    /// An 11-bit ID is 3 hex digits and a 29-bit ID is 8. Data bytes are
    /// 2 digits each, so an odd line length always means an 11-bit ID.
    /// </summary>
    public static bool TryParse(string line, out CanFrame? frame)
    {
        frame = null;
        bool extended = line.Length % 2 == 0;
        int idDigits = extended ? 8 : 3;
        int dataDigits = line.Length - idDigits;
        if (dataDigits is < 0 or > 16 || !line.All(char.IsAsciiHexDigit))
            return false;

        uint id = uint.Parse(line.AsSpan(0, idDigits), NumberStyles.HexNumber);
        if (id > (extended ? 0x1FFFFFFFu : 0x7FFu))
            return false;

        frame = new CanFrame(
            id, extended, Convert.FromHexString(line.AsSpan(idDigits)));
        return true;
    }
}
