# Logging - .NET SDK
Realm logs messages from the database engine and the SDK through
`RealmLogger`, in the `Realms.Logging` namespace.

```csharp
using Realms.Logging;
```

## Set the Log Level
To control which messages are logged, call `RealmLogger.SetLogLevel()`.
Messages below the given level are dropped. The levels, from most to least
verbose, are `All`, `Trace`, `Debug`, `Detail`, `Info`, `Warn`, `Error`,
`Fatal`, and `Off`.

```csharp
RealmLogger.SetLogLevel(LogLevel.Debug);

// Read the current level:
var level = RealmLogger.GetLogLevel();

```

> **TIP:**
> To diagnose and troubleshoot errors while developing your
> application, set the log level to `Debug` or `Trace`. For production
> builds, use a less verbose level such as `Warn` for better performance.
>

### Log Categories
Without a category, `SetLogLevel()` and `GetLogLevel()` apply to
`LogCategory.Realm`, the top-level category that covers all messages. You can
set a different level for a subcategory:

```csharp
// Everything at Warn, but log queries in detail
RealmLogger.SetLogLevel(LogLevel.Warn);
RealmLogger.SetLogLevel(LogLevel.Debug, LogCategory.Realm.Storage.Query);

```

The available categories are:

- `LogCategory.Realm`: all messages
  - `LogCategory.Realm.SDK`: messages from the .NET SDK
  - `LogCategory.Realm.Storage`: database events
    - `LogCategory.Realm.Storage.Transaction`: creating, advancing, and committing transactions
    - `LogCategory.Realm.Storage.Query`: queries
    - `LogCategory.Realm.Storage.Object`: object changes
    - `LogCategory.Realm.Storage.Notification`: change notifications

## Choose Where Messages Go
By default, messages are written with `Console.WriteLine`. On Android this goes
to logcat (under the `DOTNET` tag), and on iOS to the device or simulator log.

To send messages elsewhere, set `RealmLogger.Default` before opening a realm.
The SDK provides these loggers:

- `RealmLogger.Console`: the default.
- `RealmLogger.File(path)`: appends messages to a file. It is not optimized for
  performance, so avoid it with verbose levels.
- `RealmLogger.Null`: discards all messages.
- `RealmLogger.Function(...)`: calls your own function for each message.

```csharp
RealmLogger.SetLogLevel(LogLevel.All);

// Receive the formatted message (with timestamp, level, and category):
RealmLogger.Default = RealmLogger.Function(message =>
{
    // Do something with the message
});

// Or receive the parts separately:
RealmLogger.Default = RealmLogger.Function((level, category, message) =>
{
    System.Diagnostics.Debug.WriteLine($"[Realm {level} {category}] {message}");
});

```

You can also derive from `RealmLogger` and override `LogImpl` to forward messages
to your app's logging framework, such as `Microsoft.Extensions.Logging`:

```csharp
public class MelRealmLogger(ILogger logger) : RealmLogger
{
    protected override void LogImpl(LogLevel level, LogCategory category, string message)
    {
        var msLevel = level switch
        {
            LogLevel.Fatal => Microsoft.Extensions.Logging.LogLevel.Critical,
            LogLevel.Error => Microsoft.Extensions.Logging.LogLevel.Error,
            LogLevel.Warn => Microsoft.Extensions.Logging.LogLevel.Warning,
            LogLevel.Info or LogLevel.Detail => Microsoft.Extensions.Logging.LogLevel.Information,
            LogLevel.Debug => Microsoft.Extensions.Logging.LogLevel.Debug,
            _ => Microsoft.Extensions.Logging.LogLevel.Trace,
        };
        logger.Log(msLevel, "[{Category}] {Message}", category, message);
    }
}

```
