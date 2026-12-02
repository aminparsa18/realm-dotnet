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
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Realms.SourceGenerator;

/// <summary>
/// Generates the implementation of classes that implement <c>IRealmObject</c> or <c>IEmbeddedObject</c>.
/// </summary>
[Generator]
public class RealmGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var realmClasses = context.SyntaxProvider.CreateSyntaxProvider<RealmClassDeclaration>(
            static (node, _) => node is ClassDeclarationSyntax,
            static (syntaxContext, cancellationToken) =>
            {
                var declaration = (ClassDeclarationSyntax)syntaxContext.Node;
                var classSymbol = syntaxContext.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) as ITypeSymbol;
                return classSymbol?.IsAnyRealmObjectType() == true
                    ? new RealmClassDeclaration(classSymbol, declaration)
                    : default;
            })
            .Where(static candidate => candidate.IsMatch)
            .Collect();

        var config = context.AnalyzerConfigOptionsProvider.Select(
            static (options, _) => GeneratorConfig.ParseConfig(options.GlobalOptions));

        context.RegisterSourceOutput(
            realmClasses.Combine(context.CompilationProvider).Combine(config),
            static (productionContext, input) =>
            {
                var ((candidates, compilation), generatorConfig) = input;
                Execute(productionContext, compilation, candidates, generatorConfig);
            });
    }

    private static void Execute(
        SourceProductionContext context,
        Compilation compilation,
        ImmutableArray<RealmClassDeclaration> candidates,
        GeneratorConfig generatorConfig)
    {
        var realmClasses = new Dictionary<ITypeSymbol, RealmClassDefinition>(SymbolEqualityComparer.Default);

        foreach (var candidate in candidates)
        {
            if (!candidate.IsMatch)
            {
                continue;
            }

            if (realmClasses.TryGetValue(candidate.ClassSymbol!, out var definition))
            {
                definition.ClassDeclarations.Add(candidate.Declaration!);
            }
            else
            {
                realmClasses.Add(
                    candidate.ClassSymbol!,
                    new RealmClassDefinition(
                        candidate.ClassSymbol!,
                        new List<ClassDeclarationSyntax> { candidate.Declaration! }));
            }
        }

        var parser = new Parser(compilation, generatorConfig);
        var parsingResults = parser.Parse(realmClasses.Values);

        var diagnosticsEmitter = new DiagnosticsEmitter(context, generatorConfig);
        diagnosticsEmitter.Emit(parsingResults);

        var codeEmitter = new CodeEmitter(context, compilation, generatorConfig);
        codeEmitter.Emit(parsingResults);
    }
}

internal readonly struct RealmClassDeclaration
{
    public RealmClassDeclaration(ITypeSymbol classSymbol, ClassDeclarationSyntax declaration)
    {
        ClassSymbol = classSymbol;
        Declaration = declaration;
        IsMatch = true;
    }

    public ITypeSymbol ClassSymbol { get; } = null!;

    public ClassDeclarationSyntax Declaration { get; } = null!;

    public bool IsMatch { get; }
}

internal readonly struct RealmClassDefinition
{
    public RealmClassDefinition(ITypeSymbol classSymbol, List<ClassDeclarationSyntax> classDeclarations)
    {
        ClassSymbol = classSymbol;
        ClassDeclarations = classDeclarations;
    }

    public ITypeSymbol ClassSymbol { get; }

    public List<ClassDeclarationSyntax> ClassDeclarations { get; }
}
