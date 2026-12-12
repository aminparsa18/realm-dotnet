# Troubleshooting - .NET SDK
## Build Errors in Model Classes
The source generator reports problems with model classes as build errors with an
`RLM` prefix. The most common ones are:

|Error|Cause|Fix|
| --- | --- | --- |
|RLM003|The model class is not declared `partial`.|Add `partial` to the class declaration (and to any classes it is nested in, RLM027).|
|RLM031|A persisted property is not declared `partial`.|Declare it as `public partial T Name { get; set; }`. Mark properties you don't want to store with `[Ignored]`.|
|RLM100|The project uses a C# version older than 13.|Remove any `LangVersion` setting below 13. Projects targeting .NET 10 use C# 14 by default.|
|RLM023|A property is a `DateTime`.|Use `DateTimeOffset`.|
|RLM029, RLM030|A collection property is assigned in its declaration or constructor.|Remove the assignment. Collections are created automatically.|

See [Define an Object Model](model-data/define-object-model.md) for the model rules.

### "Partial property must have an implementation part"
If every `partial` property in your models reports error CS9248, the source
generator is not running. Check that the project that declares the models
references the `Plugin.Maui.Realm` package, which carries the generator
(see [Install the .NET SDK](install.md)). If you reference the source instead of
the package, the project must reference `Realm.SourceGenerator` as an analyzer:

```xml
<ProjectReference Include="path/to/Plugin.Maui.Realm/Realm/Realm.SourceGenerator/Realm.SourceGenerator.csproj"
                  OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
```

## Native Library Not Found
If the first call into Realm throws a `RealmException` with the message
`"Realm could not load its native library 'realm-wrappers' ..."`, the native
library is missing from the app. The original `DllNotFoundException`,
`EntryPointNotFoundException` or `BadImageFormatException` is the
`InnerException`. Check that:

- The app project references the `Plugin.Maui.Realm` package, not only a class library
  that uses it.
- The app runs on a supported platform and architecture. On Android that is
  `arm64-v8a` and `x86_64`; `armeabi-v7a` and `x86` are not supported. See
  [Platform and Framework Compatibility](compatibility.md).
- Nothing removes the library during packaging, for example a custom trimming or
  packaging step.
- The native library was built for the configuration you are building. When
  referencing the SDK from source, `Realm.Native.InSolution.props` picks the
  library from `wrappers/build/` by `$(Configuration)`, so if only the `Release`
  wrappers are built, build the app with `-c Release`.

## Resolve a 'No Properties in Class' Exception
You may see a `System.InvalidOperationException` with the message
`"No properties in <ClassName>. A Realm model needs at least one persisted property."`.

Realm reads each model's schema from the code the source generator adds to the
class. This exception means the generated schema has no persisted properties,
for example because all of them are `[Ignored]` or not `partial` (the latter is
also a build error, RLM031). Add at least one persisted property.

Trimming does not cause this error: the generated code is annotated so the
trimmer and NativeAOT keep it (see
[Trimming and NativeAOT](compatibility.md#trimming-and-nativeaot)). Older Realm
versions reported `"No properties in <ClassName>, has linker stripped it?"`
in trimmed apps; that message no longer exists.

## Resolve a 'Has No Generated Implementation' Exception
You may see a `Realms.Exceptions.RealmException` with the message
`"<Type> has no generated implementation. Declare it as a partial class implementing IRealmObject or IEmbeddedObject..."`.

The class implements `IRealmObject` or `IEmbeddedObject`, but the Realm source
generator did not process it. Check that:

- The class is declared `partial` and implements `IRealmObject` or
  `IEmbeddedObject` directly.
- The project that declares the class references the `Plugin.Maui.Realm` package, which
  carries the source generator. A model in a separate class library needs the
  reference in that library.
- The build has no source generator errors (diagnostics starting with `RLM`).
- A code obfuscation tool is not renaming or removing the generated members.
  Configure the tool to ignore your model classes.

## Troubleshooting WriteAsync Issues
Inside the `WriteAsync()` method, we check for a non-null
`SynchronizationContext.Current` object to determine if the code executes on
the UI thread. This check may be inaccurate if you have set `Current` in your
worker threads. If you have set `SynchronizationContext.Current` in a
worker thread, call the `Write()` method instead of `WriteAsync()`.

For more information, see [Asynchronous Writes](crud/threading.md#asynchronous-writes).

## Resolving an 'AddDefaultTypes should be called before creating a Realm instance' Exception
You may see a `System.NotSupportedException` with the message "AddDefaultTypes
should be called before creating a Realm instance". This can happen when you have
multiple projects containing Realm models and you open a Realm instance before
all of them have been loaded in memory.

### Explanation of the Cause
.NET loads an assembly only when one of its types is first needed. The source
generator adds a module initializer to each assembly with models, which registers
those models in the default schema when the assembly loads. When you first open a
realm with the default schema, the schema is locked, and registering more types
afterwards results in the exception above.

### Resolution
There are four ways to resolve this issue:

1. Place your Realm models in the same assembly where you call `Realm.GetInstance`.
2. Load the assembly that contains your Realm models before opening the first
realm, by referencing one of its types:

```csharp
// In your models assembly
public static class MyAssemblyLoader
{
    public static void LoadMe() {}
}

// In your app, before opening a realm
MyAssemblyLoader.LoadMe();
```

3. Register the model types yourself before opening the first realm:

```csharp
RealmSchema.AddDefaultTypes(new[] { typeof(Person), typeof(Company) });
```

4. Specify the schema explicitly in the realm's configuration:

```csharp
var config = new RealmConfiguration
{
    Schema = new[] { typeof(Person), typeof(Company) }
};
```

## iOS/iPadOS Bad Alloc/Not Enough Memory Available
On iOS or iPadOS devices with little available memory, or where you have a
memory-intensive application that uses multiple realms or many notifications,
you may encounter the following error:

```console
libc++abi: terminating due to an uncaught exception of type std::bad_alloc: std::bad_alloc
```

This error typically indicates that a resource cannot be allocated because
not enough memory is available.

If you are building for iOS 15 or iPadOS 15 or later, you can add the
[Extended Virtual Addressing Entitlement](https://developer.apple.com/documentation/bundleresources/entitlements/com_apple_developer_kernel_extended-virtual-addressing)
to resolve this issue.

In a MAUI app, add these keys to `Platforms/iOS/Entitlements.plist` and set the
values to `true`:

```xml
<key>com.apple.developer.kernel.extended-virtual-addressing</key>
<true/>
<key>com.apple.developer.kernel.increased-memory-limit</key>
<true/>
```

The entitlements must also be enabled for your App ID in the Apple Developer
portal.
