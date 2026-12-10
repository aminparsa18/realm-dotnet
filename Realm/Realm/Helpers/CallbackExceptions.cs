////////////////////////////////////////////////////////////////////////////
//
// Copyright 2026 Realm Inc.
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

using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Realms.Helpers;

/// <summary>
/// Surfaces exceptions thrown by user code (notification handlers) that runs inside a callback invoked from native code.
/// </summary>
/// <remarks>
/// An exception must never unwind out of a native-to-managed callback: on CoreCLR the runtime aborts the process
/// (SIGABRT) at the native boundary, platform crash hooks such as <c>AndroidEnvironment.UnhandledExceptionRaiser</c>
/// never run, managed callers above the native frames (e.g. <c>Realm.Refresh</c>) cannot catch it, and the remaining
/// subscribers of that notification pass are skipped (realm-dotnet#2626). Callbacks catch the exception, finish
/// notifying, and hand it to <see cref="Report"/>, which rethrows it with its original stack trace from a clean
/// managed frame, so it reaches the app exactly like any other unhandled exception.
/// </remarks>
internal static class CallbackExceptions
{
    /// <summary>
    /// Gets or sets what <see cref="Report"/> does with an exception. Defaults to <see cref="RethrowOutsideNativeFrame"/>;
    /// tests replace it to observe the exception without crashing the test process.
    /// </summary>
    internal static Action<Exception> Handler { get; set; } = RethrowOutsideNativeFrame;

    public static void Report(Exception ex) => Handler(ex);

    /// <summary>
    /// Rethrows <paramref name="ex"/> after the native callback has returned: posted to the current
    /// <see cref="SynchronizationContext"/> (the thread that owns the Realm, e.g. the UI thread) when there is one,
    /// otherwise queued to the thread pool. Either way it is unhandled and reaches the normal crash path.
    /// </summary>
    private static void RethrowOutsideNativeFrame(Exception ex)
    {
        var edi = ExceptionDispatchInfo.Capture(ex);
        var context = SynchronizationContext.Current;
        if (context != null)
        {
            context.Post(static state => ((ExceptionDispatchInfo)state!).Throw(), edi);
        }
        else
        {
            ThreadPool.UnsafeQueueUserWorkItem(static state => state.Throw(), edi, preferLocal: false);
        }
    }
}
