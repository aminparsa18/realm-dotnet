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

using System.Collections.Generic;
using System.Linq;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database
{
    [Preserve(AllMembers = true)]
    public class StandAloneObjectTests : RealmTest
    {
        private Person _person = null!;

        protected override void CustomSetUp()
        {
            _person = new Person();
            base.CustomSetUp();
        }

        [Fact]
        public void PropertyGet()
        {
            string? firstName = null;
            Assert.DoesNotThrow(() => firstName = _person.FirstName);
            Assert.That(string.IsNullOrEmpty(firstName));
        }

        [Fact]
        public void PropertySet()
        {
            const string Name = "John";
            Assert.DoesNotThrow(() => _person.FirstName = Name);
            Assert.That(_person.FirstName, Is.EqualTo(Name));
        }

        [Fact]
        public void AddToRealm()
        {
            _person.FirstName = "Arthur";
            _person.LastName = "Dent";
            _person.IsInteresting = true;

            using var realm = GetRealm();
            realm.Write(() =>
            {
                realm.Add(_person);
            });

            Assert.That(_person.IsManaged);

            var p = realm.All<Person>().Single();
            Assert.That(p.FirstName, Is.EqualTo("Arthur"));
            Assert.That(p.LastName, Is.EqualTo("Dent"));
            Assert.That(p.IsInteresting);
        }

        [Fact]
        public void RealmObject_WhenStandalone_ShouldHaveDefaultEqualsImplementation()
        {
            var otherPerson = new Person();

            Assert.DoesNotThrow(() => _person.Equals(otherPerson));
        }

        [Fact]
        public void RealmObject_WhenManaged_ShouldNotThrow()
        {
            // This is a test to ensure that our weaver is generating valid IL regardless of property configurations
            using var realm = GetRealm();
            Assert.DoesNotThrow(() => realm.Write(() =>
            {
                realm.Add(new NoListProperties());
            }), $"{nameof(NoListProperties)} add failed.");

            Assert.DoesNotThrow(() => realm.Write(() =>
            {
                realm.Add(new OnlyListProperties());
            }), $"{nameof(OnlyListProperties)} add failed.");

            Assert.DoesNotThrow(() => realm.Write(() =>
            {
                realm.Add(new MixedProperties1());
            }), $"{nameof(MixedProperties1)} add failed.");

            Assert.DoesNotThrow(() => realm.Write(() =>
            {
                realm.Add(new MixedProperties2());
            }), $"{nameof(MixedProperties2)} add failed.");

            Assert.DoesNotThrow(() => realm.Write(() =>
            {
                realm.Add(new OneNonListProperty());
            }), $"{nameof(OneNonListProperty)} add failed.");

            Assert.DoesNotThrow(() => realm.Write(() =>
            {
                realm.Add(new OneListProperty());
            }), $"{nameof(OneListProperty)} add failed.");

            Assert.DoesNotThrow(() => realm.Write(() =>
            {
                realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty });
            }), $"{nameof(AllTypesObject)} add failed.");
        }
    }

    public partial class NoListProperties : TestRealmObject
    {
        public partial string? Name { get; set; }

        public partial int Age { get; set; }
    }

    public partial class OnlyListProperties : TestRealmObject
    {
        public partial IList<Person> Friends { get; }

        public partial IList<Person> Enemies { get; }
    }

    public partial class MixedProperties1 : TestRealmObject
    {
        public partial string? Name { get; set; }

        public partial IList<Person> Friends { get; }

        public partial int Age { get; set; }

        public partial IList<Person> Enemies { get; }
    }

    public partial class MixedProperties2 : TestRealmObject
    {
        public partial IList<Person> Friends { get; }

        public partial int Age { get; set; }

        public partial IList<Person> Enemies { get; }

        public partial string? Name { get; set; }
    }

    public partial class OneNonListProperty : TestRealmObject
    {
        public partial string? Name { get; set; }
    }

    public partial class OneListProperty : TestRealmObject
    {
        public partial IList<Person> People { get; }
    }
}
