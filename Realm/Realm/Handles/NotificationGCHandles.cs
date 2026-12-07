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
using System.Runtime.InteropServices;
using System.Threading;

namespace Realms;

/// <summary>
/// Allocates and frees the weak GCHandles passed to native code for notification subscriptions,
/// and keeps a live count so tests can check that every subscription releases its handles.
/// </summary>
internal static class NotificationGCHandles
{
    private static long _liveCount;

    /// <summary>
    /// Gets the number of notification handles allocated and not yet freed.
    /// </summary>
    public static long LiveCount => Interlocked.Read(ref _liveCount);

    public static IntPtr AllocWeak(object target)
    {
        var handle = GCHandle.Alloc(target, GCHandleType.Weak);
        Interlocked.Increment(ref _liveCount);
        return GCHandle.ToIntPtr(handle);
    }

    /// <summary>
    /// Allocates a weak handle to <paramref name="target"/> and passes it to <paramref name="subscribe"/>.
    /// On success the returned token owns the handle; if subscribing throws, the handle is freed here.
    /// </summary>
    public static NotificationTokenHandle Subscribe(object target, Func<IntPtr, NotificationTokenHandle> subscribe)
    {
        var handle = AllocWeak(target);
        try
        {
            return subscribe(handle);
        }
        catch
        {
            Free(handle);
            throw;
        }
    }

    public static void Free(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return;
        }

        GCHandle.FromIntPtr(handle).Free();
        Interlocked.Decrement(ref _liveCount);
    }
}
