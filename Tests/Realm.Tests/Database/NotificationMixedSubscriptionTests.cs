using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// Regression tests for realm-dotnet#3613: a <c>CollectionChanged</c>/<c>PropertyChanged</c> subscription (shallow)
/// must not see modifications of the objects in the collection when another subscription on the same collection
/// (full or key-path based) does want them.
/// </summary>
[Preserve(AllMembers = true)]
public class NotificationMixedSubscriptionTests : RealmInstanceTest
{
    public enum CollectionKind
    {
        List,
        Set,
        Dictionary,
        Results,
    }

    public enum ExtraSubscription
    {
        None,
        Full,
        Explicit,
        FullTwice,
    }

    public static IEnumerable<object[]> Cells()
    {
        foreach (var kind in Enum.GetValues<CollectionKind>())
        {
            foreach (var extra in Enum.GetValues<ExtraSubscription>())
            {
                yield return new object[] { kind, extra, false };
                if (extra != ExtraSubscription.None)
                {
                    yield return new object[] { kind, extra, true };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void ModifyingContainedObject_RaisesNoCollectionChanged(CollectionKind kind, ExtraSubscription extra, bool extraFirst)
    {
        var holder = _realm.Write(() =>
        {
            var h = _realm.Add(new CollectionsObject());
            for (var i = 0; i < 5; i++)
            {
                var item = new IntPropertyObject { Int = i };
                h.ObjectList.Add(item);
                h.ObjectSet.Add(item);
                h.ObjectDict[$"k{i}"] = item;
            }

            return h;
        });

        switch (kind)
        {
            case CollectionKind.List:
                Run(holder.ObjectList.AsRealmCollection(), () => holder.ObjectList[2].Int = 999, kind, extra, extraFirst);
                break;
            case CollectionKind.Set:
                Run(holder.ObjectSet.AsRealmCollection(), () => holder.ObjectSet.First().Int = 999, kind, extra, extraFirst);
                break;
            case CollectionKind.Dictionary:
                Run(holder.ObjectDict.AsRealmCollection(), () => holder.ObjectDict["k2"]!.Int = 999, kind, extra, extraFirst);
                break;
            case CollectionKind.Results:
                Run(_realm.All<IntPropertyObject>().AsRealmCollection(), () => _realm.All<IntPropertyObject>().First().Int = 999, kind, extra, extraFirst);
                break;
        }
    }

    private void Run<T>(IRealmCollection<T> collection, Action modify, CollectionKind kind, ExtraSubscription extra, bool extraFirst)
    {
        var collectionChanged = new List<NotifyCollectionChangedEventArgs>();
        var propertyChanged = new List<string>();
        var extras = new List<List<ChangeSet?>>();
        var tokens = new List<IDisposable>();

        void SubscribeExtras()
        {
            var count = extra switch
            {
                ExtraSubscription.None => 0,
                ExtraSubscription.FullTwice => 2,
                _ => 1,
            };

            for (var i = 0; i < count; i++)
            {
                var calls = new List<ChangeSet?>();
                extras.Add(calls);
                NotificationCallbackDelegate<T> callback = (_, changes) => calls.Add(changes);
                tokens.Add(extra == ExtraSubscription.Explicit
                    ? collection.SubscribeForNotifications(callback, KeyPathsCollection.Of("Int"))
                    : collection.SubscribeForNotifications(callback));
            }
        }

        void SubscribeShallow()
        {
            var notifier = (INotifyCollectionChanged)collection;
            notifier.CollectionChanged += (_, e) => collectionChanged.Add(e);
            ((System.ComponentModel.INotifyPropertyChanged)collection).PropertyChanged += (_, e) => propertyChanged.Add(e.PropertyName!);
        }

        if (extraFirst)
        {
            SubscribeExtras();
            SubscribeShallow();
        }
        else
        {
            SubscribeShallow();
            SubscribeExtras();
        }

        using var guard = new CompositeDisposable(tokens);

        _realm.Refresh();

        // #3641 contract: the first callback of every subscription has null changes.
        foreach (var calls in extras)
        {
            Assert.True(calls.Count >= 1, "No initial callback was delivered");
            Assert.Null(calls[0]);
            calls.Clear();
        }

        collectionChanged.Clear();
        propertyChanged.Clear();

        _realm.Write(modify);
        _realm.Refresh();

        var description = $"[3613] {kind} extra={extra} extraFirst={extraFirst}: " +
            $"CollectionChanged=[{string.Join(",", collectionChanged.Select(e => e.Action))}] " +
            $"PropertyChanged=[{string.Join(",", propertyChanged)}] " +
            $"extras=[{string.Join(" | ", extras.Select(c => string.Join(";", c.Select(Describe))))}]";
        Console.WriteLine(description);

        Assert.True(collectionChanged.Count == 0, description);
        Assert.True(propertyChanged.Count == 0, description);

        foreach (var calls in extras)
        {
            Assert.True(calls.Count == 1 && calls[0] != null && calls[0]!.ModifiedIndices.Length == 1, description);
        }
    }

    private static string Describe(ChangeSet? changes) => changes == null
        ? "null"
        : $"mod={string.Join("/", changes.ModifiedIndices)} ins={string.Join("/", changes.InsertedIndices)} del={string.Join("/", changes.DeletedIndices)}";

    private sealed class CompositeDisposable : IDisposable
    {
        private readonly List<IDisposable> _items;

        public CompositeDisposable(List<IDisposable> items) => _items = items;

        public void Dispose()
        {
            foreach (var item in _items)
            {
                item.Dispose();
            }
        }
    }
}
