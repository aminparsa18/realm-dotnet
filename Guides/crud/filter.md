# Filter and Sort Data - .NET SDK
To query, filter, and sort data in a realm, use the Realm query engine.
There are two ways to use the query engine with the .NET SDK:

- LINQ Syntax
- Realm Query Language

You should use LINQ syntax for querying when possible, as it aligns with
.NET conventions.

> **NOTE:**
> The examples on this page use the `Project` and `Item` model from
[Read Data](read.md). An `Item` has a name, an assignee's name, and a
completed flag. There is also an arbitrary number for priority (higher is
more important) and a count of minutes spent working on it. A `Project` has
zero or more `Items`. The examples assume:
>
> ```csharp
> var projects = realm.All<Project>();
> var items = realm.All<Item>();
> ```
>

## Query with LINQ
Realm's query engine implements standard [LINQ](https://docs.microsoft.com/en-us/dotnet/csharp/programming-guide/concepts/linq/introduction-to-linq-queries)
syntax.

There are several operators available to filter a
Realm collection with LINQ.
Filters work by evaluating an operator expression for every object in the
collection being filtered. If the expression resolves to `true`, realm
includes the object in the results collection.

An expression consists of one of the following:

- The name of a property of the object currently being evaluated
- An operator
- A value of any type used by realm (string, date, number, boolean, etc.)

