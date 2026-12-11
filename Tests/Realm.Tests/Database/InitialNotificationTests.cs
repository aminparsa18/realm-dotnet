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
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// The first callback of a subscription must always have <c>null</c> changes, even when core coalesced it
/// with later changes (realm-dotnet#3641).
/// </summary>
/// <remarks>
/// Core pins a new notifier to the subscribing Realm's read version. A commit made on another thread before the
/// first delivery is folded into the first change set, so "subscribe, commit elsewhere, Refresh" makes core
/// deliver a first callback with changes every time. Each scenario runs several times to show that.
/// </remarks>
[Preserve(AllMembers = true)]
public class InitialNotificationTests : RealmInstanceTest
{
    private const int Iterations = 5;

    private CollectionsObject _container = null!;
    private int _step;

    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _container = _realm.Write(() =>
        {
            var container = _realm.Add(new CollectionsObject());
            for (var i = 0; i < 3; i++)
            {
                var obj = new IntPropertyObject { Int = i };
                container.ObjectList.Add(obj);
                container.ObjectSet.Add(obj);
                container.ObjectDict.Add($"k{i}", obj);
                container.Int32List.Add(i);
                container.Int32Set.Add(i);
                container.Int32Dict.Add($"k{i}", i);
            }

            return container;
        });
    }

    [Fact]
    public void Results_Full_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _realm.All<IntPropertyObject>().AsRealmCollection(), Project, KeyPathsCollection.Full);

    [Fact]
    public void Results_Shallow_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _realm.All<IntPropertyObject>().AsRealmCollection(), o => o.Id.ToString(), KeyPathsCollection.Shallow); // Shallow ignores property changes

    [Fact]
    public void Results_ExplicitKeyPaths_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _realm.All<IntPropertyObject>().AsRealmCollection(), Project, KeyPathsCollection.Of("Int"));

    [Fact]
    public void ListOfObjects_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _container.ObjectList.AsRealmCollection(), Project, KeyPathsCollection.Full);

    [Fact]
    public void ListOfPrimitives_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _container.Int32List.AsRealmCollection(), i => i.ToString(), KeyPathsCollection.Full);

    [Fact]
    public void SetOfObjects_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _container.ObjectSet.AsRealmCollection(), Project, KeyPathsCollection.Full);

    [Fact]
    public void SetOfPrimitives_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _container.Int32Set.AsRealmCollection(), i => i.ToString(), KeyPathsCollection.Full);

    [Fact]
    public void DictionaryOfObjects_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _container.ObjectDict.AsRealmCollection(), kvp => $"{kvp.Key}={Project(kvp.Value)}", KeyPathsCollection.Full);

    [Fact]
    public void DictionaryOfPrimitives_FirstCallbackHasNullChanges()
        => AssertCollectionContract(() => _container.Int32Dict.AsRealmCollection(), kvp => $"{kvp.Key}={kvp.Value}", KeyPathsCollection.Full);

    [Fact]
    public void DictionaryKeyNotifications_FirstCallbackHasNullChanges()
    {
        var firstWithChanges = 0;
        var logs = new List<string>();
        var failures = new List<string>();

        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            var recorder = new KeyChangeRecorder<int>(v => v.ToString());
            using (_container.Int32Dict.SubscribeForKeyNotifications(recorder.OnChange))
            {
                ExerciseSubscription();
            }

            Collect(recorder.Log, recorder.Failures, expectedCalls: 3, ref firstWithChanges, logs, failures);
        }

        AssertNoFailures(firstWithChanges, logs, failures);
    }

    [Fact]
    public void Results_SecondSubscriberAfterCoalescedFirstDelivery_GetsNullChanges()
        => AssertSecondSubscriberContract(() => _realm.All<IntPropertyObject>().AsRealmCollection(), Project);

    [Fact]
    public void List_SecondSubscriberAfterCoalescedFirstDelivery_GetsNullChanges()
        => AssertSecondSubscriberContract(() => _container.Int32List.AsRealmCollection(), i => i.ToString());

    [Fact]
    public void DictionaryKeyNotifications_SecondSubscriberAfterCoalescedFirstDelivery_GetsNullChanges()
    {
        var firstWithChanges = 0;
        var logs = new List<string>();
        var failures = new List<string>();

        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            var dictionary = _container.Int32Dict;
            var first = new KeyChangeRecorder<int>(v => v.ToString());
            var second = new KeyChangeRecorder<int>(v => v.ToString());
            using (dictionary.SubscribeForKeyNotifications(first.OnChange))
            {
                CommitOnAnotherThread();
                _realm.Refresh();

                using (dictionary.SubscribeForKeyNotifications(second.OnChange))
                {
                    CommitOnAnotherThread();
                    _realm.Refresh();
                }
            }

            Collect(first.Log, first.Failures, expectedCalls: 2, ref firstWithChanges, logs, failures, "first");
            Collect(second.Log, second.Failures, expectedCalls: 2, ref firstWithChanges, logs, failures, "second");
        }

        AssertNoFailures(firstWithChanges, logs, failures);
    }

    [Fact]
    public void Results_CollectionChanged_BoundMirrorMatchesCollection()
        => AssertCollectionChangedContract(() => _realm.All<IntPropertyObject>().AsRealmCollection(), Project);

    [Fact]
    public void List_CollectionChanged_BoundMirrorMatchesCollection()
        => AssertCollectionChangedContract(() => _container.ObjectList.AsRealmCollection(), Project);

    [Fact]
    public void Set_CollectionChanged_BoundMirrorMatchesCollection()
        => AssertCollectionChangedContract(() => _container.Int32Set.AsRealmCollection(), i => i.ToString());

    [Fact]
    public void Dictionary_CollectionChanged_BoundMirrorMatchesCollection()
        => AssertCollectionChangedContract(() => _container.Int32Dict.AsRealmCollection(), kvp => $"{kvp.Key}={kvp.Value}");

    private static string Project(IntPropertyObject? obj) => obj == null ? "null" : $"{obj.Id}:{obj.Int}";

    private void AssertCollectionContract<T>(Func<IRealmCollection<T>> getCollection, Func<T, string> project, KeyPathsCollection keyPaths)
    {
        var firstWithChanges = 0;
        var logs = new List<string>();
        var failures = new List<string>();

        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            var recorder = new ChangeRecorder<T>(project);
            using (getCollection().SubscribeForNotifications(recorder.OnChange, keyPaths))
            {
                ExerciseSubscription();
            }

            Collect(recorder.Log, recorder.Failures, expectedCalls: 3, ref firstWithChanges, logs, failures);
        }

        AssertNoFailures(firstWithChanges, logs, failures);
    }

    private void AssertSecondSubscriberContract<T>(Func<IRealmCollection<T>> getCollection, Func<T, string> project)
    {
        var firstWithChanges = 0;
        var logs = new List<string>();
        var failures = new List<string>();

        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            // Both callbacks share one cached core subscription because they use the same collection instance.
            var collection = getCollection();
            var first = new ChangeRecorder<T>(project);
            var second = new ChangeRecorder<T>(project);
            using (collection.SubscribeForNotifications(first.OnChange))
            {
                CommitOnAnotherThread();
                _realm.Refresh();

                using (collection.SubscribeForNotifications(second.OnChange))
                {
                    CommitOnAnotherThread();
                    _realm.Refresh();
                }
            }

            Collect(first.Log, first.Failures, expectedCalls: 2, ref firstWithChanges, logs, failures, "first");
            Collect(second.Log, second.Failures, expectedCalls: 2, ref firstWithChanges, logs, failures, "second");
        }

        AssertNoFailures(firstWithChanges, logs, failures);
    }

    private void AssertCollectionChangedContract<T>(Func<IRealmCollection<T>> getCollection, Func<T, string> project)
    {
        var failures = new List<string>();
        var logs = new List<string>();

        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            var collection = getCollection();

            // A bound view enumerates the collection when it binds, then follows CollectionChanged.
            var mirror = Snapshot(collection, project);
            var events = new List<string>();

            void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
            {
                events.Add(e.Action.ToString());
                try
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            for (var k = 0; k < e.NewItems!.Count; k++)
                            {
                                mirror.Insert(e.NewStartingIndex + k, project((T)e.NewItems[k]!));
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            mirror.RemoveRange(e.OldStartingIndex, e.OldItems!.Count);
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            for (var k = 0; k < e.NewItems!.Count; k++)
                            {
                                mirror[e.NewStartingIndex + k] = project((T)e.NewItems[k]!);
                            }

                            break;
                        case NotifyCollectionChangedAction.Move:
                            var moved = mirror.GetRange(e.OldStartingIndex, e.OldItems!.Count);
                            mirror.RemoveRange(e.OldStartingIndex, moved.Count);
                            mirror.InsertRange(e.NewStartingIndex, moved);
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            mirror = Snapshot(collection, project);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    failures.Add($"iteration {iteration}: event {e.Action} threw {ex.GetType().Name}: {ex.Message}");
                }
            }

            collection.CollectionChanged += OnCollectionChanged;
            try
            {
                CommitOnAnotherThread();
                _realm.Refresh();
                Compare(iteration, "after first delivery");

                CommitOnAnotherThread();
                _realm.Refresh();
                Compare(iteration, "after second delivery");
            }
            finally
            {
                collection.CollectionChanged -= OnCollectionChanged;
            }

            logs.Add($"#{iteration}: [{string.Join(", ", events)}]");

            void Compare(int i, string when)
            {
                var actual = Snapshot(collection, project);
                if (!mirror.SequenceEqual(actual))
                {
                    failures.Add($"iteration {i} {when}: mirror [{string.Join(", ", mirror)}] != collection [{string.Join(", ", actual)}]");
                }
            }
        }

        Assert.True(failures.Count == 0, $"{string.Join("; ", failures)}\nEvents: {string.Join(" ", logs)}");
    }

    /// <summary>
    /// Commits on another thread after subscribing and before any delivery (the coalescing case), then again,
    /// then writes on this thread.
    /// </summary>
    private void ExerciseSubscription()
    {
        CommitOnAnotherThread();
        _realm.Refresh();

        CommitOnAnotherThread();
        _realm.Refresh();

        var step = ++_step;
        _realm.Write(() => Mutate(_realm, step));
        _realm.Refresh();
    }

    private void CommitOnAnotherThread()
    {
        var step = ++_step;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var realm = Realm.GetInstance(_configuration);
                realm.Write(() => Mutate(realm, step));
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });

        thread.Start();
        thread.Join();

        if (error != null)
        {
            throw new InvalidOperationException("Write on the background thread failed.", error);
        }
    }

    /// <summary>
    /// Inserts, deletes and modifies elements of every collection under test.
    /// </summary>
    private static void Mutate(Realm realm, int step)
    {
        var container = realm.All<CollectionsObject>().Single();

        var victim = realm.All<IntPropertyObject>().OrderBy(o => o.Int).First();
        realm.Remove(victim);

        var added = new IntPropertyObject { Int = 100 + step };
        container.ObjectList.Insert(0, added);
        container.ObjectSet.Add(added);
        container.ObjectDict[$"n{step}"] = added;

        realm.All<IntPropertyObject>().OrderBy(o => o.Int).First().Int += 1000;

        container.Int32List.Insert(0, 100 + step);
        container.Int32List.RemoveAt(container.Int32List.Count - 1);
        container.Int32List[1] = -step;

        container.Int32Set.Remove(container.Int32Set.Min());
        container.Int32Set.Add(100 + step);

        container.Int32Dict.Remove(container.Int32Dict.Keys.OrderBy(k => k, StringComparer.Ordinal).First());
        container.Int32Dict[$"n{step}"] = step;
        container.Int32Dict[container.Int32Dict.Keys.OrderBy(k => k, StringComparer.Ordinal).Last()] = -step;
    }

    private static void Collect(List<string> log, List<string> recorderFailures, int expectedCalls, ref int firstWithChanges,
        List<string> logs, List<string> failures, string? name = null)
    {
        var label = name == null ? $"#{logs.Count}" : $"#{logs.Count} {name}";
        logs.Add($"{label}: [{string.Join(", ", log)}]");

        if (log.Count > 0 && log[0] != "null")
        {
            firstWithChanges++;
        }

        if (log.Count != expectedCalls)
        {
            failures.Add($"{label}: expected {expectedCalls} callbacks, got {log.Count}");
        }

        failures.AddRange(recorderFailures.Select(f => $"{label}: {f}"));
    }

    private static void AssertNoFailures(int firstWithChanges, List<string> logs, List<string> failures)
    {
        Assert.True(firstWithChanges == 0 && failures.Count == 0,
            $"First callback had changes in {firstWithChanges}/{logs.Count} subscriptions. " +
            $"Failures: {string.Join("; ", failures)}\nCallbacks: {string.Join(" ", logs)}");
    }

    private static List<string> Snapshot<T>(IEnumerable<T> collection, Func<T, string> project)
    {
        var result = new List<string>();
        foreach (var item in collection)
        {
            result.Add(project(item));
        }

        return result;
    }

    private static string Describe(ChangeSet? changes)
    {
        if (changes == null)
        {
            return "null";
        }

        return $"{{ins [{string.Join(",", changes.InsertedIndices)}] del [{string.Join(",", changes.DeletedIndices)}] " +
               $"mod [{string.Join(",", changes.NewModifiedIndices)}]{(changes.IsCleared ? " cleared" : string.Empty)}}}";
    }

    /// <summary>
    /// Mirrors the upstream reporter's handler: populate on <c>null</c>, otherwise apply the delta.
    /// After every callback the mirror must equal the collection.
    /// </summary>
    private sealed class ChangeRecorder<T>
    {
        private readonly Func<T, string> _project;
        private List<string>? _mirror;

        public ChangeRecorder(Func<T, string> project)
        {
            _project = project;
        }

        public List<string> Log { get; } = new();

        public List<string> Failures { get; } = new();

        public void OnChange(IRealmCollection<T> sender, ChangeSet? changes)
        {
            Log.Add(Describe(changes));
            try
            {
                if (changes == null)
                {
                    _mirror = Snapshot(sender, _project);
                }
                else
                {
                    // Without an initial population the handler starts from an empty state, as the reporter's did.
                    _mirror ??= new List<string>();
                    if (changes.IsCleared)
                    {
                        _mirror.Clear();
                    }
                    else
                    {
                        foreach (var i in changes.DeletedIndices.OrderByDescending(i => i))
                        {
                            _mirror.RemoveAt(i);
                        }
                    }

                    foreach (var i in changes.InsertedIndices.OrderBy(i => i))
                    {
                        _mirror.Insert(i, _project(sender[i]));
                    }

                    foreach (var i in changes.NewModifiedIndices)
                    {
                        _mirror[i] = _project(sender[i]);
                    }
                }

                var actual = Snapshot(sender, _project);
                if (!_mirror.SequenceEqual(actual))
                {
                    Failures.Add($"after callback {Log.Count} mirror [{string.Join(", ", _mirror)}] != collection [{string.Join(", ", actual)}]");
                }
            }
            catch (Exception ex)
            {
                Failures.Add($"callback {Log.Count} threw {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    private sealed class KeyChangeRecorder<TValue>
    {
        private readonly Func<TValue, string> _project;
        private Dictionary<string, string>? _mirror;

        public KeyChangeRecorder(Func<TValue, string> project)
        {
            _project = project;
        }

        public List<string> Log { get; } = new();

        public List<string> Failures { get; } = new();

        public void OnChange(IDictionary<string, TValue> sender, DictionaryChangeSet? changes)
        {
            Log.Add(changes == null
                ? "null"
                : $"{{ins [{string.Join(",", changes.InsertedKeys)}] del [{string.Join(",", changes.DeletedKeys)}] mod [{string.Join(",", changes.ModifiedKeys)}]}}");
            try
            {
                if (changes == null)
                {
                    _mirror = sender.ToDictionary(kvp => kvp.Key, kvp => _project(kvp.Value));
                }
                else
                {
                    _mirror ??= new Dictionary<string, string>();
                    foreach (var key in changes.DeletedKeys)
                    {
                        if (!_mirror.Remove(key))
                        {
                            Failures.Add($"callback {Log.Count} deleted unknown key {key}");
                        }
                    }

                    foreach (var key in changes.InsertedKeys)
                    {
                        _mirror.Add(key, _project(sender[key]));
                    }

                    foreach (var key in changes.ModifiedKeys)
                    {
                        if (!_mirror.ContainsKey(key))
                        {
                            Failures.Add($"callback {Log.Count} modified unknown key {key}");
                        }

                        _mirror[key] = _project(sender[key]);
                    }
                }

                var actual = sender.ToDictionary(kvp => kvp.Key, kvp => _project(kvp.Value));
                if (_mirror.Count != actual.Count || _mirror.Any(kvp => !actual.TryGetValue(kvp.Key, out var v) || v != kvp.Value))
                {
                    Failures.Add($"after callback {Log.Count} mirror {{{string.Join(", ", _mirror.OrderBy(k => k.Key, StringComparer.Ordinal))}}} != dictionary {{{string.Join(", ", actual.OrderBy(k => k.Key, StringComparer.Ordinal))}}}");
                }
            }
            catch (Exception ex)
            {
                Failures.Add($"callback {Log.Count} threw {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
