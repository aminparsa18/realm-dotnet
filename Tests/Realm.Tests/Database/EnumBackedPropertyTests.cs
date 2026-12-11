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

using System.Collections.Generic;
using System.Linq;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

public enum TestStatus
{
    Unknown = 0,
    Active = 1,
    Archived = 2,
}

public partial class ObjectWithEnumBackedProperty : TestRealmObject
{
    // Persisted: Realm stores the integer value.
    public partial int StatusRaw { get; set; }

    // Not partial, so it is not persisted: it converts the stored integer.
    public TestStatus Status
    {
        get => (TestStatus)StatusRaw;
        set => StatusRaw = (int)value;
    }

    partial void OnPropertyChanged(string? propertyName)
    {
        if (propertyName == nameof(StatusRaw))
        {
            RaisePropertyChanged(nameof(Status));
        }
    }
}

/// <summary>
/// Realm cannot persist enum-typed properties directly. These tests pin the documented workaround:
/// persist the underlying integer and expose the enum through a computed, non-persisted property.
/// </summary>
[Preserve(AllMembers = true)]
public class EnumBackedPropertyTests : RealmInstanceTest
{
    [Fact]
    public void EnumBackedProperty_IsStoredAsItsUnderlyingInteger()
    {
        _realm.Write(() => _realm.Add(new ObjectWithEnumBackedProperty { Status = TestStatus.Archived }));

        var stored = _realm.All<ObjectWithEnumBackedProperty>().Single();
        Assert.Equal(2, stored.StatusRaw);
        Assert.Equal(TestStatus.Archived, stored.Status);

        Assert.True(_realm.Schema.TryFindObjectSchema(nameof(ObjectWithEnumBackedProperty), out var schema));
        Assert.True(schema.TryFindProperty(nameof(ObjectWithEnumBackedProperty.StatusRaw), out _));
        Assert.False(schema.TryFindProperty(nameof(ObjectWithEnumBackedProperty.Status), out _));
    }

    [Fact]
    public void EnumBackedProperty_CanBeQueriedThroughTheBackingValue()
    {
        _realm.Write(() =>
        {
            _realm.Add(new ObjectWithEnumBackedProperty { Status = TestStatus.Active });
            _realm.Add(new ObjectWithEnumBackedProperty { Status = TestStatus.Active });
            _realm.Add(new ObjectWithEnumBackedProperty { Status = TestStatus.Archived });
        });

        var active = (int)TestStatus.Active;
        Assert.Equal(2, _realm.All<ObjectWithEnumBackedProperty>().Where(o => o.StatusRaw == active).Count());
        Assert.Equal(1, _realm.All<ObjectWithEnumBackedProperty>().Filter("StatusRaw == $0", (int)TestStatus.Archived).Count());
    }

    [Fact]
    public void EnumBackedProperty_WhenBackingValueChanges_RaisesPropertyChangedForTheEnum()
    {
        var item = new ObjectWithEnumBackedProperty { Status = TestStatus.Active };
        _realm.Write(() => _realm.Add(item));

        var notified = new List<string?>();
        item.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        _realm.Write(() => item.Status = TestStatus.Archived);
        _realm.Refresh();

        AssertEx.Equivalent(new[] { nameof(ObjectWithEnumBackedProperty.StatusRaw), nameof(ObjectWithEnumBackedProperty.Status) }, notified);
    }
}
