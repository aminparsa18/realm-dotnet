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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace Realms.SourceGenerator;

internal class DiagnosticsEmitter
{
    private readonly GeneratorExecutionContext _context;

    public DiagnosticsEmitter(GeneratorExecutionContext context, GeneratorConfig generatorConfig)
    {
        _context = context;

        var customIgnoreAttribute = generatorConfig.CustomIgnoreAttribute;
        if (!string.IsNullOrEmpty(customIgnoreAttribute))
        {
            if (!customIgnoreAttribute!.StartsWith("[") || !customIgnoreAttribute.EndsWith("]"))
            {
                _context.ReportDiagnostic(Diagnostics.InvalidConfiguration(
                    field: "realm.custom_ignore_attribute",
                    description: $"The attribute(s) string should start with '[' and end with ']'. Actual value: {customIgnoreAttribute}."));

                generatorConfig.CustomIgnoreAttribute = null;
            }
        }
    }

    public void Emit(ParsingResults parsingResults)
    {
        foreach (var classInfo in parsingResults.ClassInfo.Where(classInfo => classInfo.Diagnostics.Any()))
        {
            try
            {
                SerializeDiagnostics(_context, classInfo);
                classInfo.Diagnostics.ForEach(_context.ReportDiagnostic);
            }
            catch (Exception ex)
            {
                _context.ReportDiagnostic(Diagnostics.UnexpectedError(classInfo.Name, ex.Message, ex.StackTrace));
                throw;
            }
        }

        parsingResults.GeneralDiagnostics.ForEach(_context.ReportDiagnostic);
    }

    private static void SerializeDiagnostics(GeneratorExecutionContext context, ClassInfo classInfo)
    {
#if DEBUG
        if (Environment.GetEnvironmentVariable("NO_GENERATOR_DIAGNOSTICS") != null)
        {
            return;
        }

        var serializedJson = ToJson(classInfo.Diagnostics.Select(Convert));

        var className = classInfo.HasDuplicatedName ? $"{classInfo.NamespaceInfo.ComputedName}_{classInfo.Name}" : classInfo.Name;

        // Discussion about emitting non-source files: https://github.com/dotnet/roslyn/issues/57608
        // Because of this the emitted files will have ".cs" extension.
        context.AddSource($"{className}.diagnostics", serializedJson);
#else
        return;
#endif
    }

#if DEBUG
    // Hand-written so the generator (netstandard2.0, loaded inside the compiler) carries no JSON library.
    // The output is read back by Realm.SourceGenerator.Tests with System.Text.Json.
    private static string ToJson(IEnumerable<DiagnosticInfo> infos)
    {
        var sb = new StringBuilder();
        sb.Append('[');
        var first = true;
        foreach (var info in infos)
        {
            sb.Append(first ? "\n" : ",\n");
            first = false;
            sb.Append("  {\n");
            sb.Append("    \"Id\": ").Append(Quote(info.Id)).Append(",\n");
            sb.Append("    \"Severity\": ").Append((int)info.Severity).Append(",\n");
            sb.Append("    \"Message\": ").Append(Quote(info.Message)).Append(",\n");
            sb.Append("    \"Location\": {\n");
            sb.Append("      \"StartLine\": ").Append(info.Location.StartLine).Append(",\n");
            sb.Append("      \"StartColumn\": ").Append(info.Location.StartColumn).Append(",\n");
            sb.Append("      \"EndLine\": ").Append(info.Location.EndLine).Append(",\n");
            sb.Append("      \"EndColumn\": ").Append(info.Location.EndColumn).Append('\n');
            sb.Append("    }\n");
            sb.Append("  }");
        }

        sb.Append(first ? "]" : "\n]");
        return sb.ToString();
    }

    private static string Quote(string value)
    {
        var sb = new StringBuilder(value.Length + 2);
        sb.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                default:
                    if (c < ' ')
                    {
                        sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(c);
                    }

                    break;
            }
        }

        return sb.Append('"').ToString();
    }
#endif

    private static DiagnosticInfo Convert(Diagnostic diag)
    {
        return new(diag.Id, diag.Severity, diag.GetMessage(), location: Convert(diag.Location));
    }

    private static DiagnosticLocation Convert(Location location)
    {
        // The +1 are necessary because line position start counting at 0
        var mapped = location.GetLineSpan();
        return new()
        {
            StartColumn = mapped.StartLinePosition.Character + 1,
            StartLine = mapped.StartLinePosition.Line + 1,
            EndColumn = mapped.EndLinePosition.Character + 1,
            EndLine = mapped.EndLinePosition.Line + 1,
        };
    }
}

internal class DiagnosticInfo
{
    public string Id { get; }

    public DiagnosticSeverity Severity { get; }

    public string Message { get; }

    public DiagnosticLocation Location { get; }

    public DiagnosticInfo(string id, DiagnosticSeverity severity, string message, DiagnosticLocation location)
    {
        Id = id;
        Severity = severity;
        Message = message;
        Location = location;
    }
}

internal class DiagnosticLocation
{
    public int StartLine { get; set; }

    public int StartColumn { get; set; }

    public int EndLine { get; set; }

    public int EndColumn { get; set; }
}
