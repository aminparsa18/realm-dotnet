# Install the .NET SDK
This SDK is a local database library for [.NET MAUI](https://dotnet.microsoft.com/en-us/apps/maui)
apps. For supported platforms and versions, see
[Platform and Framework Compatibility](compatibility.md).

## Prerequisites
- The .NET 10 SDK or later, with the MAUI workload for your target platforms.
- C# 13 or later (the default for projects that target .NET 10).

## Install the Package
Add the `Plugin.Maui.Realm` package to your MAUI app project, and to every other
project that declares Realm models (the source generator comes with the package):

```bash
dotnet add package Plugin.Maui.Realm
```

The package contains the managed library, the source generator, and the native
library for each supported platform. Nothing else needs to be built or imported.

> **IMPORTANT:**
> Do not install the original `Realm` package from nuget.org. It is the upstream
> SDK, which uses the Fody weaver and is not compatible with these guides, and it
> contains the same types as this package. If you are moving an existing app from
> it, see [Migrating from the Realm package](migrating-from-realm.md).
>

## Reference the SDK from Source
Use this to try unreleased changes or to debug the library. It is not needed
when you install the package.

### 1. Get the source
Clone the repository with its `realm-core` submodule:

```bash
git clone --recurse-submodules https://github.com/aminparsa18/Plugin.Maui.Realm.git
```

### 2. Build the native library
The managed library calls into a native library (`realm-wrappers`) that must
be built for each platform. See `wrappers/README.md` for the full instructions
and tool requirements.

- **Android:** requires the Android NDK (`ANDROID_NDK_LATEST_HOME`).

  ```bash
  ./wrappers/build-android.sh --ARCH=arm64-v8a --configuration=Release
  ./wrappers/build-android.sh --ARCH=x86_64 --configuration=Release
  ```

- **iOS:** requires Xcode and CMake.

  ```bash
  pwsh ./wrappers/build-apple-platform.ps1 iOS -Targets Device -Configuration Release
  pwsh ./wrappers/build-apple-platform.ps1 iOS -Targets Simulator -Configuration Release -Incremental
  ```

The output goes to `wrappers/build/`.

### 3. Reference the projects from your app
Add the library and the source generator to your MAUI app's `.csproj`, and
import the props file that adds the native library for each platform:

```xml
<ItemGroup>
  <ProjectReference Include="path/to/Plugin.Maui.Realm/Realm/Realm/Realm.csproj" PrivateAssets="None" />
  <ProjectReference Include="path/to/Plugin.Maui.Realm/Realm/Realm.SourceGenerator/Realm.SourceGenerator.csproj"
                    OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
</ItemGroup>

<Import Project="path/to/Plugin.Maui.Realm/Realm.Native.InSolution.props" />
```

`Realm.Native.InSolution.props` also restricts Android builds to the ABIs the
native library is built for (`android-arm64` and `android-x64`).

> **IMPORTANT:**
> The props file picks the native library by build configuration
> (`wrappers/build/.../$(Configuration)-...`). If you only built the `Release`
> wrappers, build your app with `-c Release`; a `Debug` build then includes no
> native library and fails at the first Realm call.
>

## Import the SDK
Add the following line to the top of your source files to use the SDK:

```csharp
using Realms;
```

Then define your first model and open a realm: see the [Quick Start](quick-start.md).
