# Buckets

Explore how eleven non-cryptographic string hashes distribute keys across 360,000 buckets. The desktop application targets .NET 11 and uses Avalonia with the Fluent theme.

## Build and run

Install the .NET 11 SDK. Open Buckets.sln and select Buckets as the startup project, or run these commands from the repository root.

```sh
dotnet build Buckets.sln -c Release
dotnet run --project Buckets -c Release
```

## Explore a distribution

1. Choose a hash and one of the five key sources. Random keys use the specified length (1–65,536 characters). Sequential sources start at zero and use the original conversion routines.
2. Set the load multiplier. A value of 2 processes 720,000 keys. Select multiple threads to use parallel processing.
3. Choose **Process image**. Canceling leaves the previous completed image available.
4. Switch between the gradient map and the 3D surface or change the palette without computing new keys. In 3D, drag to pan, right-drag to rotate, and scroll to zoom. Increase adjustment to flatten peaks.
5. Save the current 600 × 600 view as PNG, JPEG, BMP or GIF. Include the desired extension in the filename.

The map places bucket n at column n % 600 and row floor(n / 600). The surface samples the same data along camera sight lines. A narrow peak can be missed or hidden in the projected view. Use the map for individual buckets. The new color ramp and projection differ from the legacy Windows renderer.

## Verification

Run the executable checks with `dotnet run --project Buckets.Tests -c Release`. They cover all algorithms and sources, counting under contention, cancellation, both renderers, image round trips and a headless Avalonia processing run. For desktop testing, check pointer interactions and native save dialogs on the target operating system.
