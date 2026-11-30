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

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class DynamicRelationshipTests : RealmInstanceTest
{
    private const string BilbosName = "Bilbo Fleabaggins";
    private const string EarlsName = "Earl Yippington III";
    private const string PipilottasName = "Pipilotta";
    private const string MaggiesName = "Maggie Mongrel";

    private void RunTestInAllModes(Action<Realm> test)
    {
        foreach (var isDynamic in new[] { true, false })
        {
            var config = new RealmConfiguration(Guid.NewGuid().ToString())
            {
                Schema = new[] { typeof(DynamicOwner), typeof(DynamicDog) },
                IsDynamic = isDynamic
            };

            using var realm = GetRealm(config);
            realm.Write(() =>
            {
                var ownerTim = (IRealmObject)realm.DynamicApi.CreateObject(nameof(DynamicOwner));
                ownerTim.DynamicApi.Set(nameof(DynamicOwner.Name), "Tim");

                var dogBilbo = (IRealmObject)realm.DynamicApi.CreateObject(nameof(DynamicDog));
                dogBilbo.DynamicApi.Set(nameof(DynamicDog.Name), BilbosName);
                dogBilbo.DynamicApi.Set(nameof(DynamicDog.Color), "Black");

                ownerTim.DynamicApi.Set(nameof(DynamicOwner.TopDog), RealmValue.Object(dogBilbo));  // set a one-one relationship
                GetDogs(ownerTim).Add(dogBilbo);
                GetDogsDict(ownerTim).Add(BilbosName, dogBilbo);
                GetTagsDict(ownerTim).Add(BilbosName, "great");
                ownerTim.DynamicApi.GetSet<IRealmObject>(nameof(DynamicOwner.DogsSet)).Add(dogBilbo);
                ownerTim.DynamicApi.GetSet<string>(nameof(DynamicOwner.TagsSet)).Add("responsible");

                var dogEarl = (IRealmObject)realm.DynamicApi.CreateObject(nameof(DynamicDog));
                dogEarl.DynamicApi.Set(nameof(DynamicDog.Name), EarlsName);
                dogEarl.DynamicApi.Set(nameof(DynamicDog.Color), "White");

                GetDogs(ownerTim).Add(dogEarl);
                GetDogsDict(ownerTim).Add(EarlsName, dogEarl);
                GetTagsDict(ownerTim).Add(EarlsName, "playful");
                ownerTim.DynamicApi.GetSet<IRealmObject>(nameof(DynamicOwner.DogsSet)).Add(dogEarl);
                ownerTim.DynamicApi.GetSet<string>(nameof(DynamicOwner.TagsSet)).Add("coffee lover");

                // lonely people and dogs
                var ownerDani = realm.DynamicApi.CreateObject(nameof(DynamicOwner));
                ownerDani.DynamicApi.Set(nameof(DynamicOwner.Name), "Dani");  // the dog-less

                var dogMaggie = realm.DynamicApi.CreateObject(nameof(DynamicDog));  // will remain unassigned
                dogMaggie.DynamicApi.Set(nameof(DynamicDog.Name), MaggiesName);
                dogMaggie.DynamicApi.Set(nameof(DynamicDog.Color), "Grey");
            });

            test(realm);
        }
    }

    private void RunDynamicTestInAllModes(Action<Realm> test)
    {
        RunTestInAllModes(test);
    }

    private static IRealmObject FindOwner(Realm realm, string name = "Tim")
        => realm.DynamicApi.All(nameof(DynamicOwner)).ToArray().Single(o => o.DynamicApi.Get<string>(nameof(DynamicOwner.Name)) == name);

    private static IRealmObject FindDog(Realm realm, string name = MaggiesName)
        => realm.DynamicApi.All(nameof(DynamicDog)).ToArray().Single(o => o.DynamicApi.Get<string>(nameof(DynamicDog.Name)) == name);

    private static IList<IRealmObject> GetDogs(IRealmObject owner)
        => owner.DynamicApi.GetList<IRealmObject>(nameof(DynamicOwner.Dogs));

    private static IDictionary<string, IRealmObject?> GetDogsDict(IRealmObject owner)
        => owner.DynamicApi.GetDictionary<IRealmObject?>(nameof(DynamicOwner.DogsDictionary));

    private static ISet<IRealmObject> GetDogsSet(IRealmObject owner)
        => owner.DynamicApi.GetSet<IRealmObject>(nameof(DynamicOwner.DogsSet));

    private static IList<string> GetTags(IRealmObject owner)
        => owner.DynamicApi.GetList<string>(nameof(DynamicOwner.Tags));

    private static IDictionary<string, string?> GetTagsDict(IRealmObject owner)
        => owner.DynamicApi.GetDictionary<string?>(nameof(DynamicOwner.TagsDictionary));

    private static ISet<string> GetTagsSet(IRealmObject owner)
        => owner.DynamicApi.GetSet<string>(nameof(DynamicOwner.TagsSet));

    [Fact]
    public void TimHasATopDog()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            Assert.Equal(BilbosName, tim.DynamicApi.Get<IRealmObject>(nameof(DynamicOwner.TopDog)).DynamicApi.Get<string>(nameof(DynamicDog.Name)));
        });
    }

    [Fact]
    public void TimHasATopDog_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            Assert.Equal(BilbosName, tim.TopDog.Name);
        });
    }

    [Fact]
    public void TimHasTwoIterableDogs()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var dogNames = new List<string>();

            //// using foreach here is deliberately testing that syntax
            foreach (var dog in GetDogs(tim))
            {
                dogNames.Add(dog.DynamicApi.Get<string>(nameof(DynamicDog.Name)));
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
        });
    }

    [Fact]
    public void TimHasTwoIterableDogs_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            var dogNames = new List<string>();

            //// using foreach here is deliberately testing that syntax
            foreach (var dog in tim.Dogs)
            {
                dogNames.Add(dog!.Name);
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
        });
    }

    [Fact]
    public void TimHasTwoIterableDogsListed()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var dogNames = new List<string>();
            var dogList = GetDogs(tim).ToList();  // this used to crash - issue 299
            foreach (var dog in dogList)
            {
                dogNames.Add(dog.DynamicApi.Get<string>(nameof(DynamicDog.Name)));
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
        });
    }

    /// <summary>
    /// Check if ToList can be invoked on a related RealmResults.
    /// </summary>
    [Fact]
    public void TimHasTwoIterableDogsListed_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            var dogNames = new List<string>();
            var dogList = Enumerable.ToList<dynamic>(tim.Dogs);  // this used to crash - issue 299
            foreach (var dog in dogList)
            {
                dogNames.Add(dog!.Name);
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
        });
    }

    [Fact]
    public void TimRetiredHisTopDog()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            realm.Write(() =>
            {
                tim.DynamicApi.Set(nameof(DynamicOwner.TopDog), RealmValue.Null);
            });

            var tim2 = FindOwner(realm);
            Assert.Null(tim2.DynamicApi.Get<IRealmObject>(nameof(DynamicOwner.TopDog)));  // the dog departure was saved
        });
    }

    [Fact]
    public void TimRetiredHisTopDog_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            realm.Write(() =>
            {
                tim.TopDog = null;
            });

            dynamic tim2 = FindOwner(realm);
            Assert.Null(tim2.TopDog);  // the dog departure was saved
        });
    }

    [Fact]
    public void TimAddsADogLater()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            Assert.Equal(2, GetDogs(tim).Count);

            realm.Write(() =>
            {
                var maggie = FindDog(realm);
                GetDogs(tim).Add(maggie);
            });

            var tim2 = FindOwner(realm);
            Assert.Equal(3, GetDogs(tim2).Count);
            Assert.Equal(MaggiesName, GetDogs(tim2)[2].DynamicApi.Get<string>(nameof(DynamicDog.Name)));
        });
    }

    [Fact]
    public void TimAddsADogLater_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            Assert.Equal(2, tim.Dogs.Count);

            realm.Write(() =>
            {
                dynamic maggie = FindDog(realm);
                tim.Dogs.Add(maggie);
            });

            dynamic tim2 = FindOwner(realm);
            Assert.Equal(3, tim2.Dogs.Count);
            Assert.Equal(MaggiesName, tim2.Dogs[2].Name);
        });
    }

    [Fact]
    public void TimAddsADogByInsert()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            Assert.Equal(2, GetDogs(tim).Count);

            realm.Write(() =>
            {
                var maggie = FindDog(realm);
                GetDogs(tim).Insert(1, maggie);
            });

            var tim2 = FindOwner(realm);
            Assert.Equal(3, GetDogs(tim2).Count);
            Assert.Equal(MaggiesName, GetDogs(tim2)[1].DynamicApi.Get<string>(nameof(DynamicDog.Name)));
            Assert.Equal(EarlsName, GetDogs(tim2)[2].DynamicApi.Get<string>(nameof(DynamicDog.Name)));
        });
    }

    [Fact]
    public void TimAddsADogByInsert_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            Assert.Equal(2, tim.Dogs.Count);

            realm.Write(() =>
            {
                dynamic maggie = FindDog(realm);
                tim.Dogs.Insert(1, maggie);
            });

            dynamic tim2 = FindOwner(realm);
            Assert.Equal(3, tim2.Dogs.Count);
            Assert.Equal(MaggiesName, tim2.Dogs[1].Name);
            Assert.Equal(EarlsName, tim2.Dogs[2].Name);
        });
    }

    [Fact]
    public void TimLosesHisDogsByOrder()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var timsDogs = GetDogs(tim);
            Assert.Equal(2, timsDogs.Count);

            realm.Write(() =>
            {
                timsDogs.RemoveAt(0);
            });

            var tim2 = FindOwner(realm);
            Assert.Equal(1, timsDogs.Count);
            Assert.Equal(1, GetDogs(tim2).Count);
            Assert.Equal(EarlsName, GetDogs(tim2)[0].DynamicApi.Get<string>(nameof(DynamicDog.Name)));

            realm.Write(() =>
            {
                timsDogs.RemoveAt(0);
            });

            var tim3 = FindOwner(realm);
            Assert.Equal(0, timsDogs.Count);
            Assert.Equal(0, GetDogs(tim2).Count);
            Assert.Equal(0, GetDogs(tim3).Count); // reloaded object has same empty related set
        });
    }

    [Fact]
    public void TimLosesHisDogsByOrder_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            Assert.Equal(2, tim.Dogs.Count);

            realm.Write(() =>
            {
                tim.Dogs.RemoveAt(0);
            });

            dynamic tim2 = FindOwner(realm);
            Assert.Equal(1, tim2.Dogs.Count);
            Assert.Equal(EarlsName, tim2.Dogs[0].Name);

            realm.Write(() =>
            {
                tim.Dogs.RemoveAt(0);
            });

            dynamic tim3 = FindOwner(realm);
            Assert.Equal(0, tim2.Dogs.Count);
            Assert.Equal(0, tim3.Dogs.Count); // reloaded object has same empty related set
        });
    }

    [Fact]
    public void TimLosesHisDogsInOneClear()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var timsDogs = GetDogs(tim);
            Assert.Equal(2, timsDogs.Count);
            realm.Write(() =>
            {
                timsDogs.Clear();
            });

            var tim2 = FindOwner(realm);
            Assert.Equal(0, timsDogs.Count);
            Assert.Equal(0, GetDogs(tim2).Count);
        });
    }

    [Fact]
    public void TimLosesHisDogsInOneClear_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            Assert.Equal(2, tim.Dogs.Count);
            realm.Write(() =>
            {
                tim.Dogs.Clear();
            });

            dynamic tim2 = FindOwner(realm);
            Assert.Equal(0, tim2.Dogs.Count);
        });
    }

    [Fact]
    public void TimLosesBilbo()
    {
        RunTestInAllModes(realm =>
        {
            var bilbo = FindDog(realm, BilbosName);
            var tim = FindOwner(realm);
            var timsDogs = GetDogs(tim);
            Assert.Equal(2, timsDogs.Count);

            realm.Write(() =>
            {
                timsDogs.Remove(bilbo);
            });

            var tim2 = FindOwner(realm);
            Assert.Equal(1, timsDogs.Count);
            Assert.Equal(EarlsName, timsDogs[0].DynamicApi.Get<string>(nameof(DynamicDog.Name)));
            Assert.Equal(1, GetDogs(tim2).Count);
            Assert.Equal(EarlsName, GetDogs(tim2)[0].DynamicApi.Get<string>(nameof(DynamicDog.Name)));
        });
    }

    [Fact]
    public void TimLosesBilbo_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic bilbo = FindDog(realm, BilbosName);
            dynamic tim = FindOwner(realm);
            Assert.Equal(2, tim.Dogs.Count);

            realm.Write(() =>
            {
                tim.Dogs.Remove(bilbo);
            });

            dynamic tim2 = FindOwner(realm);
            Assert.Equal(1, tim2.Dogs.Count);
            Assert.Equal(EarlsName, tim2.Dogs[0].Name);
        });
    }

    [Fact]
    public void DaniHasNoTopDog()
    {
        RunTestInAllModes(realm =>
        {
            var dani = FindOwner(realm, "Dani");
            Assert.Null(dani.DynamicApi.Get<IRealmObject>(nameof(DynamicOwner.TopDog)));
        });
    }

    [Fact]
    public void DaniHasNoTopDog_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic dani = FindOwner(realm, "Dani");
            Assert.Null(dani.TopDog);
        });
    }

    [Fact]
    public void DaniHasNoDogs()
    {
        RunTestInAllModes(realm =>
        {
            var dani = FindOwner(realm, "Dani");
            Assert.Equal(0, GetDogs(dani).Count);
            var dogsIterated = 0;
            foreach (var d in GetDogs(dani))
            {
                dogsIterated++;
            }

            Assert.Equal(0, dogsIterated);
        });
    }

    [Fact]
    public void DaniHasNoDogs_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic dani = FindOwner(realm, "Dani");
            Assert.Equal(0, dani.Dogs.Count);  // ToMany relationships always return a RealmList
            var dogsIterated = 0;
            foreach (var d in dani.Dogs)
            {
                dogsIterated++;
            }

            Assert.Equal(0, dogsIterated);
        });
    }

    [Fact]
    public void TestExceptionsFromEmptyListOutOfRange()
    {
        RunTestInAllModes(realm =>
        {
            var dani = FindOwner(realm, "Dani");
            Assert.Throws<ArgumentOutOfRangeException>(() => GetDogs(dani).RemoveAt(0));

            var bilbo = FindDog(realm, BilbosName);
            Assert.Throws<ArgumentOutOfRangeException>(() => GetDogs(dani).Insert(-1, bilbo));
            Assert.Throws<ArgumentOutOfRangeException>(() => GetDogs(dani).Insert(1, bilbo));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = GetDogs(dani)[0]);
        });
    }

    [Fact]
    public void TestExceptionsFromEmptyListOutOfRange_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic dani = FindOwner(realm, "Dani");
            Assert.Throws<ArgumentOutOfRangeException>(() => { dani.Dogs.RemoveAt(0); });

            dynamic bilbo = FindDog(realm, BilbosName);
            Assert.Throws<ArgumentOutOfRangeException>(() => { dani.Dogs.Insert(-1, bilbo); });
            Assert.Throws<ArgumentOutOfRangeException>(() => { dani.Dogs.Insert(1, bilbo); });
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = dani.Dogs[0]);
        });
    }

    [Fact]
    public void TestExceptionsFromIteratingEmptyList()
    {
        RunTestInAllModes(realm =>
        {
            var dani = FindOwner(realm, "Dani");
            var iter = GetDogs(dani).GetEnumerator();
            Assert.NotNull((object)iter);

            var movedOnToFirstItem = iter.MoveNext();
            Assert.False(movedOnToFirstItem);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = iter.Current);
        });
    }

    [Fact]
    public void TestExceptionsFromIteratingEmptyList_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic dani = FindOwner(realm, "Dani");
            var iter = dani.Dogs.GetEnumerator();
            Assert.NotNull((object)iter);

            var movedOnToFirstItem = iter.MoveNext();
            Assert.False(movedOnToFirstItem);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = iter.Current);
        });
    }

    [Fact]
    public void TestExceptionsFromTimsDogsOutOfRange()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var timsDogs = GetDogs(tim);
            Assert.Throws<ArgumentOutOfRangeException>(() => timsDogs.RemoveAt(4));
            var bilbo = FindDog(realm, BilbosName);

            Assert.Throws<ArgumentOutOfRangeException>(() => timsDogs.Insert(-1, bilbo));
            Assert.Throws<ArgumentOutOfRangeException>(() => timsDogs.Insert(3, bilbo));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = timsDogs[99]);
        });
    }

    [Fact]
    public void TestExceptionsFromTimsDogsOutOfRange_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            Assert.Throws<ArgumentOutOfRangeException>(() => { tim.Dogs.RemoveAt(4); });
            dynamic bilbo = FindDog(realm, BilbosName);

            Assert.Throws<ArgumentOutOfRangeException>(() => { tim.Dogs.Insert(-1, bilbo); });
            Assert.Throws<ArgumentOutOfRangeException>(() => { tim.Dogs.Insert(3, bilbo); });
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = tim.Dogs[99]);
        });
    }

    [Fact]
    public void Backlinks()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            foreach (var dog in GetDogs(tim))
            {
                var owners = dog.DynamicApi.GetBacklinks(nameof(DynamicDog.Owners));
                AssertEx.Equivalent(new[] { tim }, owners);
            }

            var dani = FindOwner(realm, "Dani");
            var maggie = FindDog(realm);
            var maggiesOwners = maggie.DynamicApi.GetBacklinks(nameof(DynamicDog.Owners));
            Assert.Empty(maggiesOwners);

            realm.Write(() =>
            {
                GetDogs(dani).Add(maggie);
            });

            AssertEx.Equivalent(new[] { dani }, maggiesOwners);
        });
    }

    [Fact]
    public void Backlinks_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            foreach (var dog in tim.Dogs)
            {
                AssertEx.Equivalent(new[] { tim }, dog!.Owners);
            }

            dynamic dani = FindOwner(realm, "Dani");
            dynamic maggie = FindDog(realm);
            Assert.Empty(maggie.Owners);

            realm.Write(() =>
            {
                dani.Dogs.Add(maggie);
            });

            AssertEx.Equivalent(new[] { dani }, maggie.Owners);
        });
    }

    [Fact]
    public void DynamicBacklinks()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var topOwners = tim.DynamicApi.Get<IRealmObject>(nameof(DynamicOwner.TopDog)).DynamicApi.GetBacklinksFromType(nameof(DynamicOwner), nameof(DynamicOwner.TopDog));

            AssertEx.Equivalent(new[] { tim }, topOwners);

            var dani = FindOwner(realm, "Dani");
            var maggie = FindDog(realm);

            Assert.Empty(maggie.DynamicApi.GetBacklinksFromType(nameof(DynamicOwner), nameof(DynamicOwner.TopDog)));

            realm.Write(() =>
            {
                dani.DynamicApi.Set(nameof(DynamicOwner.TopDog), RealmValue.Object(maggie));
            });

            AssertEx.Equivalent(new[] { dani }, maggie.DynamicApi.GetBacklinksFromType(nameof(DynamicOwner), nameof(DynamicOwner.TopDog)));
        });
    }

    [Fact]
    public void PrimitiveList()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            var timsTags = GetTags(tim);
            Assert.Equal(0, timsTags.Count);

            realm.Write(() =>
            {
                timsTags.Add("First");
            });

            Assert.Equal(1, timsTags.Count);
            Assert.Equal("First", timsTags[0]);
            Assert.Equal("First", timsTags.First());

            realm.Write(() =>
            {
                timsTags.Clear();
            });

            Assert.Empty(timsTags);
        });
    }

    [Fact]
    public void PrimitiveList_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            Assert.Equal(0, tim.Tags.Count);

            realm.Write(() =>
            {
                tim.Tags.Add("First");
            });

            Assert.Equal(1, tim.Tags.Count);
            Assert.Equal("First", tim.Tags[0]);
            Assert.Equal("First", ((IEnumerable<dynamic>)tim.Tags).First());

            realm.Write(() =>
            {
                tim.Tags.Clear();
            });

            Assert.Empty(tim.Tags);
        });
    }

    [Fact]
    public void Dictionary_TryGetValue()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            var timsDogs = GetDogsDict(tim);
            var hasBilbo = timsDogs.TryGetValue(BilbosName, out var bilbo);
            Assert.True(hasBilbo);
            Assert.NotNull(bilbo);

            var hasPipi = timsDogs.TryGetValue(PipilottasName, out var pipi);
            Assert.False(hasPipi);
            Assert.Null(pipi);

            var timsTags = GetTagsDict(tim);
            var hasBilbosTag = timsTags.TryGetValue(BilbosName, out var bilbosTag);
            Assert.True(hasBilbosTag);
            Assert.Equal("great", bilbosTag);

            var hasPipisTag = timsTags.TryGetValue(PipilottasName, out var pipisTag);
            Assert.False(hasPipisTag);
            Assert.Null(pipisTag);
        });
    }

    [Fact]
    public void Dictionary_TryGetValue_Dynamic()
    {
        TestHelpers.IgnoreOnAOT("byref delegate is not implemented in the dynamic runtime on Mono AOT.");

        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            var bilbo = TryGetValue(tim.DogsDictionary, BilbosName, out bool hasBilbo);
            Assert.True(hasBilbo);
            Assert.NotNull(bilbo);

            var pipi = TryGetValue(tim.DogsDictionary, PipilottasName, out bool hasPipi);
            Assert.False(hasPipi);
            Assert.Null(pipi);

            var bilbosTag = TryGetValue(tim.TagsDictionary, BilbosName, out bool hasBilbosTag);
            Assert.True(hasBilbosTag);
            Assert.Equal("great", bilbosTag);

            var pipisTag = TryGetValue(tim.TagsDictionary, PipilottasName, out bool hasPipisTag);
            Assert.False(hasPipisTag);
            Assert.Null(pipisTag);
        });
    }

    [Fact]
    public void Dictionary_Count()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            Assert.Equal(2, GetDogsDict(tim).Count);
            Assert.Equal(2, GetTagsDict(tim).Count);
        });
    }

    [Fact]
    public void Dictionary_Count_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            Assert.Equal(2, tim.DogsDictionary.Count);
            Assert.Equal(2, tim.TagsDictionary.Count);
        });
    }

    [Fact]
    public void Dictionary_Get()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            var bilbo = GetDogsDict(tim)[BilbosName]!;
            Assert.NotNull(bilbo);
            Assert.Equal(BilbosName, bilbo.DynamicApi.Get<string>(nameof(DynamicDog.Name)));

            var bilbosTag = GetTagsDict(tim)[BilbosName];
            Assert.Equal("great", bilbosTag);

            Assert.Throws<KeyNotFoundException>(() => _ = GetDogsDict(tim)[PipilottasName]);
            Assert.Throws<KeyNotFoundException>(() => _ = GetTagsDict(tim)[PipilottasName]);
        });
    }

    [Fact]
    public void Dictionary_Get_Dynamic()
    {
        TestHelpers.IgnoreOnAOT("Indexing dynamic dictionaries is not supported on AOT platforms.");

        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            var bilbo = tim.DogsDictionary[BilbosName];
            Assert.NotNull(bilbo);
            Assert.Equal(BilbosName, bilbo.Name);

            var bilbosTag = tim.TagsDictionary[BilbosName];
            Assert.Equal("great", bilbosTag);

            Assert.Throws<KeyNotFoundException>(() => _ = tim.DogsDictionary[PipilottasName]);
            Assert.Throws<KeyNotFoundException>(() => _ = tim.TagsDictionary[PipilottasName]);
        });
    }

    [Fact]
    public void Dictionary_Set()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            realm.Write(() =>
            {
                var pipi = (IRealmObject)realm.DynamicApi.CreateObject(nameof(DynamicDog));
                pipi.DynamicApi.Set(nameof(DynamicDog.Name), PipilottasName);
                pipi.DynamicApi.Set(nameof(DynamicDog.Color), "Orange");

                GetDogsDict(tim)[PipilottasName] = pipi;
                GetTagsDict(tim)[PipilottasName] = "cheerful";
            });

            Assert.Equal(3, GetDogsDict(tim).Count);
            Assert.Equal(PipilottasName, GetDogsDict(tim)[PipilottasName]!.DynamicApi.Get<string>(nameof(DynamicDog.Name)));

            Assert.Equal(3, GetTagsDict(tim).Count);
            Assert.Equal("cheerful", GetTagsDict(tim)[PipilottasName]);

            realm.Write(() =>
            {
                GetDogsDict(tim)[PipilottasName] = null;
                GetTagsDict(tim)[PipilottasName] = null;
            });

            Assert.Equal(3, GetDogsDict(tim).Count);
            Assert.Null(GetDogsDict(tim)[PipilottasName]);

            Assert.Equal(3, GetTagsDict(tim).Count);
            Assert.Null(GetTagsDict(tim)[PipilottasName]);
        });
    }

    [Fact]
    public void Dictionary_Set_Dynamic()
    {
        TestHelpers.IgnoreOnAOT("Indexing dynamic dictionaries is not supported on AOT platforms.");

        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            realm.Write(() =>
            {
                dynamic pipi = realm.DynamicApi.CreateObject(nameof(DynamicDog));
                pipi.Name = PipilottasName;
                pipi.Color = "Orange";

                tim.DogsDictionary[pipi.Name] = pipi;
                tim.TagsDictionary[pipi.Name] = "cheerful";
            });

            Assert.Equal(3, tim.DogsDictionary.Count);
            Assert.Equal(PipilottasName, tim.DogsDictionary[PipilottasName].Name);

            Assert.Equal(3, tim.TagsDictionary.Count);
            Assert.Equal("cheerful", tim.TagsDictionary[PipilottasName]);

            realm.Write(() =>
            {
                tim.DogsDictionary[PipilottasName] = null;
                tim.TagsDictionary[PipilottasName] = null;
            });

            Assert.Equal(3, tim.DogsDictionary.Count);
            Assert.Null(tim.DogsDictionary[PipilottasName]);

            Assert.Equal(3, tim.TagsDictionary.Count);
            Assert.Null(tim.TagsDictionary[PipilottasName]);
        });
    }

    [Fact]
    public void Dictionary_Add()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            realm.Write(() =>
            {
                var pipi = (IRealmObject)realm.DynamicApi.CreateObject(nameof(DynamicDog));
                pipi.DynamicApi.Set(nameof(DynamicDog.Name), PipilottasName);
                pipi.DynamicApi.Set(nameof(DynamicDog.Color), "Orange");

                GetDogsDict(tim).Add(PipilottasName, pipi);
                GetTagsDict(tim).Add(PipilottasName, "cheerful");
            });

            Assert.Equal(3, GetDogsDict(tim).Count);
            Assert.Equal(PipilottasName, GetDogsDict(tim)[PipilottasName]!.DynamicApi.Get<string>(nameof(DynamicDog.Name)));

            Assert.Equal(3, GetTagsDict(tim).Count);
            Assert.Equal("cheerful", GetTagsDict(tim)[PipilottasName]);

            Assert.Throws<ArgumentException>(() =>
            {
                realm.Write(() =>
                {
                    GetDogsDict(tim).Add(PipilottasName, null);
                });
            });

            Assert.Throws<ArgumentException>(() =>
            {
                realm.Write(() =>
                {
                    GetTagsDict(tim).Add(PipilottasName, null);
                });
            });

            Assert.Equal(3, GetDogsDict(tim).Count);
            Assert.NotNull(GetDogsDict(tim)[PipilottasName]);

            Assert.Equal(3, GetTagsDict(tim).Count);
            Assert.Equal("cheerful", GetTagsDict(tim)[PipilottasName]);

            realm.Write(() =>
            {
                GetDogsDict(tim).Add("Void", null);
                GetTagsDict(tim).Add("Void", null);
            });

            Assert.Equal(4, GetDogsDict(tim).Count);
            Assert.Null(GetDogsDict(tim)["Void"]);

            Assert.Equal(4, GetTagsDict(tim).Count);
            Assert.Null(GetTagsDict(tim)["Void"]);
        });
    }

    [Fact]
    public void Dictionary_Add_Dynamic()
    {
        TestHelpers.IgnoreOnAOT("Indexing dynamic dictionaries is not supported on AOT platforms.");

        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            realm.Write(() =>
            {
                dynamic pipi = realm.DynamicApi.CreateObject(nameof(DynamicDog));
                pipi.Name = PipilottasName;
                pipi.Color = "Orange";

                tim.DogsDictionary.Add(PipilottasName, pipi);
                tim.TagsDictionary.Add(PipilottasName, "cheerful");
            });

            Assert.Equal(3, tim.DogsDictionary.Count);
            Assert.Equal(PipilottasName, tim.DogsDictionary[PipilottasName].Name);

            Assert.Equal(3, tim.TagsDictionary.Count);
            Assert.Equal("cheerful", tim.TagsDictionary[PipilottasName]);

            Assert.Throws<ArgumentException>(() =>
            {
                realm.Write(() =>
                {
                    tim.DogsDictionary.Add(PipilottasName, null);
                });
            });

            Assert.Throws<ArgumentException>(() =>
            {
                realm.Write(() =>
                {
                    tim.TagsDictionary.Add(PipilottasName, null);
                });
            });

            Assert.Equal(3, tim.DogsDictionary.Count);
            Assert.NotNull(tim.DogsDictionary[PipilottasName]);

            Assert.Equal(3, tim.TagsDictionary.Count);
            Assert.Equal("cheerful", tim.TagsDictionary[PipilottasName]);

            realm.Write(() =>
            {
                tim.DogsDictionary.Add("Void", null);
                tim.TagsDictionary.Add("Void", null);
            });

            Assert.Equal(4, tim.DogsDictionary.Count);
            Assert.Null(tim.DogsDictionary["Void"]);

            Assert.Equal(4, tim.TagsDictionary.Count);
            Assert.Null(tim.TagsDictionary["Void"]);
        });
    }

    [Fact]
    public void Dictionary_Keys()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, GetDogsDict(tim).Keys);
            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, GetTagsDict(tim).Keys);
        });
    }

    [Fact]
    public void Dictionary_Keys_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, tim.DogsDictionary.Keys);
            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, tim.TagsDictionary.Keys);
        });
    }

    [Fact]
    public void Dictionary_Values()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            var dogNames = new List<string>();

            foreach (var dog in GetDogsDict(tim).Values)
            {
                dogNames.Add(dog!.DynamicApi.Get<string>(nameof(DynamicDog.Name)));
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "great", "playful" }, GetTagsDict(tim).Values);
        });
    }

    [Fact]
    public void Dictionary_Values_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            var dogNames = new List<string>();

            foreach (var dog in tim.DogsDictionary.Values)
            {
                dogNames.Add(dog!.Name);
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "great", "playful" }, tim.TagsDictionary.Values);
        });
    }

    [Fact]
    public void Dictionary_Iteration()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var dogNames = new List<string>();
            var dogColors = new List<string>();

            foreach (var kvp in GetDogsDict(tim))
            {
                dogNames.Add(kvp.Key);
                dogColors.Add(kvp.Value!.DynamicApi.Get<string>(nameof(DynamicDog.Color)));
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "Black", "White" }, dogColors);

            var tags = new List<string>();
            dogNames.Clear();

            foreach (var kvp in GetTagsDict(tim))
            {
                dogNames.Add(kvp.Key);
                tags.Add(kvp.Value!);
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "great", "playful" }, tags);
        });
    }

    [Fact]
    public void Dictionary_Iteration_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            var dogNames = new List<string>();
            var dogColors = new List<string>();

            foreach (var kvp in tim.DogsDictionary)
            {
                dogNames.Add(kvp!.Key);
                dogColors.Add(kvp.Value.Color);
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "Black", "White" }, dogColors);

            var tags = new List<string>();
            dogNames.Clear();

            foreach (var kvp in tim.TagsDictionary)
            {
                dogNames.Add(kvp!.Key);
                tags.Add(kvp.Value);
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "great", "playful" }, tags);
        });
    }

    [Fact]
    public void Dictionary_Remove()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            Assert.Equal(2, GetDogsDict(tim).Count);

            realm.Write(() =>
            {
                GetDogsDict(tim).Remove(BilbosName);
                GetTagsDict(tim).Remove(BilbosName);
            });

            Assert.Equal(1, GetDogsDict(tim).Count);
            Assert.Equal(1, GetTagsDict(tim).Count);
        });
    }

    [Fact]
    public void Dictionary_Remove_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            Assert.Equal(2, tim.DogsDictionary.Count);

            realm.Write(() =>
            {
                tim.DogsDictionary.Remove(BilbosName);
                tim.TagsDictionary.Remove(BilbosName);
            });

            Assert.Equal(1, tim.DogsDictionary.Count);
            Assert.Equal(1, tim.TagsDictionary.Count);
        });
    }

    [Fact]
    public void Set_Count()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            Assert.Equal(2, GetDogsSet(tim).Count);
            Assert.Equal(2, GetTagsSet(tim).Count);
        });
    }

    [Fact]
    public void Set_Count_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            Assert.Equal(2, tim.DogsSet.Count);
            Assert.Equal(2, tim.TagsSet.Count);
        });
    }

    [Fact]
    public void Set_Add()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            var pipi = realm.Write(() =>
            {
                var innerPipi = (IRealmObject)realm.DynamicApi.CreateObject(nameof(DynamicDog));
                innerPipi.DynamicApi.Set(nameof(DynamicDog.Name), PipilottasName);
                innerPipi.DynamicApi.Set(nameof(DynamicDog.Color), "Orange");

                Assert.True(GetDogsSet(tim).Add(innerPipi));
                Assert.True(GetTagsSet(tim).Add("cheerful"));

                return innerPipi;
            });

            Assert.Equal(3, GetDogsSet(tim).Count);
            Assert.True(GetDogsSet(tim).Any(d => d.DynamicApi.Get<string>(nameof(DynamicDog.Name)) == PipilottasName));
            Assert.True(GetDogsSet(tim).Contains(pipi));

            Assert.Equal(3, GetTagsSet(tim).Count);
            Assert.True(GetTagsSet(tim).Any(t => t == "cheerful"));
            Assert.True(GetTagsSet(tim).Contains("cheerful"));

            realm.Write(() =>
            {
                // These are already added to the sets
                Assert.False(GetDogsSet(tim).Add(pipi));
                Assert.False(GetTagsSet(tim).Add("cheerful"));
            });

            Assert.Equal(3, GetDogsSet(tim).Count);
            Assert.True(GetDogsSet(tim).Any(d => d.DynamicApi.Get<string>(nameof(DynamicDog.Name)) == PipilottasName));
            Assert.True(GetDogsSet(tim).Contains(pipi));

            Assert.Equal(3, GetTagsSet(tim).Count);
            Assert.True(GetTagsSet(tim).Any(t => t == "cheerful"));
            Assert.True(GetTagsSet(tim).Contains("cheerful"));
        });
    }

    [Fact]
    public void Set_Add_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            var pipi = realm.Write(() =>
            {
                dynamic innerPipi = realm.DynamicApi.CreateObject(nameof(DynamicDog));
                innerPipi.Name = PipilottasName;
                innerPipi.Color = "Orange";

                Assert.True(tim.DogsSet.Add(innerPipi));
                Assert.True(tim.TagsSet.Add("cheerful"));

                return innerPipi;
            });

            Assert.Equal(3, tim.DogsSet.Count);
            Assert.True(((IEnumerable<dynamic>)tim.DogsSet).Any(d => d.Name == PipilottasName));
            Assert.True(tim.DogsSet.Contains(pipi));

            Assert.Equal(3, tim.TagsSet.Count);
            Assert.True(((IEnumerable<dynamic>)tim.TagsSet).Any(t => t == "cheerful"));
            Assert.True(tim.TagsSet.Contains("cheerful"));

            realm.Write(() =>
            {
                // These are already added to the sets
                Assert.False(tim.DogsSet.Add(pipi));
                Assert.False(tim.TagsSet.Add("cheerful"));
            });

            Assert.Equal(3, tim.DogsSet.Count);
            Assert.True(((IEnumerable<dynamic>)tim.DogsSet).Any(d => d.Name == PipilottasName));
            Assert.True(tim.DogsSet.Contains(pipi));

            Assert.Equal(3, tim.TagsSet.Count);
            Assert.True(((IEnumerable<dynamic>)tim.TagsSet).Any(t => t == "cheerful"));
            Assert.True(tim.TagsSet.Contains("cheerful"));
        });
    }

    [Fact]
    public void Set_Iteration()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);
            var dogNames = new List<string>();
            var dogColors = new List<string>();

            foreach (var dog in GetDogsSet(tim))
            {
                dogNames.Add(dog.DynamicApi.Get<string>(nameof(DynamicDog.Name)));
                dogColors.Add(dog.DynamicApi.Get<string>(nameof(DynamicDog.Color)));
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "Black", "White" }, dogColors);

            var tags = new List<string>();

            foreach (var tag in GetTagsSet(tim))
            {
                tags.Add(tag);
            }

            AssertEx.Equivalent(new[] { "coffee lover", "responsible" }, tags);
        });
    }

    [Fact]
    public void Set_Iteration_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);
            var dogNames = new List<string>();
            var dogColors = new List<string>();

            foreach (var dog in tim.DogsSet)
            {
                dogNames.Add(dog!.Name);
                dogColors.Add(dog.Color);
            }

            AssertEx.Equivalent(new[] { BilbosName, EarlsName }, dogNames);
            AssertEx.Equivalent(new[] { "Black", "White" }, dogColors);

            var tags = new List<string>();

            foreach (var tag in tim.TagsSet)
            {
                tags.Add(tag);
            }

            AssertEx.Equivalent(new[] { "coffee lover", "responsible" }, tags);
        });
    }

    [Fact]
    public void Set_Remove()
    {
        RunTestInAllModes(realm =>
        {
            var tim = FindOwner(realm);

            Assert.Equal(2, GetDogsSet(tim).Count);

            var bilbo = FindDog(realm, BilbosName);
            realm.Write(() =>
            {
                GetDogsSet(tim).Remove(bilbo);
                GetTagsSet(tim).Remove("responsible");
            });

            Assert.Equal(1, GetDogsSet(tim).Count);
            Assert.False(GetDogsSet(tim).Contains(bilbo));

            Assert.Equal(1, GetTagsSet(tim).Count);
            Assert.False(GetTagsSet(tim).Contains("responsible"));
        });
    }

    [Fact]
    public void Set_Remove_Dynamic()
    {
        RunDynamicTestInAllModes(realm =>
        {
            dynamic tim = FindOwner(realm);

            Assert.Equal(2, tim.DogsSet.Count);

            dynamic bilbo = FindDog(realm, BilbosName);
            realm.Write(() =>
            {
                tim.DogsSet.Remove(bilbo);
                tim.TagsSet.Remove("responsible");
            });

            Assert.Equal(1, tim.DogsSet.Count);
            Assert.False(tim.DogsSet.Contains(bilbo));

            Assert.Equal(1, tim.TagsSet.Count);
            Assert.False(tim.TagsSet.Contains("responsible"));
        });
    }

    // Suggested https://stackoverflow.com/a/10021436/1649102
    private static TValue? TryGetValue<TKey, TValue>(IDictionary<TKey, TValue> dict, TKey value, out bool found)
        where TKey : notnull
    {
        found = dict.TryGetValue(value, out var result);
        return result;
    }

    private static bool Any(dynamic collection, Func<dynamic, bool> predicate) => ((IEnumerable<dynamic>)collection).Any(predicate);
}

public partial class DynamicDog : TestRealmObject
{
    public partial string? Name { get; set; }

    public partial string? Color { get; set; }

    public partial bool Vaccinated { get; set; }

    [Backlink(nameof(DynamicOwner.Dogs))]
    public partial IQueryable<DynamicOwner> Owners { get; }
}

public partial class DynamicOwner : TestRealmObject
{
    public partial string? Name { get; set; }

    public partial DynamicDog? TopDog { get; set; }

    public partial IList<DynamicDog> Dogs { get; }

    public partial IList<string> Tags { get; }

    public partial IDictionary<string, DynamicDog?> DogsDictionary { get; }

    public partial IDictionary<string, string?> TagsDictionary { get; }

    public partial ISet<DynamicDog> DogsSet { get; }

    public partial ISet<string?> TagsSet { get; }
}
