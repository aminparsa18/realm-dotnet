# Building the documentation site

The site at https://aminparsa18.github.io/Plugin.Maui.Realm/ is built with [DocFX](https://dotnet.github.io/docfx/)
from three sources:

* the guides in `Guides/`,
* the API reference, generated from the XML comments of `Realm/Realm/Realm.csproj`,
* `Docs/index.md`, `Docs/toc.yml` and `CHANGELOG.md`.

DocFX is a local .NET tool pinned in `dotnet-tools.json`. From the repository root:

```bash
dotnet tool restore
dotnet docfx Docs/docfx.json            # build into Docs/_site
dotnet docfx Docs/docfx.json --serve    # build and serve on http://localhost:8080
```

`.github/workflows/docs.yml` builds the site on every pull request that touches the docs or the library, and
deploys it to GitHub Pages when the change lands on `main`.
