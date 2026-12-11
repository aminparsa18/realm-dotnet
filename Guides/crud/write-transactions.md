# Write Transactions - .NET SDK
## Overview
In addition to reading objects, you can create, update, and delete
objects from a realm. Because these operations modify the
state of the realm, we call them "writes", and **all writes to Realm
must be within a transaction**.

A transaction is a list of read and write operations that
Realm treats as a single indivisible operation. A transaction is an
*all or nothing* operation: either all of the operations in the transaction
succeed or none of the operations in the transaction take effect.

A realm allows only one open write transaction at a time. While a write
transaction is open, any other attempt to begin a write on the same realm file,
from any thread or process, waits until it completes. Reads are never blocked.

When all operations in a transaction complete, Realm either
commits it or cancels the transaction:

- When Realm commits a transaction, Realm writes
all changes to disk.
- When Realm cancels a write transaction (as when an operation in
the transaction causes an error), all changes are discarded
(or "rolled back").

## Initiate a Transaction
The .NET SDK provides a simple API you can use for most writes. The
`Write()` and `WriteAsync()` methods wrap all commands into a single
transaction and then commit the transaction. If the delegate throws, the
transaction is rolled back and the exception is rethrown.

The `Write()` and `WriteAsync()` methods are shorthand for using the
`BeginWrite()` and `Transaction.Commit()` methods, and their `Async`
counterparts (`BeginWriteAsync()` and `CommitAsync()`). In most cases, either
of these two write methods will meet your needs. If you need finer control over
the transaction, use `BeginWrite()` with one of these `Transaction` methods:

- `Commit()`
- `Rollback()`
- `Dispose()`, which rolls back the transaction if it has not been committed

The following code uses `Write()`:

```csharp
// Instantiate a class, as normal.
var dog = new Dog { Id = 42, Name = "Max", Age = 5 };

realm.Write(() =>
{
    // Add the instance to the realm.
    realm.Add(dog);
});

```

The same write with explicit control over the transaction looks like this:

```csharp
using (var transaction = realm.BeginWrite())
{
    // Perform a write op...
    realm.Add(dog);
    // Do other work that needs to be included in
    // this transaction

    transaction.Commit();
}
// If an exception is thrown before Commit(), disposing the
// transaction at the end of the using block rolls it back.

```

> **NOTE:**
> As with most C# async methods, the `WriteAsync`, `BeginWriteAsync`, and
`CommitAsync` methods can take a
[CancellationToken](https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtoken)
as a parameter, providing you with the option to cancel the operation before
the process completes. For how `WriteAsync` behaves on the UI thread and on
background threads, see [Asynchronous Writes](threading.md#asynchronous-writes).
>

## Check the Status of a Transaction
The `Transaction.State` property returns the current `TransactionState`:
`Running`, `Committed`, or `RolledBack`. You can use it to make sure you don't
commit or roll back a transaction twice, for example when a helper method may
already have finished the transaction:

```csharp
using (var transaction = realm.BeginWrite())
{
    // At this point, transaction.State == TransactionState.Running
    try
    {
        realm.Add(dog);
        UpdateRelatedObjects(realm, transaction); // may commit or roll back

        if (transaction.State == TransactionState.Running)
        {
            transaction.Commit();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex.Message);
        // Something went wrong; roll back the transaction
        // unless it has already been completed.
        if (transaction.State == TransactionState.Running)
        {
            transaction.Rollback();
        }
    }
}

```

## Writes Inside a Transaction
A realm can have only one write transaction open at a time, and transactions
cannot be nested. Calling `Write()` or `BeginWrite()` while a transaction is
already running on that realm throws a `RealmInvalidTransactionException`.

This matters for shared code that may run both on its own and from inside a
caller's transaction. Check `Realm.IsInTransaction` and either join the
running transaction or open a new one:

```csharp
static void WriteOrJoin(Realm realm, Action action)
{
    if (realm.IsInTransaction)
    {
        // Join the caller's transaction.
        action();
    }
    else
    {
        realm.Write(action);
    }
}

using (var transaction = realm.BeginWrite())
{
    WriteOrJoin(realm, () => realm.Add(new Dog { Id = 43, Name = "Rex" }));

    // Only the outer transaction decides the outcome: rolling it back
    // also discards the changes made by the joined write.
    transaction.Rollback();
}

```

> **NOTE:**
> A joined write has no transaction of its own, so it can't be committed or
rolled back independently. If the code you call throws, the exception
propagates to your outer transaction, which you must then roll back (disposing
an uncommitted `Transaction` does this).
>
