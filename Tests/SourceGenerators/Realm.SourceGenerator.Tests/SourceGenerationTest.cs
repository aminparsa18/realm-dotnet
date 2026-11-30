////////////////////////////////////////////////////////////////////////////
//
// Copyright 2022 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License")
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

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Testing;
using Newtonsoft.Json;
using Realms.SourceGenerator;
using RealmGeneratorVerifier = SourceGeneratorTests.CSharpSourceGeneratorVerifier<Realms.SourceGenerator.RealmGenerator>;

namespace SourceGeneratorTests
{
    internal abstract class SourceGenerationTest
    {
        private static readonly string _buildFolder = Path.GetDirectoryName(typeof(SourceGenerationTest).Assembly.Location)!;
        private static readonly string _testFolder = _buildFolder.Substring(0, _buildFolder.IndexOf("Realm.SourceGenerator.Test", StringComparison.InvariantCulture));
        private static readonly string _assemblyToProcessFolder = Path.Combine(_testFolder, "SourceGeneratorAssemblyToProcess");

        protected static readonly string _testClassesPath = Path.Combine(_assemblyToProcessFolder, "TestClasses");
        protected static readonly string _errorClassesPath = Path.Combine(_assemblyToProcessFolder, "ErrorClasses");
        private static readonly string _supportClassesPath = Path.Combine(_assemblyToProcessFolder, "SupportClasses");
        private static readonly string _generatedFilesPath = Path.Combine(_assemblyToProcessFolder, "Generated",
            "Realm.SourceGenerator", "Realms.SourceGenerator.RealmGenerator");

        private readonly string[] _supportClasses = {
            "RealmObj",
            "EmbeddedObj",
        };

        [OneTimeSetUp]
        public void Setup()
        {
            Environment.SetEnvironmentVariable("NO_GENERATOR_DIAGNOSTICS", "true");
        }

        protected static string GetGeneratedFileNameForClass(string className) => $"{className}_generated.cs";

        protected static string GetDiagnosticFileNameForClass(string className) => $"{className}.diagnostics.cs";

        protected string GetSource(string filename, ClassFolder classFolder)
        {
            var folder = classFolder switch
            {
                ClassFolder.Test => _testClassesPath,
                ClassFolder.Error => _errorClassesPath,
                ClassFolder.Support => _supportClassesPath,
                _ => throw new NotImplementedException(),
            };

            return File.ReadAllText(Path.Combine(folder, $"{filename}.cs"));
        }

        protected string GetGeneratedForClass(string className)
        {
            var fileName = Path.Combine(_generatedFilesPath, GetGeneratedFileNameForClass(className));
            return File.Exists(fileName) ? File.ReadAllText(fileName) : throw new Exception($"File not found: {fileName}");
        }

        protected List<DiagnosticInfo> GetDiagnosticsForClass(string className)
        {
            var fileName = Path.Combine(_generatedFilesPath, GetDiagnosticFileNameForClass(className));
            return File.Exists(fileName) ? JsonConvert.DeserializeObject<List<DiagnosticInfo>>(File.ReadAllText(fileName))! : throw new Exception($"File not found: {fileName}");
        }

        protected async Task RunComparisonTest(string fileName, IEnumerable<string> classNames)
        {
            if (!classNames.Any())
            {
                classNames = new[] { fileName };
            }

            var source = GetSource(fileName, ClassFolder.Test);

            var test = new RealmGeneratorVerifier.Test();
            test.TestState.Sources.Add(source);

            foreach (var className in classNames)
            {
                var generated = GetGeneratedForClass(className);
                var generatedFileName = GetGeneratedFileNameForClass(className);

                test.TestState.GeneratedSources.Add((typeof(RealmGenerator), generatedFileName, generated));
            }

            AddExpectedModuleInitializer(test, (source, classNames));

            await test.RunAsync();
        }

