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
using Realms.Exceptions;
using Xunit;

// ReSharper disable NegativeEqualityExpression ReplaceWithSingleCallToCount ReturnValueOfPureMethodIsNotUsed ReplaceWithSingleCallToAny ReplaceWithSingleCallToSingle ReplaceWithSingleCallToSingleOrDefault ReplaceWithSingleCallToFirst ReplaceWithSingleCallToFirstOrDefault ReplaceWithSingleCallToLast ReplaceWithSingleCallToLastOrDefault
namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class SimpleLINQtests : PeopleTestsBase
{
    protected override void CustomSetUp()
    {
        base.CustomSetUp();
        MakeThreePeople();
    }

    [Fact]
    public void CreateList()
    {
        var s0 = _realm.All<Person>().Where(p => p.Score == 42.42f).ToList();
        Assert.Equal(1, s0.Count);
        Assert.Equal(42.42f, s0[0].Score);

        var s1 = _realm.All<Person>().Where(p => p.Longitude < -70.0 && p.Longitude > -90.0).ToList();
        Assert.Equal("john@doe.com", s1[0].Email);

        var s2 = _realm.All<Person>().Where(p => p.Longitude < 0).ToList();
        Assert.Equal(2, s2.Count);
        Assert.Equal("john@doe.com", s2[0].Email);
        Assert.Equal("peter@jameson.net", s2[1].Email);

        var s3 = _realm.All<Person>().Where(p => p.Email != string.Empty);
        Assert.Equal(3, s3.Count());
    }

    [Fact]
    public void CountWithNot()
    {
        var countSimpleNot = _realm.All<Person>().Where(p => !p.IsInteresting).Count();
        Assert.Equal(1, countSimpleNot);

        var countSimpleNot2 = _realm.All<Person>().Count(p => !p.IsInteresting);
        Assert.Equal(1, countSimpleNot2);

        var countNotEqual = _realm.All<Person>().Where(p => !(p.Score == 42.42f)).Count();
        Assert.Equal(2, countNotEqual);

        var countNotComplex = _realm.All<Person>().Where(p => !(p.Longitude < -70.0 && p.Longitude > -90.0)).Count();
        Assert.Equal(2, countNotComplex);
    }

    [Fact]
    public void CountFoundItems()
    {
        var r0 = _realm.All<Person>().Where(p => p.Score == 42.42f);
        var c0 = r0.Count();  // defer so can check in debugger if RealmResults.Count() evaluated correctly
        Assert.Equal(1, c0);

        var c1 = _realm.All<Person>().Where(p => p.Latitude <= 50).Count();
        Assert.Equal(2, c1);

        var c2 = _realm.All<Person>().Where(p => p.IsInteresting).Count();
        Assert.Equal(2, c2);

        var c3 = _realm.All<Person>().Where(p => p.FirstName == "John").Count();
        Assert.Equal(2, c3);

        var c4 = _realm.All<Person>().Count(p => p.FirstName == "John");
        Assert.Equal(2, c4);
    }

    [Fact]
    public void CountFails()
    {
        var c0 = _realm.All<Person>().Where(p => p.Score == 3.14159f).Count();
        Assert.Equal(0, c0);

        var c1 = _realm.All<Person>().Where(p => p.Latitude > 88).Count();
        Assert.Equal(0, c1);

        var c3 = _realm.All<Person>().Where(p => p.FirstName == "Samantha").Count();
        Assert.Equal(0, c3);
    }

    // Extension method rather than SQL-style LINQ
    // Also tests the Count on results, ElementOf, First and Single methods
    [Fact]
    public void SearchComparingFloat()
    {
        var s0 = _realm.All<Person>().Where(p => p.Score == 42.42f);
        var s0l = s0.ToList();
        Assert.Equal(1, s0.Count());
        Assert.Equal(42.42f, s0l[0].Score);

        var s1 = _realm.All<Person>().Where(p => p.Score != 100.0f).ToList();
        Assert.Equal(2, s1.Count);
        Assert.Equal(-0.9907f, s1[0].Score);
        Assert.Equal(42.42f, s1[1].Score);

        var s2 = _realm.All<Person>().Where(p => p.Score < 0).ToList();
        Assert.Equal(1, s2.Count);
        Assert.Equal(-0.9907f, s2[0].Score);

        var s3 = _realm.All<Person>().Where(p => p.Score <= 42.42f).ToList();
        Assert.Equal(2, s3.Count);
        Assert.Equal(-0.9907f, s3[0].Score);
        Assert.Equal(42.42f, s3[1].Score);

        var s4 = _realm.All<Person>().Where(p => p.Score > 99.0f).ToList();
        Assert.Equal(1, s4.Count);
        Assert.Equal(100.0f, s4[0].Score);

        var s5 = _realm.All<Person>().Where(p => p.Score >= 100).ToList();
        Assert.Equal(1, s5.Count);
        Assert.Equal(100.0f, s5[0].Score);
    }

    [Fact]
    public void SearchComparingDouble()
    {
        var s0 = _realm.All<Person>().Where(p => p.Latitude == 40.7637286);
        Assert.Equal(1, s0.Count());
        Assert.Equal(40.7637286, s0.ToList()[0].Latitude);

        var s1 = _realm.All<Person>().Where(p => p.Latitude != 40.7637286).ToList();
        Assert.Equal(2, s1.Count);
        Assert.Equal(51.508530, s1[0].Latitude);
        Assert.Equal(37.7798657, s1[1].Latitude);

        var s2 = _realm.All<Person>().Where(p => p.Latitude < 40).ToList();
        Assert.Equal(1, s2.Count);
        Assert.Equal(37.7798657, s2[0].Latitude);

        var s3 = _realm.All<Person>().Where(p => p.Latitude <= 40.7637286).ToList();
        Assert.Equal(2, s3.Count);
        Assert.Equal(40.7637286, s3[0].Latitude);
        Assert.Equal(37.7798657, s3[1].Latitude);

        var s4 = _realm.All<Person>().Where(p => p.Latitude > 50).ToList();
        Assert.Equal(1, s4.Count);
        Assert.Equal(51.508530, s4[0].Latitude);

        var s5 = _realm.All<Person>().Where(p => p.Latitude >= 51.508530).ToList();
        Assert.Equal(1, s5.Count);
        Assert.Equal(51.508530, s5[0].Latitude);
    }

    [Fact]
    public void SearchComparingLong()
    {
        var equality = _realm.All<Person>().Where(p => p.Salary == 60000).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);

        var lessThan = _realm.All<Person>().Where(p => p.Salary < 50000).ToArray();
        Assert.Equal(1, lessThan.Length);
        Assert.Equal("John Smith", lessThan[0].FullName);

        var lessOrEqualThan = _realm.All<Person>().Where(p => p.Salary <= 60000).ToArray();
        Assert.Equal(2, lessOrEqualThan.Length);
        Assert.True(lessOrEqualThan.All(p => p.FirstName == "John"));

        var greaterThan = _realm.All<Person>().Where(p => p.Salary > 80000).ToArray();
        Assert.Equal(1, greaterThan.Length);
        Assert.Equal("Peter Jameson", greaterThan[0].FullName);

        var greaterOrEqualThan = _realm.All<Person>().Where(p => p.Salary >= 60000).ToArray();
        Assert.Equal(2, greaterOrEqualThan.Length);
        Assert.True(greaterOrEqualThan.Any(p => p.FullName == "John Doe") && greaterOrEqualThan.Any(p => p.FullName == "Peter Jameson"));

        var between = _realm.All<Person>().Where(p => p.Salary > 30000 && p.Salary < 87000).ToArray();
        Assert.Equal(1, between.Length);
        Assert.Equal("John Doe", between[0].FullName);
    }

    [Fact]
    public void SearchComparingString()
    {
        var equality = _realm.All<Person>().Where(p => p.LastName == "Smith").ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Smith", equality[0].FullName);

        var contains = _realm.All<Person>().Where(p => p.FirstName!.Contains("et")).ToArray();
        Assert.Equal(1, contains.Length);
        Assert.Equal("Peter Jameson", contains[0].FullName);

        var startsWith = _realm.All<Person>().Where(p => p.Email!.StartsWith("john@")).ToArray();
        Assert.Equal(2, startsWith.Length);
        Assert.True(startsWith.All(p => p.FirstName == "John"));

        var endsWith = _realm.All<Person>().Where(p => p.Email!.EndsWith(".net")).ToArray();
        Assert.Equal(1, endsWith.Length);
        Assert.Equal("Peter Jameson", endsWith[0].FullName);

        var @null = _realm.All<Person>().Where(p => p.OptionalAddress == null).ToArray();
        Assert.Equal("Peter Jameson", @null[0].FullName);

        var empty = _realm.All<Person>().Where(p => p.OptionalAddress == string.Empty).ToArray();
        Assert.Equal("John Doe", empty[0].FullName);

        var null_or_empty = _realm.All<Person>().Where(p => string.IsNullOrEmpty(p.OptionalAddress));
        Assert.Equal(2, null_or_empty.Count());
    }

    [Fact]
    public void SearchComparingDateTimeOffset()
    {
        var d1960 = new DateTimeOffset(1960, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var d1970 = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var bdayJohnDoe = new DateTimeOffset(1963, 4, 14, 0, 0, 0, TimeSpan.Zero);
        var bdayPeterJameson = new DateTimeOffset(1989, 2, 25, 0, 0, 0, TimeSpan.Zero);

        var equality = _realm.All<Person>().Where(p => p.Birthday == bdayPeterJameson).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("Peter Jameson", equality[0].FullName);

        var lessThan = _realm.All<Person>().Where(p => p.Birthday < d1960).ToArray();
        Assert.Equal(1, lessThan.Length);
        Assert.Equal("John Smith", lessThan[0].FullName);

        var lessOrEqualThan = _realm.All<Person>().Where(p => p.Birthday <= bdayJohnDoe).ToArray();
        Assert.Equal(2, lessOrEqualThan.Length);
        Assert.True(lessOrEqualThan.All(p => p.FirstName == "John"));

        var greaterThan = _realm.All<Person>().Where(p => p.Birthday > d1970).ToArray();
        Assert.Equal(1, greaterThan.Length);
        Assert.Equal("Peter Jameson", greaterThan[0].FullName);

        var greaterOrEqualThan = _realm.All<Person>().Where(p => p.Birthday >= bdayJohnDoe).ToArray();
        Assert.Equal(2, greaterOrEqualThan.Length);
        Assert.True(greaterOrEqualThan.Any(p => p.FullName == "John Doe") && greaterOrEqualThan.Any(p => p.FullName == "Peter Jameson"));

        var between = _realm.All<Person>().Where(p => p.Birthday > d1960 && p.Birthday < d1970).ToArray();
        Assert.Equal(1, between.Length);
        Assert.Equal("John Doe", between[0].FullName);
    }

    [Fact]
    public void SearchComparingNullable()
    {
        var @null = _realm.All<Person>().Where(p => p.IsAmbivalent == null);
        Assert.Equal("Peter Jameson", @null.Single().FullName);

        var not_null = _realm.All<Person>().Where(p => p.IsAmbivalent != null);
        Assert.Equal(2, not_null.Count());

        var @true = _realm.All<Person>().Where(p => p.IsAmbivalent == true);
        Assert.Equal("John Smith", @true.Single().FullName);

        var @false = _realm.All<Person>().Where(p => p.IsAmbivalent == false);
        Assert.Equal("John Doe", @false.Single().FullName);
    }

    [Fact]
    public void SearchComparingByteArrays()
    {
        var deadbeef = new byte[] { 0xde, 0xad, 0xbe, 0xef };
        var cafebabe = new byte[] { 0xca, 0xfe, 0xba, 0xbe };
        var empty = Array.Empty<byte>();

        var equality = _realm.All<Person>().Where(p => p.PublicCertificateBytes == cafebabe);
        Assert.Equal(cafebabe, equality.Single().PublicCertificateBytes);

        var unequality = _realm.All<Person>().Where(p => p.PublicCertificateBytes != deadbeef);
        Assert.Equal(2, unequality.Count());

        var emptyness = _realm.All<Person>().Where(p => p.PublicCertificateBytes == empty);
        Assert.Empty(emptyness);

        // we should support this as well - see #570
        // var @null = _realm.All<Person>().Where(p => p.PublicCertificateBytes == null);
        // Assert.Equal(1, @null.Count());
    }

    [Fact]
    public void SearchComparingChar()
    {
        _realm.Write(() =>
        {
            _realm.Add(new PrimaryKeyCharObject { Id = 'A' });
            _realm.Add(new PrimaryKeyCharObject { Id = 'B' });
            _realm.Add(new PrimaryKeyCharObject { Id = 'c' });
            _realm.Add(new PrimaryKeyCharObject { Id = 'a' });
        });

        var A = 'A';
        var B = 'B';
        var c = 'c';
        var a = 'a';
        var X = 'X';

        var equality = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id == 'A').ToArray();
        var varEquality = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id == A).ToArray();

        // AssertEx.Equivalent(new[] { 'A' }, equality.Select(p => p.CharProperty));
        AssertEx.Equivalent(new[] { 'A' }, varEquality.Select(p => p.Id));

        var inequality = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id != 'c').ToArray();
        var varInequality = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id != c).ToArray();
        AssertEx.Equivalent(new[] { 'A', 'B', 'a' }, inequality.Select(p => p.Id));
        AssertEx.Equivalent(new[] { 'A', 'B', 'a' }, varInequality.Select(p => p.Id));

        var lessThan = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id < 'c').ToArray();
        var varLessThan = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id < c).ToArray();
        AssertEx.Equivalent(new[] { 'A', 'B', 'a' }, lessThan.Select(p => p.Id));
        AssertEx.Equivalent(new[] { 'A', 'B', 'a' }, varLessThan.Select(p => p.Id));

        var lessThanOrEqual = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id <= 'c').ToArray();
        var varLessThanOrEqual = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id <= c).ToArray();
        AssertEx.Equivalent(new[] { 'A', 'B', 'a', 'c' }, lessThanOrEqual.Select(p => p.Id));
        AssertEx.Equivalent(new[] { 'A', 'B', 'a', 'c' }, varLessThanOrEqual.Select(p => p.Id));

        var greaterThan = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id > 'a').ToArray();
        var varGreaterThan = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id > a).ToArray();
        AssertEx.Equivalent(new[] { 'c' }, greaterThan.Select(p => p.Id));
        AssertEx.Equivalent(new[] { 'c' }, varGreaterThan.Select(p => p.Id));

        var greaterThanOrEqual = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id >= 'B').ToArray();
        var varGreaterThanOrEqual = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id >= B).ToArray();
        AssertEx.Equivalent(new[] { 'B', 'a', 'c' }, greaterThanOrEqual.Select(p => p.Id));
        AssertEx.Equivalent(new[] { 'B', 'a', 'c' }, varGreaterThanOrEqual.Select(p => p.Id));

        var between = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id > 'A' && p.Id < 'a').ToArray();
        var varBetween = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id > A && p.Id < a).ToArray();
        AssertEx.Equivalent(new[] { 'B' }, between.Select(p => p.Id));
        AssertEx.Equivalent(new[] { 'B' }, varBetween.Select(p => p.Id));

        var missing = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id == 'X').ToArray();
        var varMissing = _realm.All<PrimaryKeyCharObject>().Where(p => p.Id == X).ToArray();
        Assert.Equal(0, missing.Length);
        Assert.Equal(0, varMissing.Length);
    }

    [Fact]
    public void SearchComparingShort()
    {
        _realm.Write(() =>
        {
            _realm.Add(new PrimaryKeyInt16Object { Id = 0 });
            _realm.Add(new PrimaryKeyInt16Object { Id = 1 });
            _realm.Add(new PrimaryKeyInt16Object { Id = 2 });
        });

        short zero = 0;
        short one = 1;
        short two = 2;

        var equality = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id == 0).ToArray().Select(o => o.Id);
        var varEquality = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id == zero).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new short[] { 0 }, equality);
        AssertEx.Equivalent(new short[] { 0 }, varEquality);

        var inequality = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id != 0).ToArray().Select(o => o.Id);
        var varInequality = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id != zero).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new short[] { 1, 2 }, inequality);
        AssertEx.Equivalent(new short[] { 1, 2 }, varInequality);

        var lessThan = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id < 1).ToArray().Select(o => o.Id);
        var varLessThan = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id < one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new short[] { 0 }, lessThan);
        AssertEx.Equivalent(new short[] { 0 }, varLessThan);

        var lessThanOrEqual = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id <= 1).ToArray().Select(o => o.Id);
        var varLessThanOrEqual = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id <= one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new short[] { 0, 1 }, lessThanOrEqual);
        AssertEx.Equivalent(new short[] { 0, 1 }, varLessThanOrEqual);

        var greaterThan = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id > 1).ToArray().Select(o => o.Id);
        var varGreaterThan = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id > one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new short[] { 2 }, greaterThan);
        AssertEx.Equivalent(new short[] { 2 }, varGreaterThan);

        var greaterThanOrEqual = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id >= 1).ToArray().Select(o => o.Id);
        var varGreaterThanOrEqual = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id >= one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new short[] { 1, 2 }, greaterThanOrEqual);
        AssertEx.Equivalent(new short[] { 1, 2 }, varGreaterThanOrEqual);

        var between = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id > 0 && o.Id < 2).ToArray().Select(o => o.Id);
        var varBetween = _realm.All<PrimaryKeyInt16Object>().Where(o => o.Id > zero && o.Id < two).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new short[] { 1 }, between);
        AssertEx.Equivalent(new short[] { 1 }, varBetween);
    }

    [Fact]
    public void SearchComparingByte()
    {
        _realm.Write(() =>
        {
            _realm.Add(new PrimaryKeyByteObject { Id = 0 });
            _realm.Add(new PrimaryKeyByteObject { Id = 1 });
            _realm.Add(new PrimaryKeyByteObject { Id = 2 });
        });

        byte zero = 0;
        byte one = 1;
        byte two = 2;

        var equality = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id == 0).ToArray().Select(o => o.Id);
        var varEquality = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id == zero).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new byte[] { 0 }, equality);
        AssertEx.Equivalent(new byte[] { 0 }, varEquality);

        var inequality = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id != 0).ToArray().Select(o => o.Id);
        var varInequality = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id != zero).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new byte[] { 1, 2 }, inequality);
        AssertEx.Equivalent(new byte[] { 1, 2 }, varInequality);

        var lessThan = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id < 1).ToArray().Select(o => o.Id);
        var varLessThan = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id < one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new byte[] { 0 }, lessThan);
        AssertEx.Equivalent(new byte[] { 0 }, varLessThan);

        var lessThanOrEqual = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id <= 1).ToArray().Select(o => o.Id);
        var varLessThanOrEqual = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id <= one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new byte[] { 0, 1 }, lessThanOrEqual);
        AssertEx.Equivalent(new byte[] { 0, 1 }, varLessThanOrEqual);

        var greaterThan = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id > 1).ToArray().Select(o => o.Id);
        var varGreaterThan = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id > one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new byte[] { 2 }, greaterThan);
        AssertEx.Equivalent(new byte[] { 2 }, varGreaterThan);

        var greaterThanOrEqual = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id >= 1).ToArray().Select(o => o.Id);
        var varGreaterThanOrEqual = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id >= one).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new byte[] { 1, 2 }, greaterThanOrEqual);
        AssertEx.Equivalent(new byte[] { 1, 2 }, varGreaterThanOrEqual);

        var between = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id > 0 && o.Id < 2).ToArray().Select(o => o.Id);
        var varBetween = _realm.All<PrimaryKeyByteObject>().Where(o => o.Id > zero && o.Id < two).ToArray().Select(o => o.Id);
        AssertEx.Equivalent(new byte[] { 1 }, between);
        AssertEx.Equivalent(new byte[] { 1 }, varBetween);
    }

    [Fact]
    public void SearchComparingConstants()
    {
        // Verify that constants in LINQ work
        var equality = _realm.All<Person>().Where(p => p.Salary == Constants.SixtyThousandConstant).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);
    }

    [Fact]
    public void SearchComparingStaticFields()
    {
        // Verify that static field in LINQ work
        var equality = _realm.All<Person>().Where(p => p.Salary == Constants.SixtyThousandField).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);
    }

    [Fact]
    public void SearchComparingStaticProperties()
    {
        // Verify that static properties in LINQ work
        var equality = _realm.All<Person>().Where(p => p.Salary == Constants.SixtyThousandProperty).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);
    }

    [Fact]
    public void SearchComparingInstanceFields()
    {
        var constants = new InstanceConstants();

        // Verify that instance fields in LINQ work
        var equality = _realm.All<Person>().Where(p => p.Salary == constants.SixtyThousandField).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);
    }

    [Fact]
    public void SearchComparingInstanceProperties()
    {
        var constants = new InstanceConstants();

        // Verify that instance properties in LINQ work
        var equality = _realm.All<Person>().Where(p => p.Salary == constants.SixtyThousandProperty).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);
    }

    [Fact]
    public void SearchComparingNestedInstanceFields()
    {
        var constants = new NestedConstants();

        // Verify that nested instance fields in LINQ work
        var equality = _realm.All<Person>().Where(p => p.Salary == constants.InstanceConstants.SixtyThousandField).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);
    }

    [Fact]
    public void SearchComparingNestedInstanceProperties()
    {
        var constants = new NestedConstants();

        // Verify that nested instance properties in LINQ work
        var equality = _realm.All<Person>().Where(p => p.Salary == constants.InstanceConstants.SixtyThousandProperty).ToArray();
        Assert.Equal(1, equality.Length);
        Assert.Equal("John Doe", equality[0].FullName);
    }

    [Fact]
    public void SearchComparingObjects()
    {
        var rex = new Dog
        {
            Name = "Rex"
        };

        var peter = new Owner
        {
            Name = "Peter",
            TopDog = rex
        };

        var george = new Owner
        {
            Name = "George",
            TopDog = rex
        };

        var sharo = new Dog
        {
            Name = "Sharo"
        };

        var ivan = new Owner
        {
            Name = "Ivan",
            TopDog = sharo
        };

        _realm.Write(() =>
        {
            _realm.Add(peter);
            _realm.Add(george);
            _realm.Add(ivan);
        });

        var rexOwners = _realm.All<Owner>().Where(o => o.TopDog == rex);
        Assert.Equal(2, rexOwners.Count());

        var sharoOwners = _realm.All<Owner>().Where(o => o.TopDog != rex);
        Assert.Equal(1, sharoOwners.Count());
        Assert.Equal("Ivan", sharoOwners.Single().Name);
    }

    [Fact]
    public void SearchComparingObjects_WhenObjectIsUnmanaged_ShouldFail()
    {
        var rex = new Dog { Name = "Rex" };
        Assert.Contains("should be a managed RealmObjectBase", Assert.Throws<NotSupportedException>(() => _realm.All<Owner>().Where(o => o.TopDog == rex).ToArray()).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SearchComparingObjects_WhenObjectIsDeleted_ShouldFail()
    {
        var rex = new Dog { Name = "Rex" };
        _realm.Write(() =>
        {
            _realm.Add(rex);
        });

        Assert.Null(Record.Exception(() => _realm.All<Owner>().Where(o => o.TopDog == rex).ToArray()));

        _realm.Write(() =>
        {
            _realm.Remove(rex);
        });

        Assert.Contains("should be a managed RealmObjectBase", Assert.Throws<NotSupportedException>(() => _realm.All<Owner>().Where(o => o.TopDog == rex).ToArray()).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void StringSearch_Equals_CaseSensitivityTests()
    {
        MakeThreePatricks();

        // case sensitive
        var equalequal_patrick = _realm.All<Person>().Where(p => p.FirstName == "patrick").Count();
        Assert.Equal(2, equalequal_patrick);

        // case sensitive
        var notequal_patrick = _realm.All<Person>().Where(p => p.FirstName != "patrick").Count();
        Assert.Equal(1, notequal_patrick);

        // case sensitive
        var equals_patrick = _realm.All<Person>().Where(p => p.FirstName!.Equals("patrick")).Count();
        Assert.Equal(2, equals_patrick);

        // case sensitive
        var notequals_patrick = _realm.All<Person>().Where(p => !p.FirstName!.Equals("patrick")).Count();
        Assert.Equal(1, notequals_patrick);

        // ignore case
        var equals_ignorecase_patrick = _realm.All<Person>().Where(p => p.FirstName!.Equals("patrick", StringComparison.OrdinalIgnoreCase)).Count();
        Assert.Equal(3, equals_ignorecase_patrick);

        // ignore case
        var notequals_ignorecase_patrick = _realm.All<Person>().Where(p => !p.FirstName!.Equals("patrick", StringComparison.OrdinalIgnoreCase)).Count();
        Assert.Equal(0, notequals_ignorecase_patrick);

        // case sensitive
        var equals_ordinal_patrick = _realm.All<Person>().Where(p => p.FirstName!.Equals("patrick", StringComparison.Ordinal)).Count();
        Assert.Equal(2, equals_ordinal_patrick);

        // case sensitive
        var equals_ordinal_Patrick = _realm.All<Person>().Where(p => p.FirstName!.Equals("Patrick", StringComparison.Ordinal)).Count();
        Assert.Equal(0, equals_ordinal_Patrick);

        // case sensitive
        var equals_ordinal_patRick = _realm.All<Person>().Where(p => p.FirstName!.Equals("patRick", StringComparison.Ordinal)).Count();
        Assert.Equal(1, equals_ordinal_patRick);

        // case sensitive
        var notequals_ordinal_patrick = _realm.All<Person>().Where(p => !p.FirstName!.Equals("patrick", StringComparison.Ordinal)).Count();
        Assert.Equal(1, notequals_ordinal_patrick);
    }

    [Fact]
    public void StringSearch_StartsWith_CaseSensitivityTests()
    {
        MakeThreePatricks();

        // case sensitive
        var startswith_patr = _realm.All<Person>().Where(p => p.FirstName!.StartsWith("patr")).Count();
        Assert.Equal(2, startswith_patr);

        // case sensitive
        var startswith_ordinal_patr = _realm.All<Person>().Where(p => p.FirstName!.StartsWith("patr", StringComparison.Ordinal)).Count();
        Assert.Equal(2, startswith_ordinal_patr);

        // ignore case
        var startswith_ignorecase_patr = _realm.All<Person>().Where(p => p.FirstName!.StartsWith("patr", StringComparison.OrdinalIgnoreCase)).Count();
        Assert.Equal(3, startswith_ignorecase_patr);
    }

    [Fact]
    public void StringSearch_EndsWith_CaseSensitivityTests()
    {
        MakeThreePatricks();

        // case sensitive
        var endswith_rick = _realm.All<Person>().Where(p => p.FirstName!.EndsWith("rick")).Count();
        Assert.Equal(2, endswith_rick);

        // case sensitive
        var endswith_ordinal_rick = _realm.All<Person>().Where(p => p.FirstName!.EndsWith("rick", StringComparison.Ordinal)).Count();
        Assert.Equal(2, endswith_ordinal_rick);

        // ignore case
        var endswith_ignorecase_rick = _realm.All<Person>().Where(p => p.FirstName!.EndsWith("rick", StringComparison.OrdinalIgnoreCase)).Count();
        Assert.Equal(3, endswith_ignorecase_rick);
    }

    [Fact]
    public void StringSearch_Contains_CaseSensitivityTests()
    {
        MakeThreePatricks();

        // case sensitive
        Assert.Equal(2, _realm.All<Person>().Where(p => p.FirstName!.Contains("atri")).Count());
        Assert.Equal(2, _realm.All<Person>().Where(p => p.FirstName!.Contains("atri")).ToArray().Length);

        // case sensitive
        Assert.Equal(2, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, "atri", StringComparison.Ordinal)).Count());
        Assert.Equal(2, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, "atri", StringComparison.Ordinal)).ToArray().Length);

        // ignore case
        Assert.Equal(3, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, "atri", StringComparison.OrdinalIgnoreCase)).Count());
        Assert.Equal(3, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, "atri", StringComparison.OrdinalIgnoreCase)).ToArray().Length);
    }

    [Fact]
    public void StringSearch_Contains_NonLiteral_CaseSensitivityTests()
    {
        MakeThreePatricks();

        var searchString = "atri";

        // case sensitive
        Assert.Equal(2, _realm.All<Person>().Where(p => p.FirstName!.Contains(searchString)).Count());
        Assert.Equal(2, _realm.All<Person>().Where(p => p.FirstName!.Contains(searchString)).ToArray().Length);

        // case sensitive
        Assert.Equal(2, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, searchString, StringComparison.Ordinal)).Count());
        Assert.Equal(2, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, searchString, StringComparison.Ordinal)).ToArray().Length);

        // ignore case
        Assert.Equal(3, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, searchString, StringComparison.OrdinalIgnoreCase)).Count());
        Assert.Equal(3, _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, searchString, StringComparison.OrdinalIgnoreCase)).ToArray().Length);
    }

    [Fact]
    public void StringSearch_InvalidStringComparisonTests()
    {
        MakeThreePatricks();

        Assert.Throws<NotSupportedException>(() =>
        {
            _realm.All<Person>().Where(p => p.FirstName!.Equals("patrick", StringComparison.CurrentCulture)).Count();
        });

        Assert.Throws<NotSupportedException>(() =>
        {
            _realm.All<Person>().Where(p => p.FirstName!.Equals("patrick", StringComparison.CurrentCultureIgnoreCase)).Count();
        });

        Assert.Throws<NotSupportedException>(() =>
        {
            _realm.All<Person>().Where(p => p.FirstName!.Equals("patrick", StringComparison.InvariantCulture)).Count();
        });

        Assert.Throws<NotSupportedException>(() =>
        {
            _realm.All<Person>().Where(p => p.FirstName!.Equals("patrick", StringComparison.InvariantCultureIgnoreCase)).Count();
        });

        Assert.Throws<NotSupportedException>(() =>
        {
            _realm.All<Person>().Where(p => p.FirstName!.StartsWith("pat", StringComparison.CurrentCulture)).Count();
        });

        Assert.Throws<NotSupportedException>(() =>
        {
            _realm.All<Person>().Where(p => p.FirstName!.EndsWith("rick", StringComparison.CurrentCulture)).Count();
        });

        Assert.Throws<NotSupportedException>(() =>
        {
            _realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, "atri", StringComparison.CurrentCulture)).Count();
        });
    }

    [Theory]
    [TestCaseSource(nameof(LikeTestValues))]
    public void StringSearch_LikeTests(string str, string pattern, bool caseSensitive, bool expected)
    {
        _realm.Write(() => _realm.Add(new IntPrimaryKeyWithValueObject { Id = 1, StringValue = str }));

        var regularQuery = _realm.All<IntPrimaryKeyWithValueObject>().Where(o => QueryMethods.Like(o.StringValue, pattern, caseSensitive));
        var negatedQuery = _realm.All<IntPrimaryKeyWithValueObject>().Where(o => !QueryMethods.Like(o.StringValue, pattern, caseSensitive));

        if (expected)
        {
            Assert.Equal(1, regularQuery.Count());
            Assert.Equal(1, regularQuery.Single().Id);

            Assert.Equal(0, negatedQuery.Count());
        }
        else
        {
            Assert.Equal(0, regularQuery.Count());

            Assert.Equal(1, negatedQuery.Count());
            Assert.Equal(1, negatedQuery.Single().Id);
        }
    }

    public static object?[] LikeTestValues =
    {
        new object?[] { "abc", "ab", false, false },
        new object?[] { "abc", string.Empty, false, false },
        new object?[] { string.Empty, string.Empty, true, true },
        new object?[] { string.Empty, string.Empty, false, true },
        new object?[] { null, string.Empty, true, false },
        new object?[] { null, string.Empty, false, false },
        new object?[] { string.Empty, null, true, false },
        new object?[] { string.Empty, null, false, false },
        new object?[] { null, null, true, true },
        new object?[] { null, null, false, true },
        new object?[] { null, "*", true, false },
        new object?[] { null, "*", false, false },
        new object?[] { string.Empty, "*", true, true },
        new object?[] { string.Empty, "*", false, true },
        new object?[] { string.Empty, "?", true, false },
        new object?[] { string.Empty, "?", false, false },

        new object?[] { "abc", "*a*", true, true },
        new object?[] { "abc", "*b*", true, true },
        new object?[] { "abc", "*c", true, true },
        new object?[] { "abc", "ab*", true, true },
        new object?[] { "abc", "*bc", true, true },
        new object?[] { "abc", "a*bc", true, true },
        new object?[] { "abc", "*abc*", true, true },
        new object?[] { "abc", "*d*", true, false },
        new object?[] { "abc", "aabc", true, false },
        new object?[] { "abc", "b*bc", true, false },

        new object?[] { "abc", "a??", true, true },
        new object?[] { "abc", "?b?", true, true },
        new object?[] { "abc", "*?c", true, true },
        new object?[] { "abc", "ab?", true, true },
        new object?[] { "abc", "?bc", true, true },
        new object?[] { "abc", "?d?", true, false },
        new object?[] { "abc", "?abc", true, false },
        new object?[] { "abc", "b?bc", true, false },

        new object?[] { "abc", "*C*", true, false },
        new object?[] { "abc", "*c*", false, true },
        new object?[] { "abc", "*C*", false, true },
    };

    [Fact]
    public void AnySucceeds()
    {
        Assert.True(_realm.All<Person>().Where(p => p.Latitude > 50).Any());
        Assert.True(_realm.All<Person>().Where(p => p.Score > 0).Any());
        Assert.True(_realm.All<Person>().Where(p => p.IsInteresting == false).Any());
        Assert.True(_realm.All<Person>().Where(p => p.FirstName == "John").Any());
    }

    [Fact]
    public void AnyFails()
    {
        Assert.False(_realm.All<Person>().Where(p => p.Latitude > 100).Any());
        Assert.False(_realm.All<Person>().Where(p => p.Score > 50000).Any());
        Assert.False(_realm.All<Person>().Where(p => p.FirstName == "Samantha").Any());
    }

    [Fact]
    public void SingleFailsToFind()
    {
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Single(p => p.Latitude > 100));
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Where(p => p.Latitude > 100).Single());
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Single(p => p.Score > 50000));
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Single(p => p.FirstName == "Samantha"));
    }

    [Fact]
    public void SingleFindsTooMany()
    {
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Where(p => p.Latitude == 50).Single());
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Single(p => p.Score != 100.0f));
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Single(p => p.FirstName == "John"));
    }

    [Fact]
    public void SingleWorks()
    {
        var s0 = _realm.All<Person>().Single(p => p.Longitude < -70.0 && p.Longitude > -90.0);
        Assert.Equal("john@doe.com", s0.Email);

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).Single();
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().Single(p => p.FirstName == "Peter");
        Assert.Equal("Peter", s2.FirstName);
    }

    [Fact]
    public void SingleOrDefaultWorks()
    {
        var s0 = _realm.All<Person>().SingleOrDefault(p => p.Longitude < -70.0 && p.Longitude > -90.0)!;
        Assert.Equal("john@doe.com", s0.Email);

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).SingleOrDefault()!;
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().SingleOrDefault(p => p.FirstName == "Peter")!;
        Assert.Equal("Peter", s2.FirstName);
    }

    [Fact]
    public void SingleOrDefaultReturnsDefault()
    {
        var expectedDef = _realm.All<Person>().SingleOrDefault(p => p.FirstName == "Zaphod");
        Assert.Null(expectedDef);

        expectedDef = _realm.All<Person>().Where(p => p.FirstName == "Just Some Guy").SingleOrDefault();
        Assert.Null(expectedDef);
    }

    [Fact]
    public void FirstFailsToFind()
    {
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().First(p => p.Latitude > 100));
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Where(p => p.Latitude > 100).First());
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().First(p => p.FirstName == "Samantha"));
    }

    [Fact]
    public void FirstWorks()
    {
        var s0 = _realm.All<Person>().First(p => p.Longitude < -70.0 && p.Longitude > -90.0);
        Assert.Equal("john@doe.com", s0.Email);

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).First();
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().First(p => p.FirstName == "John");
        Assert.Equal("John", s2.FirstName);
    }

    [Fact]
    public void FirstOrDefaultWorks()
    {
        var s0 = _realm.All<Person>().FirstOrDefault(p => p.Longitude < -70.0 && p.Longitude > -90.0)!;
        Assert.Equal("john@doe.com", s0.Email);

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).FirstOrDefault()!;
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().FirstOrDefault(p => p.FirstName == "John")!;
        Assert.Equal("John", s2.FirstName);
    }

    [Fact]
    public void FirstOrDefaultReturnsDefault()
    {
        var expectedDef = _realm.All<Person>().FirstOrDefault(p => p.FirstName == "Zaphod");
        Assert.Null(expectedDef);

        expectedDef = _realm.All<Person>().Where(p => p.FirstName == "Just Some Guy").FirstOrDefault();
        Assert.Null(expectedDef);

        expectedDef = _realm.All<Person>()
                            .Where(p => p.FirstName == "Just Some Guy")
                            .OrderByDescending(p => p.FirstName)
                            .FirstOrDefault();

        Assert.Null(expectedDef);
    }

    [Fact]
    public void LastFailsToFind()
    {
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Last(p => p.Latitude > 100));
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Where(p => p.Latitude > 100).Last());
        Assert.Throws<InvalidOperationException>(() => _realm.All<Person>().Last(p => p.LastName == "Samantha"));
    }

    [Fact]
    public void LastWorks()
    {
        var s0 = _realm.All<Person>().Last(p => p.Longitude < -70.0 && p.Longitude > -90.0);
        Assert.Equal("john@doe.com", s0.Email);  // Last same as First when one match

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).Last();
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().Last(p => p.FirstName == "John");
        Assert.Equal("John", s2.FirstName);  // order not guaranteed in two items but know they match this
    }

    [Fact]
    public void LastOrDefaultWorks()
    {
        var s0 = _realm.All<Person>().LastOrDefault(p => p.Longitude < -70.0 && p.Longitude > -90.0)!;
        Assert.Equal("john@doe.com", s0.Email);  // Last same as First when one match

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).LastOrDefault()!;
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().LastOrDefault(p => p.FirstName == "John")!;
        Assert.Equal("John", s2.FirstName);  // order not guaranteed in two items but know they match this
    }

    [Fact]
    public void LastOrDefaultReturnsDefault()
    {
        var expectedDef = _realm.All<Person>().LastOrDefault(p => p.FirstName == "Zaphod");
        Assert.Null(expectedDef);

        expectedDef = _realm.All<Person>().Where(p => p.FirstName == "Just Some Guy").LastOrDefault();
        Assert.Null(expectedDef);
    }

    [Fact]
    public void ElementAtOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _realm.All<Person>().Where(p => p.Latitude > 140).ElementAt(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => _realm.All<Person>().Where(p => p.FirstName == "Samantha").ElementAt(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => _realm.All<Person>().Where(p => p.FirstName == "Peter").ElementAt(10));
        Assert.Throws<ArgumentOutOfRangeException>(() => _realm.All<Person>().ElementAt(10));
        Assert.Throws<ArgumentOutOfRangeException>(() => _realm.All<Person>().ElementAt(-1));
    }

    [Fact]
    public void ElementAtInRange()
    {
        var s0 = _realm.All<Person>().Where(p => p.Longitude < -70.0 && p.Longitude > -90.0).ElementAt(0);
        Assert.Equal("john@doe.com", s0.Email);

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).ElementAt(0);
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().Where(p => p.FirstName == "John").ElementAt(1);
        Assert.Equal("John", s2.FirstName);

        var s3 = _realm.All<Person>().ElementAt(2);
        Assert.Equal("Peter", s3.FirstName);
    }

    [Fact]
    public void ElementAtOrDefaultInRange()
    {
        var s0 = _realm.All<Person>().Where(p => p.Longitude < -70.0 && p.Longitude > -90.0).ElementAtOrDefault(0)!;
        Assert.Equal("john@doe.com", s0.Email);

        var s1 = _realm.All<Person>().Where(p => p.Score == 100.0f).ElementAtOrDefault(0)!;
        Assert.Equal("john@doe.com", s1.Email);

        var s2 = _realm.All<Person>().Where(p => p.FirstName == "John").ElementAtOrDefault(1)!;
        Assert.Equal("John", s2.FirstName);

        var s3 = _realm.All<Person>().ElementAtOrDefault(2)!;
        Assert.Equal("Peter", s3.FirstName);
    }

    [Fact]
    public void ElementAtOrDefaultReturnsDefault()
    {
        var expectedDef = _realm.All<Person>().Where(p => p.FirstName == "Just Some Guy").ElementAtOrDefault(0);
        Assert.Null(expectedDef);
    }

    [Fact]
    public void ElementAt_SortedViaLINQ()
    {
        var query = _realm.All<Person>().OrderByDescending(p => p.FirstName).ThenBy(p => p.LastName);
        var arr = query.ToArray();
        Assert.Equal(arr[0].FullName, query.ElementAt(0).FullName);
        Assert.Equal(arr[1].FullName, query.ElementAt(1).FullName);
        Assert.Equal(arr[2].FullName, query.ElementAt(2).FullName);
    }

    [Fact]
    public void ElementAt_SortedViaStringQuery()
    {
        var query = _realm.All<Person>().Filter("TRUEPREDICATE SORT(FirstName DESC, LastName ASC)");
        var arr = query.ToArray();
        Assert.Equal(arr[0].FullName, query.ElementAt(0).FullName);
        Assert.Equal(arr[1].FullName, query.ElementAt(1).FullName);
        Assert.Equal(arr[2].FullName, query.ElementAt(2).FullName);
    }

    [Fact]
    public void ChainedWhereFirst()
    {
        var moderateScorers = _realm.All<Person>().Where(p => p.Score >= 20.0f && p.Score <= 100.0f);
        var johnScorer = moderateScorers.Where(p => p.FirstName == "John").First();
        Assert.NotNull(johnScorer);
        Assert.Equal(100.0f, johnScorer.Score);
        Assert.Equal("John Doe", johnScorer.FullName);
    }

    [Fact]
    public void ChainedWhereFirstWithPredicate()
    {
        var moderateScorers = _realm.All<Person>().Where(p => p.Score >= 20.0f && p.Score <= 100.0f);
        var johnScorer = moderateScorers.First(p => p.FirstName == "John");
        Assert.NotNull(johnScorer);
        Assert.Equal(100.0f, johnScorer.Score);
        Assert.Equal("John Doe", johnScorer.FullName);
    }

    [Fact]
    public void ChainedWhereAnyTrue()
    {
        var moderateScorers = _realm.All<Person>().Where(p => p.Score >= 20.0f && p.Score <= 100.0f);
        var hasJohn = moderateScorers.Where(p => p.FirstName == "John").Any();
        Assert.True(hasJohn);
    }

    [Fact]
    public void ChainedWhereAnyFalse()
    {
        var moderateScorers = _realm.All<Person>().Where(p => p.Score >= 20.0f && p.Score <= 100.0f);
        var hasJohnSmith = moderateScorers.Where(p => p.LastName == "Smith").Any();
        Assert.False(hasJohnSmith);
    }

    [Fact]
    public void ChainedWhereAnyWithPredicateTrue()
    {
        var moderateScorers = _realm.All<Person>().Where(p => p.Score >= 20.0f && p.Score <= 100.0f);
        var hasJohn = moderateScorers.Any(p => p.FirstName == "John");
        Assert.True(hasJohn);
    }

    [Fact]
    public void ChainedWhereAnyWithPredicateFalse()
    {
        var moderateScorers = _realm.All<Person>().Where(p => p.Score >= 20.0f && p.Score <= 100.0f);
        var hasJohnSmith = moderateScorers.Any(p => p.LastName == "Smith");
        Assert.False(hasJohnSmith);
    }

    #region [MapTo] Test cases

    [Fact]
    public void Where_WhenPropertyIsMappedTo_FiltersCorrectly()
    {
        var objs = MakeThreeMappedObjects();

        Assert.Equal(2, objs.Count(o => o.Name!.StartsWith("p", StringComparison.OrdinalIgnoreCase)));
        Assert.Equal(1, objs.Count(o => o.Id > 2));
    }

    [Fact]
    public void OrderBy_WhenPropertyIsMappedTo_OrderdsCorrectly()
    {
        var objs = MakeThreeMappedObjects();

        var objsById = objs.OrderByDescending(o => o.Id).ToArray().Select(o => o.Id);

        Assert.Equal(new[] { 3, 2, 1 }, objsById);

        var objsByName = objs.OrderBy(o => o.Name).ToArray().Select(o => o.Id);

        Assert.Equal(new[] { 3, 2, 1 }, objsByName);
    }

    [Fact]
    public void Where_WhenTypeIsMappedTo_FiltersCorrectly()
    {
        var first = _realm.Write(() =>
        {
            var result = _realm.Add(new RemappedTypeObject
            {
                Id = 1,
                StringValue = "1"
            });

            _realm.Add(new RemappedTypeObject
            {
                Id = 2,
                StringValue = "2",
                MappedLink = result,
                NormalLink = result
            });

            _realm.Add(new RemappedTypeObject
            {
                Id = 3,
                StringValue = "3",
                MappedLink = result,
                NormalLink = result
            });

            return result;
        });

        var normalLinks = _realm.All<RemappedTypeObject>()
                                .Where(o => o.NormalLink == first)
                                .ToArray()
                                .Select(n => n.Id);
        AssertEx.Equivalent(new[] { 2, 3 }, normalLinks);

        var mappedLinks = _realm.All<RemappedTypeObject>()
                                .Where(o => o.MappedLink == first)
                                .ToArray()
                                .Select(n => n.Id);
        AssertEx.Equivalent(new[] { 2, 3 }, mappedLinks);

        var mappedLinksAndStringValue = _realm.All<RemappedTypeObject>()
                                              .Where(o => o.MappedLink == first && o.StringValue!.StartsWith("2"))
                                              .ToArray()
                                              .Select(n => n.Id);
        AssertEx.Equivalent(new[] { 2 }, mappedLinksAndStringValue);

        var normalBacklinks = first.NormalBacklink
                                   .Where(m => m.StringValue!.StartsWith("2"))
                                   .ToArray()
                                   .Select(n => n.Id);
        AssertEx.Equivalent(new[] { 2 }, normalBacklinks);

        var mappedBacklinks = first.MappedBacklink
                                   .Where(m => m.StringValue!.StartsWith("3"))
                                   .ToArray()
                                   .Select(n => n.Id);
        AssertEx.Equivalent(new[] { 3 }, mappedBacklinks);
    }

    #endregion

    [Fact]
    public void ObjectComparison_WhenUsingNull_ShouldWork()
    {
        var ivar = new Owner
        {
            Name = "Ivar the Dogless"
        };

        _realm.Write(() =>
        {
            _realm.Add(ivar);
            _realm.Add(new Owner
            {
                Name = "John the Dogful",
                TopDog = new Dog
                {
                    Name = "Little Johny"
                }
            });
        });

        var nullTopDogs = _realm.All<Owner>()
                                .Where(x => x.TopDog == null)
                                .ToArray();

        Assert.Equal(1, nullTopDogs.Length);
        Assert.Equal(ivar, nullTopDogs.Single());

        var notNullTopDogs = _realm.All<Owner>()
                                   .Where(x => x.TopDog != null)
                                   .ToArray();

        Assert.Equal(1, notNullTopDogs.Length);
        Assert.NotEqual(ivar, notNullTopDogs.Single());
    }

    [Fact]
    public void Queryable_IndexOf_ShouldWork()
    {
        var item1 = new IntPrimaryKeyWithValueObject { Id = 1, StringValue = "BBB" };
        var item2 = new IntPrimaryKeyWithValueObject { Id = 2, StringValue = "AAA" };
        _realm.Write(() =>
        {
            _realm.RemoveAll<IntPrimaryKeyWithValueObject>();

            _realm.Add(item1);
            _realm.Add(item2);
        });

        var query = _realm.All<IntPrimaryKeyWithValueObject>().AsRealmCollection();
        Assert.Equal(0, query.IndexOf(item1));
        Assert.Equal(1, query.IndexOf(item2));

        var sortedQuery = _realm.All<IntPrimaryKeyWithValueObject>().OrderBy(i => i.StringValue).AsRealmCollection();
        Assert.Equal(0, sortedQuery.IndexOf(item2));
        Assert.Equal(1, sortedQuery.IndexOf(item1));
    }

    [Fact]
    public void Queryable_IndexOf_WhenObjectIsNotManaged_ShouldThrow()
    {
        var query = _realm.All<IntPrimaryKeyWithValueObject>().AsRealmCollection();
        var nonManagedItem = new IntPrimaryKeyWithValueObject();
        Assert.Equal(-1, query.IndexOf(nonManagedItem));
    }

    [Fact]
    public void Queryable_IndexOf_WhenObjectBelongsToADifferentRealm_ShouldThrow()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        using var otherRealm = GetRealm(config);
        var otherRealmItem = new IntPrimaryKeyWithValueObject { Id = 1 };
        otherRealm.Write(() =>
        {
            otherRealm.Add(otherRealmItem);
        });

        var query = _realm.All<IntPrimaryKeyWithValueObject>().AsRealmCollection();
        Assert.ThrowsAny<RealmObjectManagedByAnotherRealmException>(() => query.IndexOf(otherRealmItem));
    }

    [Fact]
    public void Queryable_IndexOf_WhenNull_ShouldNotThrow()
    {
        var query = _realm.All<IntPrimaryKeyWithValueObject>().AsRealmCollection();
        Assert.Equal(-1, query.IndexOf(null));
    }

    [Fact]
    public void Queryable_IndexOf_WhenDifferentType_ShouldThrow()
    {
        var query = _realm.All<IntPrimaryKeyWithValueObject>().AsRealmCollection();
        Assert.ThrowsAny<ArgumentException>(() => query.IndexOf(123));
    }

    [Fact]
    public void Queryable_ToString_SerializesTheQuery()
    {
        var query = _realm.All<IntPrimaryKeyWithValueObject>().Where(o => QueryMethods.Contains(o.StringValue, "foo", StringComparison.OrdinalIgnoreCase));
        var description = query.ToString();

        Assert.Contains("StringValue CONTAINS[c] \"foo\"", description, StringComparison.Ordinal);
    }

    // Captured booleans become constants before translation; they used to be dropped from the predicate,
    // so Count/Any/First returned rows they should not have.
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    public void ClosureBool_AndAlso_AppliesToAllOperators(bool enabled, int expected)
    {
        var query = _realm.All<Person>().Where(p => enabled && p.IsInteresting);

        Assert.Equal(expected, query.Count());
        Assert.Equal(expected, query.ToList().Count);
        Assert.Equal(expected, _realm.All<Person>().Count(p => enabled && p.IsInteresting));
        Assert.Equal(expected > 0, _realm.All<Person>().Any(p => enabled && p.IsInteresting));
        Assert.Equal(expected > 0, _realm.All<Person>().FirstOrDefault(p => p.IsInteresting && enabled) != null);
        Assert.Equal(expected, _realm.All<Person>().Where(p => p.IsInteresting && enabled).ToList().Count);
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 2)]
    public void ClosureBool_OrElse_AppliesToAllOperators(bool includeAll, int expected)
    {
        var query = _realm.All<Person>().Where(p => includeAll || p.IsInteresting);

        Assert.Equal(expected, query.Count());
        Assert.Equal(expected, query.ToList().Count);
        Assert.Equal(expected, _realm.All<Person>().Count(p => p.IsInteresting || includeAll));
        Assert.Equal(expected, _realm.All<Person>().Where(p => p.IsInteresting || includeAll).ToList().Count);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 3)]
    public void ClosureBool_Negated(bool onlyBoring, int expected)
    {
        Assert.Equal(expected, _realm.All<Person>().Count(p => !onlyBoring || !p.IsInteresting));
        Assert.Equal(expected, _realm.All<Person>().Where(p => !(onlyBoring && p.IsInteresting) && (!onlyBoring || !p.IsInteresting)).ToList().Count);
    }

    [Theory]
    [InlineData("", 3)]
    [InlineData(null, 3)]
    [InlineData("Jam", 1)]
    [InlineData("xyz", 0)]
    public void SearchBoxPattern_FiltersOnlyWhenSearchIsSet(string? search, int expected)
    {
        var query = _realm.All<Person>().Where(p => string.IsNullOrEmpty(search) || p.LastName!.Contains(search!, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(expected, query.ToList().Count);
        Assert.Equal(expected, query.Count());
    }

    [Fact]
    public void LiteralFalse_MatchesNothing()
    {
        var query = _realm.All<Person>().Where(p => false);

        Assert.Empty(query.ToList());
        Assert.Equal(0, query.Count());
        Assert.False(query.Any());
        Assert.Null(query.FirstOrDefault());
        Assert.Null(query.LastOrDefault());
        Assert.Null(query.SingleOrDefault());
        Assert.Null(query.ElementAtOrDefault(0));
        Assert.Throws<InvalidOperationException>(() => query.First());
        Assert.Equal(0, query.AsRealmCollection().Count);

        Assert.Equal(0, _realm.All<Person>().OrderBy(p => p.FirstName).Where(p => false).Where(p => p.IsInteresting).Count());
        Assert.Empty(_realm.All<Person>().Where(p => p.IsInteresting).Where(p => false).OrderBy(p => p.FirstName).ToList());
        Assert.Equal(3, _realm.All<Person>().Where(p => true).ToList().Count);
    }

    [Fact]
    public void LiteralFalse_StaysEmptyAfterWrites()
    {
        var results = _realm.All<Person>().Where(p => false).AsRealmCollection();
        Assert.Empty(results);

        _realm.Write(() => _realm.Add(new Person { FirstName = "Added" }));

        Assert.Empty(results);
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public void Conditional_WithCapturedTest_PicksBranch(bool byFirstName, int expected)
    {
        var query = _realm.All<Person>().Where(p => byFirstName ? p.FirstName == "John" : p.LastName == "Jameson");

        Assert.Equal(expected, query.ToList().Count);
        Assert.Equal(expected, query.Count());
    }

    [Fact]
    public void In_Array_MatchesAnyValue()
    {
        var names = new[] { "Smith", "Jameson" };
        var query = _realm.All<Person>().Where(p => names.Contains(p.LastName));

        Assert.Equal("Jameson,Smith", string.Join(",", query.ToList().Select(p => p.LastName).OrderBy(n => n)));
        Assert.Equal(2, query.Count());
        Assert.Equal(2, _realm.All<Person>().Count(p => new[] { "John" }.Contains(p.FirstName)));
    }

    [Fact]
    public void In_ListHashSetAndEnumerable_MatchAnyValue()
    {
        var names = new List<string?> { "Doe", "Nobody" };
        var salaries = new HashSet<long> { 30000, 87000 };
        IEnumerable<long> enumerable = new List<long> { 60000 };

        Assert.Equal("Doe", _realm.All<Person>().Where(p => names.Contains(p.LastName)).ToList().Single().LastName);
        Assert.Equal(2, _realm.All<Person>().Count(p => salaries.Contains(p.Salary)));
        Assert.Equal(1, _realm.All<Person>().Where(p => enumerable.Contains(p.Salary)).ToList().Count);
    }

    [Fact]
    public void In_WithNullValue_MatchesNullProperty()
    {
        var addresses = new List<string?> { null, string.Empty };

        Assert.Equal("Doe,Jameson", string.Join(",", _realm.All<Person>().Where(p => addresses.Contains(p.OptionalAddress)).ToList().Select(p => p.LastName).OrderBy(n => n)));
    }

    [Fact]
    public void In_CombinedWithOtherConditions()
    {
        var names = new[] { "Smith", "Doe" };

        Assert.Equal(1, _realm.All<Person>().Count(p => !names.Contains(p.LastName)));
        Assert.Equal(1, _realm.All<Person>().Count(p => p.IsInteresting && names.Contains(p.LastName)));
        Assert.Equal(3, _realm.All<Person>().Where(p => p.Salary > 80000 || names.Contains(p.LastName)).ToList().Count);
        Assert.Equal("Doe", _realm.All<Person>().Where(p => names.Contains(p.LastName)).OrderByDescending(p => p.Salary).First().LastName);
    }

    [Fact]
    public void In_EmptyCollection_MatchesNothing()
    {
        var none = Array.Empty<string>();

        Assert.Empty(_realm.All<Person>().Where(p => none.Contains(p.LastName)).ToList());
        Assert.Equal(0, _realm.All<Person>().Count(p => none.Contains(p.LastName)));
        Assert.Equal(2, _realm.All<Person>().Count(p => p.IsInteresting || none.Contains(p.LastName)));
        Assert.Equal(3, _realm.All<Person>().Where(p => !none.Contains(p.LastName)).ToList().Count);
    }

    [Fact]
    public void In_LargeCollection()
    {
        // 0, 10, ..., 99990: 10,000 values that include all three salaries (30000, 60000, 87000).
        var salaries = Enumerable.Range(0, 10000).Select(i => (long)i * 10).ToList();

        Assert.Equal(3, _realm.All<Person>().Count(p => salaries.Contains(p.Salary)));
    }

    [Fact]
    public void In_ManagedObjects_MatchesLinks()
    {
        Dog rex = null!;
        _realm.Write(() =>
        {
            rex = _realm.Add(new Dog { Name = "Rex" });
            var fido = _realm.Add(new Dog { Name = "Fido" });
            _realm.Add(new Owner { Name = "Alice", TopDog = rex });
            _realm.Add(new Owner { Name = "Bob", TopDog = fido });
            _realm.Add(new Owner { Name = "Carol" });
        });

        var dogs = new List<Dog> { rex };
        Assert.Equal("Alice", _realm.All<Owner>().Where(o => dogs.Contains(o.TopDog!)).ToList().Single().Name);

        var unmanaged = new List<Dog> { new() { Name = "Ghost" } };
        Assert.Throws<NotSupportedException>(() => _realm.All<Owner>().Where(o => unmanaged.Contains(o.TopDog!)).ToList());
    }

    [Fact]
    public void In_UnsupportedShapes_Throw()
    {
        var names = new[] { "Smith" };

        Assert.Throws<NotSupportedException>(() => _realm.All<Person>().Where(p => names.Contains(p.LastName + "x")).ToList());
        Assert.Throws<NotSupportedException>(() => _realm.All<Person>().Where(p => names.Contains(p.LastName, StringComparer.OrdinalIgnoreCase)).ToList());
    }

    [Fact]
    public void Conditional_DependingOnParameter_MatchesLinqToObjects()
    {
        _realm.Write(() =>
        {
            _realm.Add(new Person { FirstName = "A", IsInteresting = true, Salary = 60000 });
            _realm.Add(new Person { FirstName = "B", IsInteresting = true, Salary = 40000 });
            _realm.Add(new Person { FirstName = "C", IsInteresting = false, Salary = 40000 });
            _realm.Add(new Person { FirstName = "D", IsInteresting = false, Salary = 60000 });
        });

        // The fixture may already hold other people; only the four added here are compared.
        var query = _realm.All<Person>().Where(p => p.FirstName!.Length == 1 && (p.IsInteresting ? p.Salary > 50000 : p.Salary < 50000));

        Assert.Equal(new[] { "A", "C" }, query.ToList().Select(p => p.FirstName).OrderBy(n => n).ToArray());
        Assert.Equal(2, query.Count());
    }

    private IQueryable<RemappedPropertiesObject> MakeThreeMappedObjects()
    {
        _realm.Write(() =>
        {
            _realm.RemoveAll<RemappedPropertiesObject>();

            _realm.Add(new RemappedPropertiesObject
            {
                Id = 1,
                Name = "Peter"
            });

            _realm.Add(new RemappedPropertiesObject
            {
                Id = 2,
                Name = "Patrick"
            });

            _realm.Add(new RemappedPropertiesObject
            {
                Id = 3,
                Name = "George"
            });
        });

        return _realm.All<RemappedPropertiesObject>();
    }

    private void MakeThreePatricks()
    {
        _realm.Write(() =>
        {
            _realm.RemoveAll<Person>();

            _realm.Add(new Person
            {
                FirstName = "patRick"
            });

            _realm.Add(new Person
            {
                FirstName = "patrick"
            });

            _realm.Add(new Person
            {
                FirstName = "patrick"
            });
        });
    }

    private static class Constants
    {
        public const long SixtyThousandConstant = 60000;

        public static readonly long SixtyThousandField = 60000;

        public static long SixtyThousandProperty { get; } = 60000;
    }

    private class NestedConstants
    {
        public InstanceConstants InstanceConstants { get; } = new InstanceConstants();
    }

    private class InstanceConstants
    {
        public readonly long SixtyThousandField = 60000;

        public long SixtyThousandProperty { get; } = 60000;
    }
}
