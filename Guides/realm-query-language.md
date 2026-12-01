# Realm Query Language
Realm Query Language (RQL) is a string-based query language to constrain
searches when retrieving objects from a realm. In .NET you use it through the
`Filter()` method, which is available on query results (`IQueryable<T>`) and on
list and set properties:

```csharp
var items = realm.All<Item>();
var aliItems = items.Filter("assignee == $0", "Ali");
```

Queries evaluate a predicate for every object in the collection being queried.
If the predicate resolves to `true`, the results collection includes the object.
RQL syntax is based on [NSPredicate](https://developer.apple.com/documentation/foundation/nspredicate).

`Filter()` returns an `IQueryable<T>`, so you can combine it with LINQ operators
such as `Where()` and `OrderBy()`. Prefer LINQ when it can express your query,
because it is checked at compile time; use RQL for features LINQ doesn't support,
such as aggregates over collections, subqueries, backlink queries, `DISTINCT`,
and `LIMIT`. See [Filter and Sort Data](crud/filter.md).

## Examples on This Page
Many of the examples in this page use a simple data set for a to-do list app.
The two Realm object types are `Project` and `Item`.

- An `Item` has a name, assignee's name, and completed flag.
There is also an arbitrary number for priority (higher is more important)
and a count of minutes spent working on it.
- A `Project` has zero or more `Items` and a quota
for the minimum number of to-do items expected to be completed.

The properties are mapped to lowercase internal names with `[MapTo]`. RQL
accepts either the internal name (`assignee`) or the C# name (`Assignee`); the
examples use the internal names.

```csharp
public partial class Item : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    [MapTo("name")]
    [Indexed(IndexType.FullText)]
    public partial string Name { get; set; }

    [MapTo("isComplete")]
    public partial bool IsComplete { get; set; }

    [MapTo("assignee")]
    public partial string? Assignee { get; set; }

    [MapTo("priority")]
    public partial int Priority { get; set; }

    [MapTo("progressMinutes")]
    public partial int ProgressMinutes { get; set; }

    [MapTo("projects")]
    [Backlink(nameof(Project.Items))]
    public partial IQueryable<Project> Projects { get; }

    public Item()
    {
        Id = ObjectId.GenerateNewId();
        Name = string.Empty;
    }
}

public partial class Project : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    [MapTo("name")]
    public partial string Name { get; set; }

    [MapTo("items")]
    public partial IList<Item> Items { get; }

    [MapTo("quota")]
    public partial int Quota { get; set; }

    public Project()
    {
        Id = ObjectId.GenerateNewId();
        Name = string.Empty;
    }
}

```

The examples assume:

```csharp
var items = realm.All<Item>();
var projects = realm.All<Project>();
```

## Expressions
Filters consist of **expressions** in a predicate. An expression consists of
one of the following:

- The name of a property of the object currently being evaluated.
- An operator and up to two argument expression(s). For example, in the
expression `A + B`, the entirety of `A + B` is an expression, but `A`
and `B` are also argument expressions to the operator `+`.
- A value, such as a string (`'hello'`) or a number (`5`).

```csharp
items.Filter("progressMinutes > 1 AND assignee == $0", "Ali");
```

## Parameterized Queries
Create parameterized queries to interpolate values into a query. The syntax for
placeholders is `$<int>`, starting at `0`. Pass the values as additional
arguments to `Filter()`, in order.

Include just one parameter with `$0`:

```csharp
items.Filter("progressMinutes > 1 AND assignee == $0", "Ali");
```

Include multiple parameters with ascending integers starting at `$0`:

```csharp
items.Filter("progressMinutes > $0 AND assignee == $1", 1, "Alex");
```

Prefer parameters to building query strings yourself: values are passed with
their types, and you don't need to quote or escape strings.

### Query Formats
The following table shows how to write a value as a parameter and as a literal
in the query string:

|Type|Parameterized Example|Literal Example|Note|
| --- | --- | --- | --- |
|Boolean|`"setting == $0", false`|`"setting == false"`|`true` or `false` values.|
|String|`"name == $0", "George"`|`"name == 'George'"`|Applies to `string` and `char`.|
|Number|`"age > $0", 5.50`|`"age > 5.50"`|Applies to `int`, `short`, `long`, `float`, `double`, and `decimal`.|
|Date|`"date < $0", someDateTimeOffset`|`"date < 2021-02-20@17:30:15:0"`|Pass a `DateTimeOffset`. See [Date Operators](#date-operators) for the literal formats.|
|ObjectId|`"_id == $0", objectId`|`"_id == oid(507f1f77bcf86cd799439011)"`|Pass an `ObjectId`. The literal form is `oid(<24 hex characters>)`.|
|Guid|`"id == $0", guid`|`"id == uuid(d1b186e1-e9e0-4768-a1a7-c492519d47ee)"`|Pass a `Guid`. The literal form is `uuid(<Guid>)`.|
|Binary|`"value == $0", bytes`|`"value == 'binary'"`|Pass a `byte[]`.|
|List|`"ANY items.name == {$0, $1}", "milk", "bread"`|`"ANY items.name == {'milk', 'bread'}"`|Use one parameter for each member of the list. .NET can't pass a list or array as a single parameter.|
|Realm object|`"ANY items == $0", RealmValue.Object(item)`|n/a|Wrap a managed object in `RealmValue.Object()`.|
|Null|`"assignee == $0", (string?)null`|`"assignee == nil"`|Cast `null` to the property's type so the compiler can pick the parameter type.|

## Dot Notation
When referring to an object property, you can use **dot notation** to refer
to child properties of that object. You can even refer to the properties of
embedded objects and relationships with dot notation.

For example, consider a query on an object with a `workplace` property that
refers to a Workplace object. The Workplace object has an embedded object
property, `address`. You can chain dot notations to refer to the zipcode
property of that address:

```csharp
people.Filter("workplace.address.zipcode == 10019");
```

## Nil Type
Realm Query Language includes the `nil` type to represent a null value.
You can either reference `nil` directly in your queries or pass a null
parameter.

```csharp
items.Filter("assignee == nil");

// Equivalent, with a parameter
items.Filter("assignee == $0", (string?)null);
```

## Comparison Operators
The most straightforward operation in a search is to compare
values.

> **IMPORTANT:**
> The type on both sides of the operator must be equivalent. For
example, comparing an ObjectId with a string throws an exception with a message
like:
>
> ```
> Expected object of type object id for property 'id' on object of type
> 'User', but received: 11223344556677889900aabb (Invalid value)
> ```
>
> You can compare any numeric type with any other numeric type,
including `decimal`, `float`, and `double`.
>

|Operator|Description|
| --- | --- |
|`BETWEEN {number1, number2}`|Evaluates to `true` if the left-hand numerical or date expression is between or equal to the right-hand range. For dates, this evaluates to `true` if the left-hand date is within the right-hand date range.|
|`==`, `=`|Evaluates to `true` if the left-hand expression is equal to the right-hand expression.|
|`>`|Evaluates to `true` if the left-hand numerical or date expression is greater than the right-hand numerical or date expression. For dates, this evaluates to `true` if the left-hand date is later than the right-hand date.|
|`>=`|Evaluates to `true` if the left-hand numerical or date expression is greater than or equal to the right-hand numerical or date expression. For dates, this evaluates to `true` if the left-hand date is later than or the same as the right-hand date.|
|`IN`|Evaluates to `true` if the left-hand expression is in the right-hand list. This is equivalent to and used as a shorthand for `== ANY`.|
|`<`|Evaluates to `true` if the left-hand numerical or date expression is less than the right-hand numerical or date expression. For dates, this evaluates to `true` if the left-hand date is earlier than the right-hand date.|
|`<=`|Evaluates to `true` if the left-hand numeric expression is less than or equal to the right-hand numeric expression. For dates, this evaluates to `true` if the left-hand date is earlier than or the same as the right-hand date.|
|`!=`, `<>`|Evaluates to `true` if the left-hand expression is not equal to the right-hand expression.|

> **EXAMPLE:**
> The following example uses Realm Query Language's comparison operators to:
>
> - Find high priority to-do items by comparing the value of the `priority`
property with a threshold number, above which priority can be considered high.
> - Find long-running to-do items by seeing if the `progressMinutes` property
is above a certain value.
> - Find unassigned to-do items by finding items where the `assignee` property
is null.
> - Find to-do items within a certain time range by finding items where the
`progressMinutes` property is between two numbers.
> - Find to-do items with a certain amount of `progressMinutes` from the
given list.
>
> ```csharp
> var highPriority = items.Filter("priority > $0", 5);
>
> var longRunning = items.Filter("progressMinutes > $0", 120);
>
> var unassigned = items.Filter("assignee == nil");
>
> var halfHourToHour = items.Filter("progressMinutes BETWEEN { $0, $1 }", 30, 60);
>
> var roundNumbers = items.Filter("progressMinutes IN { $0, $1, $2, $3, $4, $5 }",
>     10, 20, 30, 40, 50, 60);
>
> ```
>

## Logical Operators
Make compound predicates using logical operators.

|Operator|Description|
| --- | --- |
|`AND`, `&&`|Evaluates to `true` if both left-hand and right-hand expressions are `true`.|
|`NOT`, `!`|Negates the result of the given expression.|
|`OR`, <code>&#124;&#124;</code>|Evaluates to `true` if either expression returns `true`.|

> **EXAMPLE:**
> We can use the query language's logical operators to find
all of Ali's completed to-do items. That is, we find all items
where the `assignee` property value is equal to 'Ali' AND
the `isComplete` property value is `true`:
>
> ```csharp
> var aliCompleted = items.Filter("assignee == $0 AND isComplete == $1", "Ali", true);
>
> ```
>

## String Operators
Compare string values using these string operators.
Regex-like wildcards allow more flexibility in search.

> **NOTE:**
> Add `[c]` to a string operator for a case-insensitive comparison, for
example `"name CONTAINS[c] $0"`.
>

|Operator|Description|
| --- | --- |
|`BEGINSWITH`|Evaluates to `true` if the left-hand string expression begins with the right-hand string expression.|
|`CONTAINS`|Evaluates to `true` if the right-hand string expression is found anywhere in the left-hand string expression.|
|`ENDSWITH`|Evaluates to `true` if the left-hand string expression ends with the right-hand string expression.|
|`LIKE`|Evaluates to `true` if the left-hand string expression matches the right-hand wildcard string expression. A wildcard string expression is a string that uses normal characters with two special wildcard characters: the `*` wildcard matches zero or more of any character, and the `?` wildcard matches exactly one character. For example, the wildcard string "d?g" matches "dog", "dig", and "dug", but not "ding", "dg", or "a dog".|
|`==`, `=`|Evaluates to `true` if the left-hand string is lexicographically equal to the right-hand string.|
|`!=`, `<>`|Evaluates to `true` if the left-hand string is not lexicographically equal to the right-hand string.|

> **EXAMPLE:**
> We use the query engine's string operators to find:
>
> - Projects with a name starting with the letter 'e' (in any case)
> - Projects with names that contain 'ie'
>
> ```csharp
> var startsWithE = projects.Filter("name BEGINSWITH[c] $0", "e");
>
> var containsIe = projects.Filter("name CONTAINS $0", "ie");
>
> ```
>

## ObjectId and Guid Operators
Query [ObjectId](model-data/data-types/field-types.md#objectid) and `Guid`
values. These types are often used as primary keys.

To query with an ObjectId or Guid, pass it as a parameter:

```csharp
var item = items.Filter("_id == $0", itemId);
```

You can also put the string representation of the ObjectId in
`oid(<ObjectId String>)`:

```csharp
items.Filter("_id == oid(6001c033600510df3bbfd864)");
```

To write a Guid literal, put its string representation in `uuid(<Guid String>)`:

```csharp
people.Filter("id == uuid(d1b186e1-e9e0-4768-a1a7-c492519d47ee)");
```

|Operator|Description|
| --- | --- |
|`==`, `=`|Evaluates to `true` if the left-hand value is equal to the right-hand value.|
|`!=`, `<>`|Evaluates to `true` if the left-hand value is not equal to the right-hand value.|

## Arithmetic Operators
Perform basic arithmetic in one side of a RQL expression when evaluating
numeric data types.

```csharp
items.Filter("2 * priority > 6");
// Is equivalent to (for integer priorities)
items.Filter("priority >= 2 * (2 - 1) + 2");
```

You can also use multiple object properties together in a mathematical operation.

```csharp
items.Filter("progressMinutes * priority == 90");
```

|Operator|Description|
| --- | --- |
|`*`|Multiplication.|
|`/`|Division.|
|`+`|Addition.|
|`-`|Subtraction.|
|`()`|Group expressions together.|

## Type Operator
Check the type of a value using the `@type` operator.
You can only use the type operator with [RealmValue](model-data/data-types/realm-value.md)
properties and dictionaries.

Compare the result with the name of a type as a string, such as `'string'`,
`'bool'`, `'int'`, `'double'`, or `'null'`.

|Operator|Description|
| --- | --- |
|`@type`|The type of the value. Use `==` and `!=` to compare it with a type name.|

```csharp
objects.Filter("mixedValue.@type == 'string'");

objects.Filter("mixedValue.@type == 'bool'");
```

## Dictionary Operators
Compare dictionary values using these dictionary operators.

|Operator|Description|
| --- | --- |
|`@values`|Returns objects that have the value specified in the right-hand expression.|
|`@keys`|Returns objects that have the key specified in the right-hand expression.|
|`@size`, `@count`|The number of elements in a dictionary.|
|`dictionary['key']`|Access the value at a key of a dictionary.|
|`ALL \| ANY \| NONE <property>.@type`|Checks if the dictionary contains values of a certain type.|

You can also use dictionary operators in combination with
comparison operators to filter objects
based on dictionary keys and values. The following examples query
a collection of Realm objects with a dictionary property named `dict`.

> **EXAMPLE:**
> The following examples use various dictionary operators.
>
> ```csharp
> // Objects with a dictionary key named 'foo'
> objects.Filter("ANY dict.@keys == $0", "foo");
>
> // Objects where the value at key 'foo' is 'bar'
> objects.Filter("dict['foo'] == $0", "bar");
>
> // Objects with more than one key-value pair in the dictionary
> objects.Filter("dict.@count > $0", 1);
>
> // Objects whose dictionary has at least one string value
> objects.Filter("ANY dict.@type == 'string'");
>
> // Objects whose dictionary values are all booleans
> objects.Filter("ALL dict.@type == 'bool'");
>
> // Objects whose dictionary has no double values
> objects.Filter("NONE dict.@type == 'double'");
>
> // ANY is implied.
> objects.Filter("dict.@type == 'string'");
>
> ```
>

## Date Operators
Query `DateTimeOffset` properties.

Generally, you should pass a date as a `DateTimeOffset` parameter:

```csharp
tasks.Filter("timeCompleted < $0", someDate);
```

You can also write dates as literals in two ways:

- As a specific date (in UTC): `YYYY-MM-DD@HH:mm:ss:nnnnnnnnnn` (year-month-day@hours:minutes:seconds:nanoseconds).
You can also use `T` instead of `@` to separate the date from the time.
- As a time in seconds since the [Unix epoch](https://en.wikipedia.org/wiki/Unix_time): `Ts:n`, where `T` designates the start of the time,
`s` is the number of seconds, and `n` is the number of nanoseconds.

Dates support the comparison operators.

> **EXAMPLE:**
> The following example shows a parameterized date query and the equivalent
literal:
>
> ```csharp
> var date = new DateTimeOffset(2021, 2, 20, 17, 30, 15, TimeSpan.Zero);
> tasks.Filter("timeCompleted > $0", date);
>
> tasks.Filter("timeCompleted > 2021-02-20@17:30:15:0");
> ```
>

## Aggregate Operators
Apply an aggregate operator to a collection property of a Realm
object. Aggregate operators traverse a collection and reduce it to a
single value.

|Operator|Description|
| --- | --- |
|`@avg`|Evaluates to the average value of a given numerical property across a collection. If any values are `null`, they are not counted in the result.|
|`@count`|Evaluates to the number of objects in the given collection.|
|`@max`|Evaluates to the highest value of a given numerical property across a collection. `null` values are ignored.|
|`@min`|Evaluates to the lowest value of a given numerical property across a collection. `null` values are ignored.|
|`@sum`|Evaluates to the sum of a given numerical property across a collection, excluding `null` values.|

> **EXAMPLE:**
> These examples all query for projects containing to-do items that meet
these criteria:
>
> ```csharp
> var priorityNum = 5;
>
> // Projects whose items have an average priority above 5
> projects.Filter("items.@avg.priority > $0", priorityNum);
>
> // Projects whose items all have a priority below 5
> projects.Filter("items.@max.priority < $0", priorityNum);
>
> // Projects whose items all have a priority above 5
> projects.Filter("items.@min.priority > $0", priorityNum);
>
> // Projects with more than 5 items
> projects.Filter("items.@count > $0", 5);
>
> // Projects whose items have more than 100 minutes of work in total
> projects.Filter("items.@sum.progressMinutes > $0", 100);
>
> ```
>

## Collection Operators
A **collection operator** lets you query list properties within a collection of objects.
Collection operators filter a collection by applying a predicate
to every element of a given list property of the object.
If the predicate returns true, the object is included in the output collection.

|Operator|Description|
| --- | --- |
|`ALL`|Returns objects where the predicate evaluates to `true` for all objects in the collection.|
|`ANY`, `SOME`|Returns objects where the predicate evaluates to `true` for any objects in the collection.|
|`NONE`|Returns objects where the predicate evaluates to false for all objects in the collection.|

> **EXAMPLE:**
> This example uses collection operators to find projects that contain to-do items
matching certain criteria:
>
> ```csharp
> // Projects with no complete items.
> projects.Filter("NONE items.isComplete == $0", true);
>
> // Projects that contain an item with priority 10
> projects.Filter("ANY items.priority == $0", 10);
>
> // Projects that only contain completed items
> projects.Filter("ALL items.isComplete == $0", true);
>
> // Projects with at least one item assigned to either Alex or Ali
> projects.Filter("ANY items.assignee IN { $0, $1 }", "Alex", "Ali");
>
> // Projects with no items assigned to either Alex or Ali
> projects.Filter("NONE items.assignee IN { $0, $1 }", "Alex", "Ali");
>
> ```
>

## List Comparisons
You can use comparison operators and
collection operators to filter based
on lists of data.

You can compare any type of valid list. This includes:

- Collections of Realm objects, which let you filter against other data
in the realm: `"oid(631a072f75120729dc9223d9) IN items._id"`.
- Lists defined directly in the query, which let you filter against
static data. You define static lists as a comma-separated list of
literal values or parameters enclosed in opening (`{`) and closing (`}`)
braces: `"priority IN {0, 1, 2}"` or `"priority IN {$0, $1, $2}"`.

In .NET, pass each list member as its own parameter; a C# list or array can't
be passed as a single parameter. To match against a list of values that you
build at runtime, generate the placeholders:

```csharp
var ids = new[] { id1, id2, id3 };
var placeholders = string.Join(", ", ids.Select((_, i) => $"${i}"));
var args = ids.Select(id => (QueryArgument)id).ToArray();

var matching = items.Filter($"_id IN {{{placeholders}}}", args);
```

If you do not define a collection operator, a list expression defaults
to the `ANY` operator.

> **EXAMPLE:**
> These two list queries are equivalent:
>
> - `age == ANY {18, 21}`
> - `age == {18, 21}`
>
> Both of these queries return objects with an age property equal to
either 18 or 21. You could also do the opposite by returning objects
only if the age is not equal to either 18 or 21:
>
> - `age == NONE {18, 21}`
>

The following table includes examples that illustrate how collection
operators interact with lists and comparison operators:

|Expression|Match?|Reason|
| --- | --- | --- |
|`ANY {1, 2, 3} > ALL {1, 2}`|true|A value on the left (3) is greater than every value on the right (1 and 2)|
|`ANY {1, 2, 3} == NONE {1, 2}`|true|3 does not match either of 1 or 2|
|`ANY {4, 8} == ANY {5, 9, 11}`|false|Neither 4 nor 8 matches any value on the right (5, 9 or 11)|
|`ANY {1, 2, 7} <= NONE {1, 2}`|true|A value on the left (7) is not less than or equal to both 1 and 2|
|`ALL {1, 2} IN ANY {1, 2, 3}`|true|Every value on the left (1 and 2) is equal to 1, 2 or 3|
|`ALL {3, 1, 4, 3} == NONE {1, 2}`|false|1 matches a value in the NONE list (1 or 2)|
|`ALL {} in ALL {1, 2}`|true|An empty list matches all lists|
|`NONE {1, 2, 3, 12} > ALL {5, 9, 11}`|false|12 is bigger than all values on the right (5, 9, and 11)|
|`NONE {4, 8} > ALL {5, 9, 11}`|true|4 and 8 are both less than some value on the right (5, 9, or 11)|
|`NONE {0, 1} < NONE {1, 2}`|true|0 and 1 are both less than none of 1 and 2|

## Full Text Search
You can use RQL to query on properties that have a full-text search (FTS)
index. FTS supports boolean match word searches, rather than searches for relevance.
To add an FTS index to a property, see
[Full-Text Search Indexes](model-data/define-object-model.md#full-text-search-indexes).

To query these properties, use the `TEXT` predicate in your query.

You can search for entire words or phrases, or limit your results with the following characters:

- Exclude results for a word by placing the `-` character in front of the word.
- Specify prefixes by placing the `*` character at the end of a prefix. Suffix
searching is not currently supported.

In the following example, we query the `Item.name` property:

```csharp
// Filter for items with 'write' in the name
items.Filter("name TEXT $0", "write");

// Find items with 'write' but not 'tests' using '-'
items.Filter("name TEXT $0", "write -tests");

// Find items starting with 'wri-' using '*'
items.Filter("name TEXT $0", "wri*");

```

LINQ queries can use `QueryMethods.FullTextSearch()` for the same searches.

### Full-Text Search Tokenizer Details
Full-Text Search (FTS) indexes support:

- Tokens are diacritics- and case-insensitive.
- Tokens can only consist of characters from ASCII and the Latin-1 supplement (western languages).
All other characters are considered whitespace.
- Words split by a hyphen (-) are split into two tokens. For example, `full-text`
splits into `full` and `text`.

## Geospatial Queries
You can query against geospatial data using the `geoWithin` operator.
The `geoWithin` operator takes the latitude/longitude pair in a custom
embedded object's `coordinates` property and a geospatial shape. The
operator checks whether the `coordinates` point is contained within the
geospatial shape.

The following geospatial shapes are supported for querying:

- `GeoCircle`
- `GeoBox`
- `GeoPolygon`

To query geospatial data:

1. Create an object with a property containing the embedded geospatial data.
2. Define the geospatial shape to set the boundary for the query.
3. Query using the `geoWithin` RQL operator, passing the shape as a parameter.

In the following query, we are checking that the coordinates of the embedded
`Location` property are contained within the `GeoCircle` shape, `smallCircle`:

```csharp
var smallCircle = new GeoCircle((47.8, -122.6), Distance.FromKilometers(10));
companies.Filter("Location geoWithin $0", smallCircle);
```

For more information on defining geospatial shapes and objects with embedded geospatial data,
see [Geospatial Data](model-data/data-types/geospatials.md).

## Backlink Queries
A backlink is an inverse relationship link that lets you look up objects
that reference another object. Backlinks use the to-one and to-many
relationships defined in your object schemas but reverse the direction.
Every relationship that you define in your schema implicitly has a
corresponding backlink, even if you don't declare a backlink property.

You can access backlinks in queries using the
`@links.<ObjectType>.<PropertyName>` syntax, where `<ObjectType>`
and `<PropertyName>` refer to a specific property on an object type
that references the queried object type.

```csharp
// Find items that belong to a project with a quota greater than 10 (@links)
items.Filter("@links.Project.items.quota > 10");
```

You can also declare a `[Backlink]` property to include the backlink in your
data model (see [Inverse Relationship](model-data/relationships.md#inverse-relationship)).
This lets you reference the backlink through its property name using standard
dot notation.

```csharp
// Find items that belong to a project with a quota greater than 10 ([Backlink] property)
items.Filter("projects.quota > 10");
```

The result of a backlink is treated like a collection and supports
collection operators.

```csharp
// Find items where any project that references the item has a quota greater than 0
items.Filter("ANY @links.Project.items.quota > 0");

// Find items where all projects that reference the item have a quota greater than 0
items.Filter("ALL @links.Project.items.quota > 0");
```

You can use aggregate operators on the backlink collection.

```csharp
// Find items that are referenced by multiple projects
items.Filter("projects.@count > 1");

// Find items that are not referenced by any project
items.Filter("@links.Project.items.@count == 0");

// Find items that belong to a project whose items have been worked on
// for more than 10 minutes on average
items.Filter("ANY @links.Project.items.items.@avg.progressMinutes > 10");
```

You can query the count of all relationships that point to an object by
using the `@count` operator directly on `@links`.

```csharp
// Find items that are not referenced by another object of any type
items.Filter("@links.@count == 0");
```

## Subqueries
Iterate through list properties with another query using the
`SUBQUERY()` predicate function.

Subqueries are useful for the following scenarios:

- Matching each object in a list property on multiple conditions
- Counting the number of objects that match a subquery

`SUBQUERY()` has the following structure:

```
SUBQUERY(<collection>, <variableName>, <predicate>)
```

- `collection`: The name of the property to iterate through
- `variableName`: A variable name of the element to use in the subquery
- `predicate`: The subquery predicate.
Use the variable specified by `variableName` to refer to the
currently-iterated element.

A subquery iterates through the given collection and checks the given predicate
against each object in the collection. The predicate can refer to the current
iterated object with the variable name passed to `SUBQUERY()`.

A subquery expression resolves to a list of objects.
Realm only supports the `@count` aggregate operator on the result
of a subquery. This allows you to count how many objects in the subquery
input collection matched the predicate.

You can use the count of the subquery result as you would any other number
in a valid expression. In particular, you can compare the count with the
number `0` to return all matching objects.

> **EXAMPLE:**
> The following example shows two subquery filters on a collection of projects.
>
> ```csharp
> // Returns projects with items that have not been completed
> // by a user named Alex.
> projects.Filter("SUBQUERY(items, $item, $item.isComplete == false AND $item.assignee == 'Alex').@count > 0");
>
> // Returns the projects where the number of completed items is
> // greater than or equal to the value of a project's `quota` property.
> projects.Filter("SUBQUERY(items, $item, $item.isComplete == true).@count >= quota");
>
> ```
>

## Sort, Distinct & Limit
Sort and limit the results collection of your query using additional operators
at the end of the predicate. To use them without a filter, start the query with
`TRUEPREDICATE`.

|Operator|Description|
| --- | --- |
|`SORT`|Specify the name of the property to compare, and whether to sort by ascending (`ASC`) or descending (`DESC`) order. If you specify multiple SORT fields, you must specify sort order for each field. With multiple sort fields, the query sorts by the first field, and then the second. For example, if you `SORT (priority DESC, name DESC)`, the query returns sorted by priority, and then by name when priority value is the same.|
|`DISTINCT`|Specify a name of the property to compare. Remove duplicates for that property in the results collection. If you specify multiple DISTINCT fields, the query removes duplicates by the first field, and then the second. For example, if you `DISTINCT (name, assignee)`, the query only removes duplicates where the values of both properties are the same.|
|`LIMIT`|Limit the results collection to the specified number.|

> **EXAMPLE:**
> Use the query engine's sort, distinct, and limit operators to find to-do items
where the assignee is Ali:
>
> - Sorted by priority in descending order
> - Enforcing uniqueness by name
> - Limiting the results to 5 items
>
> ```csharp
> items.Filter("assignee == 'Ali' SORT(priority DESC) DISTINCT(name) LIMIT(5)");
>
> // Without a filter:
> items.Filter("TRUEPREDICATE SORT(priority DESC) LIMIT(10)");
>
> ```
>
