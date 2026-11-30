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

using Realms.SourceGenerator;

namespace Realms.SourceGenerator.Tests;

public class UtilsTests
{
    private static string DefaultIndent = new string(' ', 4);

    public static TheoryData<string, string> IndentTestCases = new()
    {
        { "", "" },
        { "abc", $"{DefaultIndent}abc" },
        { $"a{Environment.NewLine}b", $"{DefaultIndent}a{Environment.NewLine}{DefaultIndent}b" },
        { $"  abc{Environment.NewLine}{Environment.NewLine}", $"{DefaultIndent}  abc{Environment.NewLine}{Environment.NewLine}" },
        { $"a{Environment.NewLine}{Environment.NewLine}b", $"{DefaultIndent}a{Environment.NewLine}{Environment.NewLine}{DefaultIndent}b" },
    };

    [Theory]
    [MemberData(nameof(IndentTestCases))]
    public void IndentWorksAsIntended(string input, string expected)
    {
        var output = input.Indent();
        Assert.Equal(expected, output);
    }
}
