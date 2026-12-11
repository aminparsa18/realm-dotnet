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

using System.Linq;
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// Primitive lists cannot be queried on their own (and LINQ does not translate them), but the owning objects
/// can be filtered by the list contents with a query string. These tests pin that documented workaround.
/// </summary>
[Preserve(AllMembers = true)]
public class PrimitiveListFilterTests : RealmInstanceTest
{
    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _realm.Write(() =>
        {
            AddObject("a", "b");
            AddObject("b", "c", "d");
            AddObject();
        });
    }

    private void AddObject(params string[] values)
    {
        var obj = _realm.Add(new ObjectWithRequiredStringList());
        foreach (var value in values)
        {
            obj.Strings.Add(value);
        }
    }

    private int[] MatchingCounts(string predicate, params QueryArgument[] arguments) =>
        _realm.All<ObjectWithRequiredStringList>().Filter(predicate, arguments).ToArray().Select(o => o.Strings.Count).OrderBy(c => c).ToArray();

    [Fact]
    public void Filter_AnyElementEquals()
    {
        Assert.Equal(new[] { 2, 3 }, MatchingCounts("ANY Strings == $0", "b"));
        Assert.Equal(new[] { 3 }, MatchingCounts("ANY Strings == 'd'"));
        Assert.Empty(MatchingCounts("ANY Strings == 'z'"));
    }

    [Fact]
    public void Filter_AnyElementContains()
    {
        Assert.Equal(new[] { 3 }, MatchingCounts("ANY Strings CONTAINS 'd'"));
        Assert.Equal(new[] { 2, 3 }, MatchingCounts("ANY Strings BEGINSWITH $0", "b"));
    }

    [Fact]
    public void Filter_Count()
    {
        Assert.Equal(new[] { 0 }, MatchingCounts("Strings.@count == 0"));
        Assert.Equal(new[] { 2, 3 }, MatchingCounts("Strings.@count > 1"));
    }

    [Fact]
    public void Filter_AllAndNone()
    {
        Assert.Equal(new[] { 0, 2 }, MatchingCounts("ALL Strings IN {'a', 'b'}"));
        Assert.Equal(new[] { 0 }, MatchingCounts("NONE Strings IN {'a', 'b', 'c', 'd'}"));
    }
}
