using OdbLink.Core;

namespace OdbLink.App;

/// <summary>A COM port on Windows or a paired device on Android.</summary>
public sealed record AdapterPort(string Name, string Address)
{
    public override string ToString() => Name;
}

/// <summary>Each platform folder holds the other half of this class.</summary>
public static partial class AdapterPorts
{
    public static partial Task<IReadOnlyList<AdapterPort>> ListAsync();
    public static partial Task<IAdapterLink> OpenAsync(AdapterPort port);
}
