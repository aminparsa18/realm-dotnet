LINQ support in Realm .NET
=============================

To make a query with Realm, you use the [`Realm.All<T>()`](xref:Realms.Realm.All``1) method to get an [`IQueryable<T>`](xref:System.Linq.IQueryable`1) instance. On this you can then apply the operators listed below.


## Restriction Operators
[`Where`](xref:System.Linq.Queryable.Where``1(System.Linq.IQueryable{``0},System.Linq.Expressions.Expression{System.Func{``0,System.Boolean}})) is supported. [`OfType`](xref:System.Linq.Queryable.OfType``1(System.Linq.IQueryable)) is not but it would be redundant as a query in Realm will always consist of a collection of the class initially specified.

[`Where`](xref:System.Linq.Queryable.Where``1(System.Linq.IQueryable{``0},System.Linq.Expressions.Expression{System.Func{``0,System.Boolean}})) takes a predicate. To see the supported operations for predicates in Realm queries, refer to the [Predicate Operations](#predicate-operations) section.

Example:

```csharp
var oldDogs = realm.All<Dog>().Where(dog => dog.Age > 8);
```

## Ordering Operators
[`OrderBy`](xref:System.Linq.Queryable.OrderBy``2(System.Linq.IQueryable{``0},System.Linq.Expressions.Expression{System.Func{``0,``1}})), [`OrderByDescending`](xref:System.Linq.Queryable.OrderByDescending``2(System.Linq.IQueryable{``0},System.Linq.Expressions.Expression{System.Func{``0,``1}})), [`Thenby`](xref:System.Linq.Queryable.ThenBy``2(System.Linq.IOrderedQueryable{``0},System.Linq.Expressions.Expression{System.Func{``0,``1}})), and [`ThenByDescending`](xref:System.Linq.Queryable.ThenByDescending``2(System.Linq.IOrderedQueryable{``0},System.Linq.Expressions.Expression{System.Func{``0,``1}})) are all supported. [`Reverse`](xref:System.Linq.Queryable.Reverse``1(System.Linq.IQueryable{``0})) is supported directly after an ordering (`OrderBy(...).ThenBy(...).Reverse()`), where it flips every sort direction. Realm has no natural order, so `Reverse` without an `OrderBy` throws. You can order by persisted properties on the class that you are querying and by persisted properties of linked objects, such as `dogs.OrderBy(dog => dog.Owner.FirstName)`.

Calling `OrderBy` or `OrderByDescending` again replaces the previous ordering; use `ThenBy` or `ThenByDescending` to add a secondary key.

Example:

```csharp
var contacts = realm.All<Person>().OrderBy(p => p.LastName).ThenBy(p => p.FirstName);
```

## Conversion Operators
[`ToArray`](xref:System.Linq.Enumerable.ToArray``1(System.Collections.Generic.IEnumerable{``0})), [`ToList`](xref:System.Linq.Enumerable.ToList``1(System.Collections.Generic.IEnumerable{``0})), [`ToDictionary`](xref:System.Linq.Enumerable.ToDictionary*), and [`ToLookup`](xref:System.Linq.Enumerable.ToLookup*) are all supported. [`Cast`](xref:System.Linq.Queryable.Cast``1(System.Linq.IQueryable)) isn't, but it would be redundant as a query in Realm will always consist of a collection of the class initially specified.

Example:

```csharp
var phoneBook = realm.All<Person>().ToDictionary(person => person.PhoneNumber);
```

## Element Operators
All of the main element operators are supported:

* [`First`](xref:System.Linq.Queryable.First*) and [`FirstOrDefault`](xref:System.Linq.Queryable.FirstOrDefault*)
* [`Last`](xref:System.Linq.Queryable.Last*) and [`LastOrDefault`](xref:System.Linq.Queryable.LastOrDefault*)
* [`Single`](xref:System.Linq.Queryable.Single*) and [`SingleOrDefault`](xref:System.Linq.Queryable.SingleOrDefault*)

These methods take an optional predicate. To see the supported operations for predicates in Realm queries, refer to the [Predicate Operations](#predicate-operations) section.

Access to a single element by an index is supported by [`ElementAt`](xref:System.Linq.Queryable.ElementAt*) and [`ElementAtOrDefault`](xref:System.Linq.Queryable.ElementAtOrDefault*).

Note that, as is standard C# behaviour of [default(T)](https://msdn.microsoft.com/en-us/library/xwth0h0d.aspx), the variants `...OrDefault` return a single null [`RealmObject`](xref:Realms.RealmObject) if there is no matching element.

[`DefaultIfEmpty`](xref:System.Linq.Queryable.DefaultIfEmpty*) is supported, with or without a default value. It returns the matching objects, or one `null` (or the default you pass) when there are none. Because that `null` cannot be part of a Realm collection, the result is a sequence evaluated again each time you enumerate it, not a live collection, and operators applied after it run in memory. If you only need the first matching object or `null`, `FirstOrDefault` is simpler.

## Quantifiers
[`Any`](xref:System.Linq.Queryable.Any*) is supported.

[`All`](xref:System.Linq.Queryable.All*) and [`Contains`](xref:System.Linq.Queryable.Contains*) on the query itself are supported too: `query.All(predicate)` is `true` when every row matches (and for an empty query), and `query.Contains(obj)` tells whether a managed object is among the results; an unmanaged or deleted object is never in them. To check whether a property matches one of several values, use `Contains` on a local collection inside the predicate, see [Matching one of several values](#matching-one-of-several-values).

[`Any`](xref:System.Linq.Queryable.Any*) takes an optional predicate. To see the supported operations for predicates in Realm queries, refer to the [Predicate Operations](#predicate-operations) section.

## Aggregate Operators
[`Count`](xref:System.Linq.Queryable.Count*) is supported.

[`LongCount`](xref:System.Linq.Queryable.LongCount*) is supported like `Count`.

[`Sum`](xref:System.Linq.Queryable.Sum*), [`Min`](xref:System.Linq.Queryable.Min*), [`Max`](xref:System.Linq.Queryable.Max*), and [`Average`](xref:System.Linq.Queryable.Average*) are supported with a selector over a persisted property, or a path through links, of type `int`, `long`, `float`, `double`, `decimal` (and their nullable forms); `Min` and `Max` also accept `DateTimeOffset`:

```csharp
var total = realm.All<Order>().Where(o => o.IsPaid).Sum(o => o.Amount);
var newest = realm.All<Note>().Max(n => n.Created);
```

The values are read from the matching objects and aggregated with the LINQ to Objects operator, so the results follow its rules: `null` values are ignored, `Sum` of nothing is `0`, `Min`, `Max` and `Average` of nothing throw `InvalidOperationException` for non-nullable types and return `null` for nullable ones, and integer sums throw `OverflowException` on overflow. This is a single pass over the matching rows, not a native aggregate. To aggregate a list property of each object instead, use the query string: `Filter("ListOfDogs.@max.Age > 4")`. Computed selectors (`o => o.Price * o.Quantity`) and the overloads without a selector are not supported.

[`Count`](xref:System.Linq.Queryable.Count*) takes an optional predicate. To see the supported operations for predicates in Realm queries, refer to the [Predicate Operations](#predicate-operations) section.

<a name="predicate-operations"> </a>
## Predicate Operations

As a general rule, you can only create predicates with conditions that rely on data in Realm. Imagine a class

```csharp
class Person : RealmObject
{
    // Persisted properties
    public string FirstName { get; set; }
    public string LastName { get; set; }

    // Non-persisted property
    public string FullName => FirstName + " " + LastName;
}
```

Given this class, you can create queries with conditions that apply to the `FirstName` and `LastName` properties but not to the `FullName` property. Likewise, properties with the [`[Ignored]`](xref:Realms.IgnoredAttribute) attribute cannot be used.

The property can be on either side of a comparison: `dog.Age > 7` and `7 < dog.Age` are the same query.

### Properties of linked objects
A predicate can read a property of a linked object, including embedded objects, by following the link:

```csharp
var rexOwners = realm.All<Owner>().Where(o => o.TopDog.Name == "Rex");
var notes = realm.All<Note>().Where(n => n.Category != null && n.Category.Name.StartsWith("W"));
```

An object whose link is `null` never matches a comparison on the linked property, so add a `!= null` check when you also want to reason about those rows. Predicates that follow a link are run through Realm's string query language, like the collection predicates below, and combine with everything else on this page.

## Relational Operators
Equality operators can be applied to all property types: [==](https://msdn.microsoft.com/en-us/library/53k8ybth.aspx), [!=](https://msdn.microsoft.com/en-us/library/3tz250sf.aspx)

Furthermore, the following can be used for numerical types: [<](https://msdn.microsoft.com/en-us/library/z5wecxwa.aspx), [<=](https://msdn.microsoft.com/en-us/library/hx063734.aspx), [>](https://msdn.microsoft.com/en-us/library/yxk8751b.aspx), [>=](https://msdn.microsoft.com/en-us/library/a59bsyk4.aspx)

## String Operators
With strings, you can use:
[`Contains`](xref:System.String.Contains*), [`StartsWith`](xref:System.String.StartsWith*), and [`EndsWith`](xref:System.String.EndsWith*), [`Equals`](xref:System.String.Equals*), and [`Like`](xref:Realms.QueryMethods.Like*).

Example:

```csharp
var peopleWhoseNameBeginsWithJ = realm.All<Person>.Where(p => p.FirstName.StartsWith("J"));
```

By default, Realm will perform a case-sensitive comparison, but you can provide [`StringComparison.OrdinalIgnoreCase`](xref:System.StringComparison.OrdinalIgnoreCase) argument to overwrite that. Since there is no overload for `Contains` that accepts `StringComparison` on older .NET frameworks, we've provided a [helper method](xref:Realms.QueryMethods.Contains*) that can be used when querying:

```csharp
var peopleWhoseNameContainsA = realm.All<Person>().Where(p => QueryMethods.Contains(p.FirstName, "a", StringComparison.OrdinalIgnoreCase));
```

The [`Like`](xref:Realms.QueryMethods.Like*) query method can be used to compare a string property against a pattern. `?` and `*` are allowed as wildcard characters, where `?` matches 1 character and `*` matches 0 or more characters:
```csharp
var words = realm.All<Word>().Where(p => QueryMethods.Like(p.Value, "?bc*"));

// Matches abc, cbcde, but not bcd
```

When not used in a query expression, `Like` falls back to using RegEx to enforce the same rules.

## Composition
You can use parentheses and the [||](https://msdn.microsoft.com/en-us/library/6373h346.aspx) and [&&](https://msdn.microsoft.com/en-us/library/2a723cdk.aspx) operators to compose queries.

Example:

```csharp
var PuppyRexes = realm.All<Dog>().Where(dog => dog.Age < 2 && dog.Name == "Rex");
```

Parts of a condition that only use local variables are evaluated before the query runs, so you can switch a filter on and off from your own state. This is useful for search boxes and filter toggles:

```csharp
var search = SearchText; // e.g. bound to a search box
var showArchived = ShowArchived;

var notes = realm.All<Note>().Where(n =>
    (string.IsNullOrEmpty(search) || n.Title.Contains(search, StringComparison.OrdinalIgnoreCase)) &&
    (showArchived || !n.IsArchived));
```

When `search` is empty, the first condition matches every note; otherwise only titles containing it. The conditional operator works the same way when its test only uses local values (`byTitle ? n.Title == text : n.Body == text`); a conditional whose test reads a property (`n.IsPinned ? a : b`) is also supported, see [Collections and backlinks](#collections-and-backlinks).

## Matching one of several values
`Contains` on a local collection checks whether a property equals any of the collection's values, like SQL's `IN`. Arrays, `List<T>`, `HashSet<T>` and other `IEnumerable<T>` collections are supported:

```csharp
var tags = new[] { "work", "home" };
var notes = realm.All<Note>().Where(n => tags.Contains(n.Category));

var ownersOfRex = realm.All<Person>().Where(p => favoriteDogs.Contains(p.Dog)); // a list of managed Dog objects
```

The comparison is the same as `==`: case-sensitive for strings, `null` in the collection matches a `null` property, and objects must be managed. An empty collection matches nothing. The item must be a persisted property (not a computed value), and overloads that take an `IEqualityComparer<T>` are not supported.

<a name="take-and-distinctby"> </a>
## Take and DistinctBy
`Take(n)` limits the results to the first `n` rows and `DistinctBy(key)` keeps the first row for each value of a persisted property (or link path, or an anonymous key such as `new { p.Category, p.Year }`). Both are applied by Realm after filtering and ordering, and the results stay live:

```csharp
// The five most recent notes
var recent = realm.All<Note>().OrderByDescending(n => n.Created).Take(5);

// The newest note per category
var newest = realm.All<Note>().OrderByDescending(n => n.Created).DistinctBy(n => n.Category);
```

Because Realm applies them last, `Where`, `OrderBy`, `ThenBy`, `Reverse` and a second `DistinctBy` after a `Take` (or any filter or ordering after `DistinctBy`) throw `NotSupportedException` instead of returning different rows than LINQ to Objects would. Put the filter and the ordering first.

<a name="collections-and-backlinks"> </a>
## Collections and backlinks
Predicates can use operators on a list, set or backlinks property of the object being queried:

```csharp
// Dogs that have at least one owner named Bob (Owners is a [Backlink] property)
var dogs = realm.All<Dog>().Where(d => d.Owners.Any(o => o.Name == "Bob"));

// Owners with exactly two dogs, and with a dog older than 4
var owners = realm.All<Owner>().Where(o => o.Dogs.Count == 2 || o.Dogs.Any(d => d.Age > 4));

// Lists of primitives
var tagged = realm.All<Note>().Where(n => n.Tags.Contains("work"));
```

Supported: `Any()`, `Any(predicate)`, `All(predicate)`, `Count()`, `Count(predicate)`, `Contains(item)`, the `Count` property, and `string.Length`. On a collection of Realm objects the inner predicate can combine conditions with `&&`, `||` and `!`, and use nested collections. On a collection of primitive values (`IList<string>`, ...) the inner predicate for `Any` and `All` must be a single comparison or string operation. `Count(predicate)` is only available for collections of Realm objects.

These predicates are run through Realm's string query language (the same one `Filter` uses), so they combine freely with other `Where` clauses, ordering and the scalar operators (`Count`, `Any`, `First`, ...). A predicate that uses one of them is translated as a whole, with the same case-sensitivity and `null` rules as the rest of this page.

## Unsupported expressions
A predicate that cannot be translated throws `NotSupportedException` when the query runs; no part of it is silently ignored. In particular, these are not supported inside a predicate:

- LINQ operators on a captured query or a collection that is not reachable from the object being queried (`otherQuery.Any()` inside the predicate). Operators on a list or backlinks property of the queried object are supported, see [Collections and backlinks](#collections-and-backlinks).
- Type checks (`d.TopDog is Dog`). Compare the link or nullable property with `null` instead.
- Invoking a delegate (`Where(p => isMatch(p))`). Pass the `Expression<Func<T, bool>>` to `Where` directly.

## A note on liveness

Realm queries are *live*, in the sense that they will continue to represent the current state of the database.

```csharp
realm.Write(() =>
{
    realm.Add(new Person { FirstName = "John" });
    realm.Add(new Person { FirstName = "Peter" });
});

var js = realm.All<Person>().Where(p => p.FirstName.StartsWith("J"));

foreach(var j in js)
{
    Console.WriteLine(j.FirstName); // ==> John
}

realm.Write(() =>
{
    realm.Add(new Person { FirstName = "Joe" });
});

foreach(var j in js)
{
    Console.WriteLine(j.FirstName); // ==> John, Joe
}
```

This differs from the typical behavior of object/relational mappers (ORM's) where the result of a query is fetched and kept in memory as it was.

However, it also differs from the behavior of LINQ to Objects, where every iteration will reevaluate expressions, meaning that changes to both sides of a condition will affect the result. A Realm query will evaluate the right-hand sides of the conditions on the first run. So imagine you have a query like this:

```csharp
var recentLogEntries = realm.All<LogEntry>().Where(l => l.TimeStamp > DateTime.Now.AddHours(-1));
```

Here, the `recentLogEntries` variable will contain all the log entries that have a `TimeStamp` later than one hour before the time when the query was first run (via [foreach](https://msdn.microsoft.com/en-us/library/ttw7t8t6.aspx), [`ToList`](xref:System.Linq.Enumerable.ToList``1(System.Collections.Generic.IEnumerable{``0})) etc.). Newly added log entries will be included on subsequent runs, but the time they are compared to will not be updated.

## Not yet supported

The following features are not yet supported. A few of them will not be supported as the Realm architecture renders them unnecessary.

### Grouping Operators
[`GroupBy`](xref:System.Linq.Queryable.GroupBy*) is not supported.

### Set Operators
[`Union`](xref:System.Linq.Queryable.Union*), [`Intersect`](xref:System.Linq.Queryable.Intersect*), and [`Except`](xref:System.Linq.Queryable.Except*) are not supported. [`Distinct`](xref:System.Linq.Queryable.Distinct*) without a key is accepted and changes nothing, because every Realm object in a query is already distinct; use [`DistinctBy`](xref:System.Linq.Queryable.DistinctBy*) to remove duplicates of a property, see [Take and DistinctBy](#take-and-distinctby).

### Partitioning Operators
[`Skip`](xref:System.Linq.Queryable.Skip*), [`TakeWhile`](xref:System.Linq.Queryable.TakeWhile*), and [`SkipWhile`](xref:System.Linq.Queryable.SkipWhile*) are not supported: Realm Core has a limit but no offset. [`Take`](xref:System.Linq.Queryable.Take*) is supported, see below.

### Projection Operators
[`Select`](xref:System.Linq.Queryable.Select*) is supported with a persisted property, a path through links, or the object itself. [`SelectMany`](xref:System.Linq.Queryable.SelectMany*) is not supported.

```csharp
var names = realm.All<Dog>().Where(d => d.Age > 2).OrderBy(d => d.Name).Select(d => d.Name).ToList();
var ages = realm.All<Dog>().Select(d => d.Age).Distinct().OrderBy(a => a);
var ownerNames = realm.All<Owner>().Select(o => o.TopDog.Name); // null where TopDog is null
var topDogs = realm.All<Owner>().Select(o => o.TopDog).Distinct();
```

Filter and sort before the `Select`: those run in Realm. After a `Select` you get a sequence of plain values, not a live Realm collection, and every operator you apply to it (`Distinct`, `OrderBy`, `Where`, `Skip`, `GroupBy`, ...) runs in memory with LINQ to Objects. The sequence is evaluated again each time you enumerate it, so it reflects the database at that moment, but it does not raise change notifications. `Select(d => d)` returns the query unchanged. A projection of a non-nullable type over a link that is `null` throws; project to the nullable type (`Select(o => (int?)o.TopDog.Age)`) instead. Computed values (`d => d.Age * 2`), several properties (`d => new { d.Name, d.Age }`) and collection properties are not supported: call `ToList()` or `AsEnumerable()` first and project with LINQ to Objects.

The [select](https://msdn.microsoft.com/en-us/library/bb384087.aspx) keyword used with the query syntax is supported as long as you select the [`RealmObject`](xref:Realms.RealmObject) itself and not some derivative:
```csharp
var oldDogs = from d in realm.All<Dog>() where d.Age > 8 select d;
```

## Concatenation Operators
[`Concat`](xref:System.Linq.Queryable.Concat*) is not supported.

### Join Operators
[`Join`](xref:System.Linq.Queryable.Join*) and [`GroupJoin`](xref:System.Linq.Queryable.GroupJoin*) are not supported.

Note that joins are less vital when using Realm than when using a relational database and an ORM. Instead of using keys to identify relations, you simply refer to the related object.

So given a class

```csharp
public class Address : RealmObject
{
    public string StreetName { get; set; }
    public int Number { get; set; }
}
```

you can simply use that in another class like so:

```csharp
public class Customer : RealmObject
{
    public string Name { get; set; }
    public Address Address { get; set; }
}
```

This works like an ordinary reference in C# which means that if two `Customer` instances are assigned the same `Address` object, changes to that address will apply to both customer objects.