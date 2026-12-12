# About Wrappers

Wrappers contains all our native code and its interfaces to C#.

It has a reference to the [Realm Core](https://github.com/realm/realm-core) repository as a **git submodule**.

Wrappers also contains a small amount of C++ code which provides the mapping from C# to the Core logic.

## Realm Core fork and local patches

`realm/realm-core` is no longer maintained, so the submodule points at the fork [aminparsa18/realm-core](https://github.com/aminparsa18/realm-core). Patches live on its `maui` branch, as a short series of commits on top of the upstream release `v20.1.2` (`3aba889b`). Keep each patch small and focused, and never change the file format or the transaction logic without a confirmed bug and a passing core test suite.

Patches applied on top of `v20.1.2`:

| Patch | Why |
|---|---|
| Replace OpenSSL with a vendored, minimal Mbed TLS (AES only) for encryption on Android and Linux | OpenSSL was about 3.3 MB of the 7.9 MB library, and the prebuilt copy was frozen with no security updates. See below. |

### Native library size (Android)

The library is as small as practical because the project targets MAUI apps, where every MB ships in the APK. Measured on `arm64-v8a` Release, stripped, as shipped:

| Build | Size | Dynamic exports |
|---|---|---|
| Upstream-style build (OpenSSL, default linking) | 10,374,848 bytes | 8,916 |
| + `--exclude-libs,ALL`, `--icf=all` | 7,932,752 bytes | 194 |
| + Mbed TLS instead of OpenSSL | 3,889,632 bytes | 194 |

Where the savings come from:

- **Linker flags** (`wrappers/CMakeLists.txt`). The prebuilt OpenSSL is built with default symbol visibility, so linking it exported about 8,700 extra symbols. Exported symbols are roots for `--gc-sections`, so none of the unused OpenSSL code could be dropped. `--exclude-libs,ALL` keeps only the wrapper's own `REALM_EXPORT` functions exported, and `--icf=all` folds identical functions.
- **Mbed TLS instead of OpenSSL** (core patch). Core only needs AES-256-CBC for encrypted files. SHA-1, SHA-256 and HMAC use the bundled implementations in `realm-core/src/external/sha-1` and `sha-2`, as they already do on Windows. OpenSSL 3 could not be pruned further because its provider tables reference every algorithm it was built with (SM2/SM3, DES, SEED, Blake2, EC curves).

Only the `arm64-v8a` library has been measured and run on a device. `x86_64` has not been rebuilt with these changes.

### Encryption (Mbed TLS)

Encrypted Realm files use AES-256-CBC without padding, one 4 KB page at a time, plus an HMAC per page. Apple platforms use CommonCrypto and Windows uses BCrypt. Android and Linux use the vendored Mbed TLS in `realm-core/src/external/mbedtls`:

- Version `v3.6.8` (LTS branch), `Apache-2.0` (`LICENSE` is included). Only five source files are built: `aes.c`, `aesce.c`, `aesni.c`, `constant_time.c` and `platform_util.c`, with the minimal configuration in `include/realm_mbedtls_config.h`.
- Hardware AES is used automatically where available (ARMv8 Crypto Extensions, AES-NI), with a table-based fallback otherwise.
- To update: copy the same files and the `include/` folder from a newer 3.6.x tag, keep `realm_mbedtls_config.h`, rebuild, and run the encryption tests. Watch the [Mbed TLS security advisories](https://github.com/Mbed-TLS/mbedtls/security/advisories) for issues in AES.
- The file format is unchanged. `Tests/Realm.Tests/Database/EncryptionCompatibilityTests.cs` opens a database written by the OpenSSL-based build (`EmbeddedResources/encrypted-openssl-build.realm`), reads it, writes to it, and checks that a wrong key is rejected.

## Downloading Realm Core

### Cloning

If you cloned your `realm-dotnet` repository, you can use a git command to get the submodule:

1. Open a terminal window in the `realm-dotnet` source directory
1. Enter the command `git submodule update --init --recursive`


### Direct Download

If you downloaded a zip of the source, you need to go back to github to identify which version of Core is required. There is no git information in the zip file which specifies this.

1. Look in the github repo [wrappers](https://github.com/aminparsa18/Plugin.Maui.Realm/tree/main/wrappers) and you will see the link to the submodule, eg: `realm-core @ 802aa43`.
1. Click the link to take you to the tree in Core
1. Download a zip using the GitHub download button in that tree, eg `realm-core-fb2ed6aa0073be4cb0cd059cae407744ee883b77.zip`
1. Unpack its contents into `wrappers/src/realm-core`

## Building iOS, tvOS, and macCatalyst wrappers on macOS

Building for iOS required cmake and zlib installed. In case you do not have them installed, you can do it with `brew install cmake zlib`.

You can use `build-apple-platform.ps1` to build for iOS, tvOS, and macCatalyst, specifying one or more of the available platforms, `Device`, `Simulator` or `Catalayst`, and either `Debug` or `Release` configuration.

## Building Android wrappers

Building for Android uses CMake with a toolchain file. You can either configure CMake with an Android toolchain file manually, or build with `build-android.sh`. By default it will build for armeabi-v7a, arm64-v8a, x86, and x86_64. You can specify a single ABI to build by passing `--arch=$ABI`. You can also choose a build configuration by passing `--configuration=$CONFIG`. The script also accepts CMake arguments like `-GNinja`.

You need to have the Android NDK installed, version r10e, and set an environment variable called `ANDROID_NDK_HOME` pointing to its location.

### Native crash symbols

`install/strip` strips the libraries in `wrappers/build/Android`, so native stack frames show only addresses. For Release builds `build-android.sh` also copies the unstripped library (same Build ID) to `wrappers/symbols/Android/Release-<abi>/librealm-wrappers.so`. This folder is git-ignored and deliberately outside `wrappers/build`, so it never ends up in the NuGet package or the app.

CI uploads it as the separate `wrappers-android-symbols` artifact (90 days on branch builds), and the wrappers cache restores it too. Download it for every build you publish; a rebuild produces a different Build ID. To symbolicate a crash log (the `(BuildId: ...)` in each frame must match the library):

    ndk-stack -sym wrappers/symbols/Android/Release-arm64-v8a -dump crash.log

### Building in Docker

If you don't have NDK setup or don't want to set up paths, you can build the wrappers in docker. You can use the [CircleCI android docker image](https://hub.docker.com/r/cimg/android) and build in it:

```ps1
docker pull cimg/android:2023.05.1-ndk
docker run --rm -it -v ${pwd}:/source cimg/android:2023.05.1-ndk /bin/bash
/source/build-android.sh -DCMAKE_TOOLCHAIN_FILE=$ANDROID_NDK_HOME/build/cmake/android.toolchain.cmake
```

## Building Windows wrappers

You need Visual Studio 2017 (or later) with the `C++ Universal Windows Platform tools` and `Visual C++ tools for CMake` components as well as a version of the Windows SDK installed.

Valid Windows platforms (architectures) are `Win32`, `x64`, `ARM` and `ARM64`. You can specify all or a subset to save time when building.

* To build for regular Windows run `.\build.ps1 Windows -Configuration Debug/Release -Platforms Win32, x64`

* To build for Windows Universal run `.\build.ps1 WindowsStore -Configuration Debug/Release -Platforms Win32, x64, ARM`

You can find the CMake-generated Visual Studio project files in `cmake\$Target\$Configuration-$Platform` and use them for debugging.

## Building macOS wrappers

You need Xcode 13 (or later) installed.

* To build a universal (x64 and Arm64) binary, run `./build-macos.sh -c=Debug/Release`.

## Building Linux wrappers

`build-linux.sh` automates configuring and building wrappers with CMake. It accepts CMake arguments like `-GNinja`.

  1. For Linux x64 builds you can just build and run `centos.Dockerfile` if you don't have access to a Linux environment:
     * `docker build . -f centos.Dockerfile -t realm-dotnet/wrappers`
     * `docker run --rm -v $(pwd):/source realm-dotnet/wrappers`
  1. For Linux Arm/Arm64 builds you can build and run `debian-multiarch-arm.Dockerfile`:
     * `docker build . -f debian-multiarch-arm.Dockerfile -t realm-dotnet/wrappers-arm`
     * `docker run --rm -v $(pwd):/source realm-dotnet/wrappers-arm -a=arm64/arm`

## General Notes

All builds steps download the required realm components (core and sync) automatically.

**Note** if you have changed the wrappers source and added, deleted or renamed files, you need to update `src/CMakeLists.txt` for builds to work.