> **NOTE:**
> The Realm .NET SDK does not currently support all of the LINQ operators. Refer
to [Unsupported LINQ Operators](#unsupported-linq-operators) for a list of those unsupported
operators.
>

### Comparison Operators
Value comparisons

|Operator|Description|
| --- | --- |
|==|Evaluates to `true` if the left-hand expression is equal to the right-hand expression.|
|>|Evaluates to `true` if the left-hand numerical or date expression is greater than the right-hand numerical or date expression. For dates, this evaluates to `true` if the left-hand date is later than the right-hand date.|
|>=|Evaluates to `true` if the left-hand numerical or date expression is greater than or equal to the right-hand numerical or date expression. For dates, this evaluates to `true` if the left-hand date is later than or the same as the right-hand date.|
|<|Evaluates to `true` if the left-hand numerical or date expression is less than the right-hand numerical or date expression. For dates, this evaluates to `true` if the left-hand date is earlier than the right-hand date.|
|<=|Evaluates to `true` if the left-hand numeric expression is less than or equal to the right-hand numeric expression. For dates, this evaluates to `true` if the left-hand date is earlier than or the same as the right-hand date.|
|!=|Evaluates to `true` if the left-hand expression is not equal to the right-hand expression.|

> **EXAMPLE:**
> The following example uses the query engine's
comparison operators to:
>
> - Find high priority items by comparing the value of the `Priority` property
value with a threshold number, above which priority can be considered high.
> - Find just-started or short-running items by seeing if the `ProgressMinutes`
property falls within a certain range.
> - Find unassigned items by finding items where the `Assignee` property is
equal to `null`.
> - Find items assigned to specific teammates Ali or Jamie by seeing if the
`Assignee` property is either of those names.
>
> ```csharp
> var highPri = items.Where(i => i.Priority > 5);
>
> var quickItems = items.Where(i =>
>     i.ProgressMinutes >= 1 &&
>     i.ProgressMinutes < 15);
>
> var unassignedItems = items.Where(i =>
>     i.Assignee == null);
>
> var AliOrJamieItems = items.Where(i =>
>    i.Assignee == "Ali" ||
>    i.Assignee == "Jamie");
>
> ```
>

### Logical Operators
You can use the logical operators listed in the following table to make compound
predicates:

|Operator|Description|
| --- | --- |
|&&|Evaluates to `true` if both left-hand and right-hand expressions are `true`.|
|!|Negates the result of the given expression.|
|\\|\\||Evaluates to `true` if either expression returns `true`.|

> **EXAMPLE:**
> We can use the query language's logical operators to find
all of Ali's completed items. That is, we find all items
where the `Assignee` property value is equal to "Ali" AND
the `IsComplete` property value is `true`:
>
> ```csharp
> var completedItemsForAli = items
>     .Where(i => i.Assignee == "Ali" && i.IsComplete);
>
> ```
>

Conditions that only use local variables are evaluated before the query runs,
so you can turn parts of a filter on and off from UI state, such as a search box
or a "show completed" switch:

```csharp
var search = SearchText;
var showCompleted = ShowCompleted;

var visibleItems = items.Where(i =>
    (string.IsNullOrEmpty(search) || i.Assignee.Contains(search, StringComparison.OrdinalIgnoreCase)) &&
    (showCompleted || !i.IsComplete));
```

### Match One of Several Values
Call `Contains` on a local array, list, or set to find objects whose property
equals any of its values, like SQL's `IN`. The comparison works like `==`, and an
empty collection matches nothing:

```csharp
var team = new[] { "Ali", "Elvis" };
var teamItems = items.Where(i => team.Contains(i.Assignee));
```

### String Operators
You can compare string values using the string operators listed in the following
table. Regex-like wildcards allow more flexibility in search.

|Operator|Description|
| --- | --- |
|StartsWith|Evaluates to `true` if the left-hand string expression begins with the right-hand string expression. This is similar to `contains`, but only matches if the left-hand string expression is found at the beginning of the right-hand string expression.|
|EndsWith|Evaluates to `true` if the left-hand string expression ends with the right-hand string expression. This is similar to `contains`, but only matches if the left-hand string expression is found at the very end of the right-hand string expression.|
|QueryMethods.Like|Evaluates to `true` if the left-hand string expression matches the right-hand string wildcard string expression. A wildcard string expression is a string that uses normal characters with two special wildcard characters: the `*` wildcard matches zero or more of any character The `?` wildcard matches exactly one character. For example, the wildcard string "d?g" matches "dog", "dig", and "dug", but not "ding", "dg", or "a dog".|
|Equals|Evaluates to `true` if the left-hand string is [lexicographically](https://en.wikipedia.org/wiki/Lexicographic_order) equal to the right-hand string.|
|Contains|Evaluates to `true` if the right-hand string expression is found anywhere in the left-hand string expression.|
|string.IsNullOrEmpty|Evaluates to `true` if the string expression is null or empty. Note that `IsNullOrEmpty()` is a static method on `string`.|

> **EXAMPLE:**
> The following examples use the query engine's string operators to find
items:
>
> ```csharp
>
> // **NOTE:** In each of the following examples, you can replace the
> // Where() method with First(), FirstOrDefault(),
> // Single(), SingleOrDefault(),
> // Last(), or LastOrDefault().
>
> // Get all items where the Assignee's name starts with "E" or "e"
> var itemsStartWithE = items.Where(i => i.Assignee.StartsWith("E",
>     StringComparison.OrdinalIgnoreCase));
>
> // Get all items where the Assignee's name ends with "is"
> // (lower case only)
> var endsWith = items.Where(t =>
>     t.Assignee.EndsWith("is", StringComparison.Ordinal));
>
> // Get all items where the Assignee's name contains the
> // letters "ami" in any casing
> var itemsContains = items.Where(i => i.Assignee.Contains("ami",
>      StringComparison.OrdinalIgnoreCase));
>
> // Get all items that have no assignee
> var noAssignee = items.Where(i => string.IsNullOrEmpty(i.Assignee));
>
> // Get all items where the Assignee's name matches "?li*"
> // (case-insensitive), e.g. "Ali" or "Elise"
> var likeAli = items.Where(i => QueryMethods.Like(i.Assignee, "?li*", false));
>
> ```
>

> **IMPORTANT:**
> When you pass a `StringComparison` to a string method, it must be either
`StringComparison.Ordinal` or `StringComparison.OrdinalIgnoreCase`. Other
comparison types are not supported. `QueryMethods.Like()` takes the string,
the pattern, and an optional third `bool caseSensitive` parameter that
defaults to `true`.
>

### Full Text Search
You can use LINQ to query on properties that have Full-Text Search Indexes (FTS) on
them. To query these properties, use `QueryMethods.FullTextSearch`.
The following examples query a `Person.Biography` property declared with
`[Indexed(IndexType.FullText)]`:

```csharp
// Find all people with "scientist" and "Nobel" in their biography
var scientists = realm.All<Person>()
    .Where(p => QueryMethods.FullTextSearch(p.Biography, "scientist Nobel"));

// Find all people with "scientist" in their biography, but not "physics"
var scientistsButNotPhysicists = realm.All<Person>()
    .Where(p => QueryMethods.FullTextSearch(p.Biography, "scientist -physics"));

```

### Unsupported LINQ Operators
The following LINQ operators are not currently supported by the Realm .NET SDK:

|Category|Unsupported Operators|
| --- | --- |
|Concatenation|`Concat` `Join`. While `Join` is not supported, it is not needed with Realm. Instead of using keys in a Join statement, as you would in a traditional relational database, you can reference another type as a property. For more information, refer to [Relationships](../model-data/relationships.md) and [Embedded Objects](../model-data/data-types/embedded-objects.md). `GroupJoin`|
|Grouping|`GroupBy`|
|Partitioning|`Skip` `TakeWhile` `SkipWhile`. `Take` is supported, see [LINQ support](../../docs/linqsupport.md#take-and-distinctby).|
|Projection|`SelectMany` `Select`, with one exception: when used with the query syntax, `Select` is supported as long as you select the Realm object itself and not a derivative: `var aliItems = from i in realm.All<Item>() where i.Assignee == "Ali" select i;`|
|Sets|`Union` `Intersect` `Except`. `DistinctBy` is supported; `Distinct` without a key is accepted and returns every row.|

Other query shapes also throw a `NotSupportedException` instead of returning
wrong results. Each has a workaround:

|Not supported in LINQ|Workaround|
| --- | --- |
|Predicate over a linked property, such as `o.TopDog.Name == "Rex"`|`owners.Filter("TopDog.Name == 'Rex'")`|
|Aggregates over a computed value, such as `Sum(o => o.Price * o.Quantity)`|Aggregate a collection property in a query string, such as `owners.Filter("ListOfDogs.@max.Age > 4")`, or materialize first: `orders.AsEnumerable().Sum(o => o.Price * o.Quantity)`. `Sum`, `Min`, `Max` and `Average` over a persisted property are supported.|
|`Skip`|Not available; Realm Core has a limit but no offset. Use `Take` for the first rows, or materialize and use LINQ to objects.|
|`GroupBy`, `Select` and `SelectMany` (projections)|Materialize the results with `ToArray()` or `AsEnumerable()` and use LINQ to objects. The result is no longer a live query.|
|Constant on the left of a comparison, such as `4 < d.Age`|Put the property on the left: `d.Age > 4`.|
|`query.Contains(obj)`|`query.AsRealmCollection().Contains(obj)`|

> **NOTE:**
> The workarounds for linked properties, aggregates, flipped operands and
`Contains` are covered by a test that checks both that the LINQ form throws
and that the workaround returns the expected rows.
>

## Query with Realm Query Language
You can also use the [Realm Query Language](../realm-query-language.md) (RQL)
to query realms. RQL is a string-based query language used to access the query
engine. When using RQL, you use the
`Filter()`
method:

```csharp
var elvisProjects = projects.Filter("Items.Assignee == $0", "Elvis");

```

> **IMPORTANT:**
> Because LINQ provides compile-time error checking
of queries, you should use it instead of RQL in most cases. If you require
features beyond LINQ's current capabilities, such as aggregates over
related collections, `DISTINCT`, or `LIMIT`, use RQL.
>

### Aggregate Operators
Aggregate operators traverse a
collection and reduce it
to a single value. Note that aggregations use the
`Filter()`
method, which can be used to create more complex queries that are currently
unsupported by the LINQ provider. `Filter()` supports `SORT`, `DISTINCT`, and `LIMIT`
clauses in addition to filtering.

For more information on the available aggregate operators, refer to the
[Realm Query Language aggregate operator reference](../realm-query-language.md#aggregate-operators).

The following examples show different ways to aggregate data:

```csharp
// Get all projects with an average Item priority > 5:
var avgPriority = projects.Filter(
    "Items.@avg.Priority > $0", 5);

// Get all projects where all Items are high-priority:
var highPriProjects = projects.Filter(
    "Items.@min.Priority > $0", 5);

// Get all projects with long-running Items:
var longRunningProjects = projects.Filter(
    "Items.@sum.ProgressMinutes > $0", 100);

```

### Full Text Search
You can use RQL to query on properties that have Full-Text Search Indexes (FTS) on
them. To query these properties, use the `TEXT` operator. The following example
queries the `Person.Biography` field:

```csharp
// Find all people with "scientist" and "Nobel" in their biography
var filteredScientists = realm.All<Person>()
    .Filter("Biography TEXT $0", "scientist Nobel");

// Find all people with "scientist" in their biography, but not "physics"
var filteredScientistsButNotPhysicists = realm.All<Person>()
    .Filter("Biography TEXT $0", "scientist -physics");

```

## Sort Query Results
A **sort** operation allows you to configure the order in
which Realm returns queried objects. You can sort based on
one or more properties of the objects in the results
collection.

Realm only guarantees a consistent order of results when the
results are sorted.

> **EXAMPLE:**
> The following code sorts the projects by name in reverse
alphabetical order (i.e. "descending" order).
>
> ```csharp
> var projectsSorted = projects.OrderByDescending(p => p.Name);
>
> // Sort by more than one property with ThenBy / ThenByDescending:
> var itemsSorted = items
>     .OrderByDescending(i => i.Priority)
>     .ThenBy(i => i.Name);
>
> ```
>
