# Contributing

## Filing Issues

Whether you find a bug, typo or an API call that could be clarified, please [file an issue](https://github.com/aminparsa18/Plugin.Maui.Realm/issues) on this GitHub repository.

When filing an issue, please provide as much of the following information as possible in order to help others fix it:

1. **Goals**
2. **Expected results**
3. **Actual results**
4. **Steps to reproduce**
5. **Code sample that highlights the issue** (a MAUI project that we can build ourselves is ideal)
6. **Version of Plugin.Maui.Realm / your IDE / the .NET SDK and MAUI workload**
7. **Version of target mobile OS**

## Contributing Enhancements

Contributions are welcome. Open an issue first for anything larger than a small fix, so the direction can be agreed
before you spend time on it. Then send a pull request.

This fork only serves .NET MAUI on Android, iOS and Windows. Changes that add support for other frameworks are
out of scope.

Before you open a pull request:

* Build the library with `dotnet build Realm/Realm/Realm.csproj`. The built-in .NET analyzers are configured in
  `.editorconfig`, and public API needs XML documentation.
* Run the source generator tests: `dotnet test --project Tests/SourceGenerators/Realm.SourceGenerator.Tests`.
* For changes to the library, run the main suite on a device through `Tests/Tests.Maui`, as described in the
  [README](README.md#running-the-tests).
* Add an entry under `Unreleased` in [CHANGELOG.md](CHANGELOG.md).

By contributing you agree that your contribution is licensed under the [Apache License 2.0](LICENSE).
