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
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// Checks that subscribing to and unsubscribing from notifications frees the GCHandles
/// passed to native code (realm-dotnet#2867).
/// </summary>
[Preserve(AllMembers = true)]
public class NotificationHandleTests : RealmInstanceTest
{
    private const int Iterations = 10_000;

    // Finalizers of tokens left over from other tests can free handles while a test runs,
    // which only lowers the count. A leak raises it by about one handle per iteration.
    private const long Tolerance = 50;

    [Fact]
    public void ObjectPropertyChanged_SubscribeAndUnsubscribe_FreesHandles()
    {
        var obj = _realm.Write(() => _realm.Add(new TestNotificationObject()));
        PropertyChangedEventHandler handler = (_, _) => { };

        AssertNoHandleGrowth(() =>
        {
            obj.PropertyChanged += handler;
            obj.PropertyChanged -= handler;
        });
    }

    [Fact]
    public void ObjectPropertyChanged_SubscribeAndUnsubscribe_DoesNotGrowNativeHeap()
    {
        Assert.SkipUnless(OperatingSystem.IsAndroid(), "Native heap is measured with bionic's mallinfo, which is Android only.");

        var obj = _realm.Write(() => _realm.Add(new TestNotificationObject()));
        PropertyChangedEventHandler handler = (_, _) => { };

        void SubscribeAndUnsubscribe(int count)
        {
            for (var i = 0; i < count; i++)
            {
                obj.PropertyChanged += handler;
                obj.PropertyChanged -= handler;
            }
        }

        // Warm up so allocator caches and lazily created native state are in place before measuring.
        SubscribeAndUnsubscribe(1_000);

        // The whole process heap is measured, so other threads of a long test run can add noise to one round. A leak
        // grows the heap in every round, so the smallest growth is what counts.
        // Each object subscription used to leak a copy of the native ObjectSchema (about 2.3 KB on the S23).
        var growthPerSubscription = long.MaxValue;
        for (var round = 0; round < 3; round++)
        {
            var before = NativeHeapAllocatedBytes();
            SubscribeAndUnsubscribe(Iterations);
            growthPerSubscription = Math.Min(growthPerSubscription, (NativeHeapAllocatedBytes() - before) / Iterations);
        }

        Assert.True(growthPerSubscription < 64,
            $"Native heap grew by {growthPerSubscription} bytes per subscription over {Iterations} subscriptions.");
    }

    [Fact]
    public void Collection_FullKeyPaths_SubscribeAndDispose_FreesHandles()
    {
        var query = _realm.All<TestNotificationObject>();

        AssertNoHandleGrowth(() => query.SubscribeForNotifications(delegate { }).Dispose());
    }

    [Fact]
    public void Collection_ExplicitKeyPaths_SubscribeAndDispose_FreesHandles()
    {
        var query = _realm.All<TestNotificationObject>();
        var keyPaths = KeyPathsCollection.Of("StringProperty");

        AssertNoHandleGrowth(() => query.SubscribeForNotifications(delegate { }, keyPaths).Dispose());
    }

    [Fact]
    public void List_ExplicitKeyPaths_SubscribeAndDispose_FreesHandles()
    {
        var list = _realm.Write(() => _realm.Add(new TestNotificationObject())).ListSameType;
        var keyPaths = KeyPathsCollection.Of("StringProperty");

        AssertNoHandleGrowth(() => list.SubscribeForNotifications(delegate { }, keyPaths).Dispose());
    }

    [Fact]
    public void Dictionary_KeyNotifications_SubscribeAndDispose_FreesHandles()
    {
        var dictionary = _realm.Write(() => _realm.Add(new TestNotificationObject())).DictionarySameType;

        AssertNoHandleGrowth(() => dictionary.SubscribeForKeyNotifications(delegate { }).Dispose());
    }

    [Fact]
    public void ExplicitKeyPaths_TokensDisposedAfterRealmClosed_FreesHandles()
    {
        var before = SettledLiveCount();

        IDisposable[] tokens;
        using (var realm = GetRealm(_configuration))
        {
            tokens = SubscribeExplicit(realm, 1_000);
            Assert.True(NotificationGCHandles.LiveCount - before >= 2_000, "Expected two handles per live subscription.");
        }

        // Closing the Realm does not release the tokens; disposing them afterwards must free both handles.
        foreach (var token in tokens)
        {
            token.Dispose();
        }

        var growth = SettledLiveCount() - before;
        Assert.True(growth <= Tolerance, $"Notification GCHandles grew by {growth} after disposing tokens of a closed Realm.");
    }

    [Fact]
    public void ExplicitKeyPaths_TokensFinalized_FreesHandles()
    {
        var before = SettledLiveCount();

        SubscribeAndDropExplicit(_realm, 1_000);

        var growth = SettledLiveCount() - before;
        Assert.True(growth <= Tolerance, $"Notification GCHandles grew by {growth} after finalizing undisposed tokens.");
    }

    // Not inlined, so no reference to the tokens survives in the caller's frame and the GC can finalize them.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SubscribeAndDropExplicit(Realm realm, int count) => SubscribeExplicit(realm, count);

    private static IDisposable[] SubscribeExplicit(Realm realm, int count)
    {
        var query = realm.All<TestNotificationObject>();
        var keyPaths = KeyPathsCollection.Of("StringProperty");

        return Enumerable.Range(0, count)
            .Select(_ => query.SubscribeForNotifications(delegate { }, keyPaths))
            .ToArray();
    }

    private static void AssertNoHandleGrowth(Action subscribeAndUnsubscribe)
    {
        var before = SettledLiveCount();

        for (var i = 0; i < Iterations; i++)
        {
            subscribeAndUnsubscribe();
        }

        var growth = SettledLiveCount() - before;
        Assert.True(growth <= Tolerance, $"Notification GCHandles grew by {growth} over {Iterations} subscriptions.");
    }

    private static long NativeHeapAllocatedBytes()
    {
        SettledLiveCount();
        return (long)mallinfo().uordblks;
    }

#pragma warning disable IDE1006 // Naming Styles: names match bionic's malloc.h

    // Bionic declares every mallinfo field as size_t; uordblks is the number of bytes currently allocated.
    [StructLayout(LayoutKind.Sequential)]
    private struct MallInfo
    {
        public nuint arena;
        public nuint ordblks;
        public nuint smblks;
        public nuint hblks;
        public nuint hblkhd;
        public nuint usmblks;
        public nuint fsmblks;
        public nuint uordblks;
        public nuint fordblks;
        public nuint keepcost;
    }

    [DllImport("libc")]
    private static extern MallInfo mallinfo();

#pragma warning restore IDE1006

    private static long SettledLiveCount()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return NotificationGCHandles.LiveCount;
    }
}
