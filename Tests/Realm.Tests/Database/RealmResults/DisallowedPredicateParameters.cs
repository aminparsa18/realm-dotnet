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
using System.Linq;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class DisallowedPredicateParameters : RealmTest
{
    [Fact]
    public void DisallowedPredicateParametersShouldThrow()
    {
        using var realm = GetRealm();
        var accessPublicField = realm.All<ClassWithUnqueryableMembers>().Where(c => c.PublicField == null);
        Assert.Throws<NotSupportedException>(() => accessPublicField.ToList());

        var accessPublicMethod = realm.All<ClassWithUnqueryableMembers>().Where(c => c.PublicMethod() == null);
        Assert.Throws<NotSupportedException>(() => accessPublicMethod.ToList());

        var accessIgnoredProperty = realm.All<ClassWithUnqueryableMembers>().Where(c => c.IgnoredProperty == null);
        Assert.Throws<NotSupportedException>(() => accessIgnoredProperty.ToList());

        var accessNonAutomaticProperty = realm.All<ClassWithUnqueryableMembers>().Where(c => c.NonAutomaticProperty == null);
        Assert.Throws<NotSupportedException>(() => accessNonAutomaticProperty.ToList());

        var accessPropertyWithOnlyGet = realm.All<ClassWithUnqueryableMembers>().Where(c => c.PropertyWithOnlyGet == null);
        Assert.Throws<NotSupportedException>(() => accessPropertyWithOnlyGet.ToList());

        // A persisted property of a linked object is supported; a non-persisted one is not.
        var indirectAccess = realm.All<ClassWithUnqueryableMembers>().Where(c => c.RealmObjectProperty!.FirstName == null);
        Assert.Empty(indirectAccess.ToList());

        var indirectIgnored = realm.All<ClassWithUnqueryableMembers>().Where(c => c.RealmObjectProperty!.IsOnline == false);
        Assert.Throws<NotSupportedException>(() => indirectIgnored.ToList());

        var indirectComputed = realm.All<ClassWithUnqueryableMembers>().Where(c => c.RealmObjectProperty!.FullName == null);
        Assert.Throws<NotSupportedException>(() => indirectComputed.ToList());

        var ignoredInCollectionPredicate = realm.All<ClassWithUnqueryableMembers>().Where(c => c.RealmListProperty.Any(p => p.FullName == null));
        Assert.Throws<NotSupportedException>(() => ignoredInCollectionPredicate.ToList());

        var fieldInCollectionPredicate = realm.All<ClassWithUnqueryableMembers>().Where(c => c.PublicField == null || c.RealmListProperty.Count > 0);
        Assert.Throws<NotSupportedException>(() => fieldInCollectionPredicate.ToList());

        var listAccess = realm.All<ClassWithUnqueryableMembers>().Where(c => c.RealmListProperty != null);
        Assert.Throws<NotSupportedException>(() => listAccess.ToArray());

        var person = new Person();
        var listContains = realm.All<ClassWithUnqueryableMembers>().Where(c => c.RealmListProperty.Contains(person));
        Assert.Throws<NotSupportedException>(() => listContains.ToArray());

        var backlinkAccess = realm.All<ClassWithUnqueryableMembers>().Where(c => c.BacklinkProperty != null);
        Assert.Throws<NotSupportedException>(() => backlinkAccess.ToArray());

        var backlinkItem = new UnqueryableBacklinks();
        var backlinkContains = realm.All<ClassWithUnqueryableMembers>().Where(c => c.BacklinkProperty.Contains(backlinkItem));
        Assert.Throws<NotSupportedException>(() => backlinkContains.ToArray());
    }
}
