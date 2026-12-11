////////////////////////////////////////////////////////////////////////////
//
// Copyright 2016 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
////////////////////////////////////////////////////////////////////////////

// file NativeCommon.cs provides mappings to common functions that don't fit the Table classes etc.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Realms.Exceptions;
using Realms.Logging;

namespace Realms;

internal static class NativeCommon
{
    [DllImport(InteropConfig.DLL_NAME, EntryPoint = "realm_free", CallingConvention = CallingConvention.Cdecl)]
    public static extern unsafe void realm_free(void* pointer);

    [DllImport(InteropConfig.DLL_NAME, EntryPoint = "_realm_flip_guid_for_testing", CallingConvention = CallingConvention.Cdecl)]
    public static extern void flip_guid_for_testing([In, Out] byte[] guid_bytes);

    private static int _isInitialized;

    internal static void Initialize()
    {
        if (Interlocked.CompareExchange(ref _isInitialized, 1, 0) == 0)
        {
            if (OperatingSystem.IsIOS() || OperatingSystem.IsTvOS())
            {
                NativeLibrary.SetDllImportResolver(typeof(NativeCommon).Assembly, (libraryName, assembly, searchPath) =>
                {
                    if (libraryName == InteropConfig.DLL_NAME)
                    {
                        libraryName = "@rpath/realm-wrappers.framework/realm-wrappers";
                        return NativeLibrary.Load(libraryName, assembly, DllImportSearchPath.ApplicationDirectory);
                    }

                    return NativeLibrary.Load(libraryName, assembly, searchPath);
                });
            }

            try
            {
                SynchronizationContextScheduler.Initialize();
                SharedRealmHandle.Initialize();
            }
            catch (Exception ex) when (IsNativeLibraryLoadFailure(ex))
            {
                // Allow a later call to retry and report the same actionable error instead of failing half-initialized.
                Interlocked.Exchange(ref _isInitialized, 0);
                throw CreateNativeLibraryLoadException(ex);
            }
        }
    }

    internal static bool IsNativeLibraryLoadFailure(Exception ex) =>
        ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException;

    internal static RealmException CreateNativeLibraryLoadException(Exception inner)
    {
        var platform = OperatingSystem.IsAndroid() ? "Android (supported ABIs: arm64-v8a and x86_64; armeabi-v7a and x86 are not supported)" :
                       OperatingSystem.IsIOS() ? "iOS" :
                       OperatingSystem.IsWindows() ? "Windows" :
                       RuntimeInformation.OSDescription;

        return new RealmException(
            $"Realm could not load its native library '{InteropConfig.DLL_NAME}' on {platform} (process architecture: {RuntimeInformation.ProcessArchitecture}). " +
            "Likely causes: " +
            "(1) the Realm NuGet package is not referenced by the app project that is being built and run - add it to the app project as well as to any class library; " +
            "(2) the device or emulator ABI/architecture has no native library in the package - build the app only for supported ABIs; " +
            "(3) the native library was removed from the app, for example by trimming or by a custom packaging step. " +
            $"Original error: {inner.GetType().Name}: {inner.Message}",
            inner);
    }

    /// <summary>
    /// **WARNING**: This will close all native Realm instances and AppHandles. This method is extremely unsafe
    /// to call in any circumstance where the user might be accessing anything Realm-related. The only places
    /// where we do call it is in DomainUnload and Application.quitting on Unity. We expect that at this point
    /// the Application/Domain is being torn down and the user should not be interacting with Realm.
    /// </summary>
    public static void CleanupNativeResources(string reason)
    {
        try
        {
            if (Interlocked.CompareExchange(ref _isInitialized, 0, 1) == 1)
            {
                RealmLogger.Default.Log(LogLevel.Info, $"Realm: Force closing all native instances: {reason}");

                var sw = new Stopwatch();
                sw.Start();

                SharedRealmHandle.ForceCloseNativeRealms();

                sw.Stop();
                RealmLogger.Default.Log(LogLevel.Info, $"Realm: Closed all native instances in {sw.ElapsedMilliseconds} ms.");
            }
        }
        catch (Exception ex)
        {
            RealmLogger.Default.Log(LogLevel.Error, $"Realm: Failed to close all native instances. You may need to restart your app. Error: {ex}");
        }
    }
}
