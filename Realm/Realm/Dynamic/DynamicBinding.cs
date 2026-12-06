////////////////////////////////////////////////////////////////////////////
//
// Copyright 2026 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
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

namespace Realms.Dynamic;

/// <summary>
/// Trimming and AOT messages for the <c>dynamic</c> keyword support (<see cref="System.Dynamic.IDynamicMetaObjectProvider"/>).
/// </summary>
internal static class DynamicBinding
{
    public const string Reason = "Binding Realm objects and lists through the C# 'dynamic' keyword builds expression trees over reflected members. " +
        "Use the string-based DynamicApi (e.g. obj.DynamicApi.Get<T>(\"Name\")) in trimmed and NativeAOT apps.";

    public const string SuppressionJustification = "IDynamicMetaObjectProvider.GetMetaObject is only called by a dynamic binder. The C# binder " +
        "(Microsoft.CSharp) is itself annotated RequiresUnreferencedCode and RequiresDynamicCode, so the warning is reported at the 'dynamic' call site in user code.";
}
