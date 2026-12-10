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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Realms.Helpers;
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// Exceptions thrown by notification handlers run inside callbacks invoked from native code. They must not unwind
/// through the native frames (that aborts the process); they are caught, the remaining subscribers still run, and the
/// exception is handed to <see cref="CallbackExceptions"/> to be rethrown outside the native frame (realm-dotnet#2626).
/// These tests replace the rethrow with a recorder so the test process survives.
/// </summary>
[Preserve(AllMembers = true)]
public class NotificationCallbackExceptionTests : RealmInstanceTest
{
    private readonly List<Exception> _reported = new();
    private Action<Exception> _originalHandler = null!;

    protected override void CustomSetUp()
    {
        base.CustomSetUp();
        _originalHandler = CallbackExceptions.Handler;
        CallbackExceptions.Handler = _reported.Add;
    }

    protected override void CustomTearDown()
    {
        CallbackExceptions.Handler = _originalHandler;
        base.CustomTearDown();
    }

    [Fact]
    public void ListSubscription_WhenCallbackThrows_ReportsAndStillNotifiesOtherSubscribers()
    {
        var container = _realm.Write(() => _realm.Add(new OrderedContainer()));
        var thrown = new InvalidOperationException("thrown from list callback");
        var secondCalls = 0;
        var resultsCalls = 0;

        using var first = container.Items.SubscribeForNotifications((_, changes) =>
        {
            if (changes != null)
            {
                throw thrown;
            }
        });
        using var second = container.Items.SubscribeForNotifications((_, changes) =>
        {
            if (changes != null)
            {
                secondCalls++;
            }
        });
        using var results = _realm.All<OrderedObject>().SubscribeForNotifications((_, changes) =>
        {
            if (changes != null)
            {
                resultsCalls++;
            }
        });
        _realm.Refresh();

        _realm.Write(() => container.Items.Add(new OrderedObject()));
        _realm.Refresh();

        Assert.Same(thrown, Assert.Single(_reported));
        Assert.Equal(1, secondCalls);
        Assert.Equal(1, resultsCalls);
        AssertRealmStillUsable();

        // Notifications keep being delivered after the exception.
        _realm.Write(() => container.Items.Add(new OrderedObject()));
        _realm.Refresh();
        Assert.Equal(2, _reported.Count);
        Assert.Equal(2, secondCalls);
    }

    [Fact]
    public void DictionarySubscription_WhenCallbackThrows_ReportsAndStillNotifiesOtherSubscribers()
    {
        var container = _realm.Write(() => _realm.Add(new OrderedContainer()));
        var thrown = new InvalidOperationException("thrown from dictionary callback");
        var secondCalls = 0;

        using var first = container.ItemsDictionary.SubscribeForKeyNotifications((_, changes) =>
        {
            if (changes != null)
            {
                throw thrown;
            }
        });
        using var second = container.ItemsDictionary.SubscribeForKeyNotifications((_, changes) =>
        {
            if (changes != null)
            {
                secondCalls++;
            }
        });
        _realm.Refresh();

        _realm.Write(() => container.ItemsDictionary.Add("a", new OrderedObject()));
        _realm.Refresh();

        Assert.Same(thrown, Assert.Single(_reported));
        Assert.Equal(1, secondCalls);
        AssertRealmStillUsable();
    }

    [Fact]
    public void RealmChanged_WhenHandlerThrows_Reports()
    {
        var thrown = new InvalidOperationException("thrown from RealmChanged");
        _realm.RealmChanged += (_, _) => throw thrown;

        _realm.Write(() => _realm.Add(new Person()));

        Assert.Same(thrown, Assert.Single(_reported));
        Assert.Equal(1, _realm.All<Person>().Count());
    }

    [Fact]
    public void PropertyChanged_WhenHandlerThrowsForOneProperty_ReportsAndRaisesTheOthers()
    {
        var obj = _realm.Write(() => _realm.Add(new TestNotificationObject()));
        var thrown = new InvalidOperationException("thrown from PropertyChanged");
        var raised = new List<string?>();

        obj.PropertyChanged += (_, e) =>
        {
            raised.Add(e.PropertyName);
            if (e.PropertyName == nameof(TestNotificationObject.StringProperty))
            {
                throw thrown;
            }
        };

        _realm.Write(() =>
        {
            obj.StringProperty = "foo";
            obj.IntProperty = 5;
        });
        _realm.Refresh();

        Assert.Same(thrown, Assert.Single(_reported));
        Assert.Contains(nameof(TestNotificationObject.StringProperty), raised);
        Assert.Contains(nameof(TestNotificationObject.IntProperty), raised);
        AssertRealmStillUsable();
    }

    [Fact]
    public void CollectionChanged_WhenHandlerThrows_Reports()
    {
        var container = _realm.Write(() => _realm.Add(new OrderedContainer()));
        var collection = container.Items.AsRealmCollection();
        var thrown = new InvalidOperationException("thrown from CollectionChanged");
        collection.CollectionChanged += (_, _) => throw thrown;
        _realm.Refresh();

        _realm.Write(() => container.Items.Add(new OrderedObject()));
        _realm.Refresh();

        Assert.Same(thrown, Assert.Single(_reported));
        AssertRealmStillUsable();
    }

    [Fact]
    public void DefaultHandler_RethrowsOnSynchronizationContextWithOriginalStackTrace()
    {
        var context = new CapturingSynchronizationContext();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            Exception thrown;
            try
            {
                throw new InvalidOperationException("original");
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            // The real handler must not throw inline (that would be inside the native frame).
            _originalHandler(thrown);

            var (callback, state) = Assert.Single(context.Posts);
            var rethrown = Assert.Throws<InvalidOperationException>(() => callback(state));
            Assert.Same(thrown, rethrown);
            Assert.Contains(nameof(DefaultHandler_RethrowsOnSynchronizationContextWithOriginalStackTrace), rethrown.StackTrace, StringComparison.Ordinal);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    private void AssertRealmStillUsable()
    {
        var before = _realm.All<Person>().Count();
        _realm.Write(() => _realm.Add(new Person { FirstName = "after" }));
        Assert.Equal(before + 1, _realm.All<Person>().Count());
        Assert.Single(_realm.All<Person>().Where(p => p.FirstName == "after"));
    }

    private sealed class CapturingSynchronizationContext : SynchronizationContext
    {
        public List<(SendOrPostCallback Callback, object? State)> Posts { get; } = new();

        public override void Post(SendOrPostCallback d, object? state) => Posts.Add((d, state));
    }
}