        protected async Task RunErrorTest(string fileName, IEnumerable<string> classNames)
        {
            if (!classNames.Any())
            {
                classNames = new[] { fileName };
            }

            var source = GetSource(fileName, ClassFolder.Error);

            var test = new RealmGeneratorVerifier.Test();
            test.TestState.Sources.Add(source);

            foreach (var className in classNames)
            {
                var diagnostics = GetDiagnosticsForClass(className);

                test.TestState.ExpectedDiagnostics.AddRange(diagnostics.Select(Convert));
            }

            AddSupportClasses(test);

            // Classes with errors are not emitted, so only the support classes are registered.
            AddExpectedModuleInitializer(test, _supportClasses.Select(c => (GetSource(c, ClassFolder.Support), (IEnumerable<string>)new[] { c })).ToArray());

            await test.RunAsync();
        }

        /// <summary>
        /// Adds the expected <c>RealmModuleInitializer_generated.cs</c> for the given emitted classes. It mirrors
        /// <c>CodeEmitter.EmitModuleInitializer</c>: fully qualified names in ordinal order, no inaccessible (e.g. private
        /// nested) or [Explicit] classes, and no file at all when nothing is left.
        /// </summary>
        protected static void AddExpectedModuleInitializer(RealmGeneratorVerifier.Test test, params (string Source, IEnumerable<string> ClassNames)[] emitted)
        {
            var typeNames = new List<string>();
            foreach (var (source, classNames) in emitted)
            {
                var tree = CSharpSyntaxTree.ParseText(source);
                var model = CSharpCompilation.Create("ExpectedInitializer", new[] { tree }).GetSemanticModel(tree);
                var wanted = classNames.ToHashSet();

                foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    if (model.GetDeclaredSymbol(declaration) is not INamedTypeSymbol symbol || !wanted.Contains(symbol.Name))
                    {
                        continue;
                    }

                    var isExplicit = declaration.AttributeLists.SelectMany(l => l.Attributes)
                        .Any(a => a.Name.ToString() is "Explicit" or "ExplicitAttribute" or "Realms.Explicit" or "Realms.ExplicitAttribute");

                    if (!isExplicit && IsAccessibleFromAssembly(symbol))
                    {
                        typeNames.Add(symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                    }
                }
            }

            typeNames = typeNames.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
            if (typeNames.Count == 0)
            {
                return;
            }

            var typeofList = string.Join(Environment.NewLine, typeNames.Select(n => $"            typeof({n}),"));
            var expected = $@"// <auto-generated/>
#nullable enable

[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
internal static class RealmModuleInitializer
{{
    [global::System.Runtime.CompilerServices.ModuleInitializer]
    public static void Initialize()
    {{
        global::Realms.Schema.RealmSchema.AddDefaultTypes(new global::System.Type[]
        {{
{typeofList}
        }});
    }}
}}
";

            test.TestState.GeneratedSources.Add((typeof(RealmGenerator), "RealmModuleInitializer_generated.cs", expected));
        }

        private static bool IsAccessibleFromAssembly(INamedTypeSymbol type)
        {
            for (var current = type; current != null; current = current.ContainingType)
            {
                if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
                {
                    return false;
                }
            }

            return true;
        }

        protected static string BuildGlobalOptions(Dictionary<string, string> globalOptions)
        {
            return string.Join(Environment.NewLine, globalOptions.Select(go => $"{go.Key} = {go.Value}"));
        }

        private void AddSupportClasses(RealmGeneratorVerifier.Test test)
        {
            foreach (var supportClassName in _supportClasses)
            {
                var source = GetSource(supportClassName, ClassFolder.Support);
                test.TestState.Sources.Add(source);

                var generated = GetGeneratedForClass(supportClassName);
                var generatedFileName = GetGeneratedFileNameForClass(supportClassName);

                test.TestState.GeneratedSources.Add((typeof(RealmGenerator), generatedFileName, generated));
            }
        }

        protected static DiagnosticResult Convert(DiagnosticInfo info)
        {
            var dr = new DiagnosticResult(info.Id, info.Severity)
                .WithMessage(info.Message);

            if (info.Location != null)
            {
                dr = dr.WithSpan(info.Location.StartLine,
                    info.Location.StartColumn,
                    info.Location.EndLine,
                    info.Location.EndColumn);
            }

            return dr;
        }

        protected enum ClassFolder
        {
            Test,
            Error,
            Support,
        }
    }
}
