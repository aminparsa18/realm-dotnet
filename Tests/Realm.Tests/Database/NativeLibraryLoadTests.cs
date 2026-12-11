////////////////////////////////////////////////////////////////////////////
//
// Copyright 2022 Realm Inc.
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
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class NativeLibraryLoadTests
{
    [Theory]
    [InlineData(typeof(DllNotFoundException), true)]
    [InlineData(typeof(EntryPointNotFoundException), true)]
    [InlineData(typeof(BadImageFormatException), true)]
    [InlineData(typeof(InvalidOperationException), false)]
    [InlineData(typeof(NullReferenceException), false)]
    public void IsNativeLibraryLoadFailure_ClassifiesExceptions(Type exceptionType, bool expected)
    {
        var ex = (Exception)Activator.CreateInstance(exceptionType)!;

        Assert.Equal(expected, NativeCommon.IsNativeLibraryLoadFailure(ex));
    }

    [Fact]
    public void CreateNativeLibraryLoadException_ExplainsCausesAndKeepsInnerException()
    {
        var inner = new DllNotFoundException("Unable to load shared library 'realm-wrappers'");

        var ex = NativeCommon.CreateNativeLibraryLoadException(inner);

        Assert.IsType<RealmException>(ex);
        Assert.Same(inner, ex.InnerException);
        Assert.Contains("realm-wrappers", ex.Message);
        Assert.Contains("NuGet package is not referenced by the app project", ex.Message);
        Assert.Contains("ABI", ex.Message);
        Assert.Contains("trimming", ex.Message);
        Assert.Contains(inner.Message, ex.Message);
    }
}
