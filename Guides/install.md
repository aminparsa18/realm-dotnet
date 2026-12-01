# Install the .NET SDK
This SDK is a local database library for [.NET MAUI](https://dotnet.microsoft.com/en-us/apps/maui)
apps. For supported platforms and versions, see
[Platform and Framework Compatibility](compatibility.md).

> **IMPORTANT:**
> This fork is not published to NuGet yet. The `Realm` package on nuget.org is
> the original upstream SDK, which uses the Fody weaver and is not compatible
> with these guides. Do not install it.
>

## Prerequisites
- The .NET 10 SDK or later, with the MAUI workload for your target platforms.
- C# 13 or later (the default for projects that target .NET 10).
- The native Realm library built for your platforms (see below).

## Reference the SDK from Source
Until a package is published, reference the library projects directly, the same
way the sample app in `examples/QuickJournal` does.

### 1. Get the source
Clone the repository with its `realm-core` submodule:

```bash
git clone --recurse-submodules https://github.com/aminparsa18/realm-dotnet.git
```

### 2. Build the native library
The managed library calls into a native library (`realm-wrappers`) that must
be built for each platform. See `wrappers/README.md` for the full instructions
and tool requirements.

- **Android (arm64):** requires the Android NDK (`ANDROID_NDK_LATEST_HOME`).

  ```bash
  ./wrappers/build-android.sh --ARCH=arm64-v8a --configuration=Release
  ```

- **iOS simulator:** requires Xcode and CMake.

  ```bash
  pwsh ./wrappers/build-apple-platform.ps1 iOS -Configuration Release
  ```

The output goes to `wrappers/build/`.

### 3. Reference the projects from your app
Add the library and the source generator to your MAUI app's `.csproj`, and
import the props file that adds the native library for each platform:

```xml
<ItemGroup>
  <ProjectReference Include="path/to/realm-dotnet/Realm/Realm/Realm.csproj" PrivateAssets="None" />
  <ProjectReference Include="path/to/realm-dotnet/Realm/Realm.SourceGenerator/Realm.SourceGenerator.csproj"
                    OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
</ItemGroup>

<Import Project="path/to/realm-dotnet/Realm.Native.InSolution.props" />
```

`Realm.Native.InSolution.props` also restricts Android builds to
`android-arm64`, the only ABI the native library is built for.

> **IMPORTANT:**
> The props file picks the native library by build configuration
(`wrappers/build/.../$(Configuration)-...`). If you only built the `Release`
wrappers, build your app with `-c Release`; a `Debug` build then includes no
native library and fails at the first Realm call.
>

## Import the SDK
Add the following line to the top of your source files to use the SDK:

```csharp
using Realms;
```

Then define your first model and open a realm: see the [Quick Start](quick-start.md).
