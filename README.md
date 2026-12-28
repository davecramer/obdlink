# OdbLink

OdbLink shows live CAN bus data from a car. It runs on Windows and Android and
uses an OBDLink adapter. I have tested the Windows version with an OBDLink MX+.
I have not run the Android version on a phone yet.

The app only listens. It does not send CAN frames to the car.

## Install the tools

1. Install the .NET 11 SDK:

   ```powershell
   winget install Microsoft.DotNet.SDK.11
   ```

2. Install the MAUI tools:

   ```powershell
   dotnet workload install maui-android maui-windows
   ```

3. For the Android version, install the Android SDK and a JDK. Run this from the
   top folder of this repo. It accepts the Android SDK licenses for you.

   ```powershell
   dotnet build OdbLink.App -t:InstallAndroidDependencies -f net11.0-android "-p:AndroidSdkDirectory=$env:LOCALAPPDATA\Android\Sdk" "-p:JavaSdkDirectory=$env:LOCALAPPDATA\Android\jdk" -p:AcceptAndroidSDKLicenses=True
   ```

## Build and test

Run these in PowerShell from the top folder. The first build downloads packages,
so it needs internet access.

Run the tests:

```powershell
dotnet test OdbLink.Tests
```

Build the Windows version. This works only on Windows.

```powershell
dotnet build OdbLink.App -f net11.0-windows10.0.19041.0
```

`OdbLink.App.exe` is then in a folder under
`OdbLink.App\bin\Debug\net11.0-windows10.0.19041.0`. The folder name depends on
the PC, for example `win-arm64`.

Build the Android version:

```powershell
dotnet build OdbLink.App -c Release -f net11.0-android "-p:AndroidSdkDirectory=$env:LOCALAPPDATA\Android\Sdk" "-p:JavaSdkDirectory=$env:LOCALAPPDATA\Android\jdk"
```

Copy `com.odblink.app-Signed.apk` from
`OdbLink.App\bin\Release\net11.0-android` to the phone and install it. Do not
copy the file from a Debug build, because it does not contain the app's code.

Each PC signs the app with its own key. To install a build from a different PC,
uninstall the old one first.

## Use the app

1. Pair the adapter in the Bluetooth settings.
2. Turn the ignition on.
3. Choose the adapter and the bus type, then press Connect. On Windows the
   adapter is a COM port. It can take 30 seconds to open. If it fails, press
   Connect again.
4. Add filters to choose which IDs the adapter sends. An empty mask matches one
   ID. With no pass filter, all IDs pass.

## Porsche 981 values

The **Add 981 filters** button adds the known IDs for a Porsche 981. The app
shows readable values for these IDs under the raw bytes. It does this for every
car, so ignore the values if the car is not a 981.

A 981 does not send this data to its OBD port. The adapter must be wired to the
CAN drive bus, which runs at 500 kbps.

The IDs and formulas come from these pages. I have not checked them against live
data yet.

- [Porsche 718 values, by Kris at planetkris.com][kris]
- [Differences on a 981 GT4, by Nate Tempest on Rennlist][nate]

[kris]: https://planetkris.com/porsche-718-cayman-can-bus-track-day-data/
[nate]: https://rennlist.com/forums/gt4-spyder/1488348-canbus-telemetry-in-a-gt4-via-obd.html
