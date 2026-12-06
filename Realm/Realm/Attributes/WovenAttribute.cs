////////////////////////////////////////////////////////////////////////////
//
// Copyright 2016 Realm Inc.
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

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Realms.Exceptions;
using Realms.Weaving;

namespace Realms;

/// <summary>
/// An attribute that links a model class to its generated <see cref="IRealmObjectHelper"/>. It is applied automatically by the
/// Realm source generator and should not be used manually.
/// </summary>
/// <remarks>
/// The helper type is annotated so that trimming and NativeAOT keep its parameterless constructor: the helper is the only
/// way the library reaches a model's schema and factory methods, so no other reflection over model types is needed.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Class)]
public class WovenAttribute : Attribute
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    internal Type HelperType { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="WovenAttribute"/> class.
    /// </summary>
    /// <param name="helperType">The type of the generated RealmObjectHelper for that class.</param>
    public WovenAttribute([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type helperType)
    {
        HelperType = helperType;
    }

    /// <summary>
    /// Creates the generated helper for a model type.
    /// </summary>
    /// <param name="type">A class implementing <see cref="IRealmObject"/> or <see cref="IEmbeddedObject"/>.</param>
    /// <returns>A new instance of the helper generated for <paramref name="type"/>.</returns>
    /// <exception cref="RealmException">Thrown if <paramref name="type"/> was not processed by the Realm source generator.</exception>
    internal static IRealmObjectHelper CreateHelper(Type type)
    {
        var wovenAtt = type.GetCustomAttribute<WovenAttribute>()
            ?? throw new RealmException($"{type.FullName} has no generated implementation. Declare it as a partial class implementing IRealmObject or IEmbeddedObject so the Realm source generator can implement it.");

        return (IRealmObjectHelper)Activator.CreateInstance(wovenAtt.HelperType)!;
    }
}
