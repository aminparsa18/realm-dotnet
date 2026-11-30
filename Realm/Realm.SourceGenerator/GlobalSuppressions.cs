// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Usage", "CA1801:Review unused parameters", Justification = "The parameters are used when DEBUG is set", Scope = "member", Target = "~M:Realms.SourceGenerator.DiagnosticsEmitter.SerializeDiagnostics(Microsoft.CodeAnalysis.GeneratorExecutionContext,Realms.SourceGenerator.ClassInfo)")]
[assembly: SuppressMessage("MicrosoftCodeAnalysisCorrectness", "RS1035:Do not use APIs banned for analyzers", Justification = "There's no clear guidance on how to handle newline generation", Scope = "module")]
