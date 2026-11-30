////////////////////////////////////////////////////////////////////////////
//
// Copyright 2021 Realm Inc.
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
using System.IO;
using Realms.Logging;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class LoggerTests : IDisposable
{
    private readonly LogCategory _originalLogCategory = LogCategory.Realm;
    private readonly LogLevel _originalLogLevel = RealmLogger.GetLogLevel(LogCategory.Realm);
    private RealmLogger _originalLogger = null!;

    private class UserDefinedLogger : RealmLogger
    {
        private readonly Action<LogLevel, LogCategory, string> _logFunction;

        public UserDefinedLogger(Action<LogLevel, LogCategory, string> logFunction)
        {
            _logFunction = logFunction;
        }

        protected override void LogImpl(LogLevel level, LogCategory category, string message) => _logFunction(level, category, message);
    }

    public LoggerTests()
    {
        _originalLogger = RealmLogger.Default;
    }

    public void Dispose()
    {
        RealmLogger.Default = _originalLogger;
        RealmLogger.SetLogLevel(_originalLogLevel, _originalLogCategory);
    }

    private void AssertLogMessageContains(string actual, LogLevel level, LogCategory category, string message)
    {
        Assert.Contains(level.ToString(), actual, StringComparison.Ordinal);
        Assert.Contains(category.Name, actual, StringComparison.Ordinal);
        Assert.Contains(message, actual, StringComparison.Ordinal);
        Assert.Contains(DateTimeOffset.UtcNow.ToString("yyyy-MM-dd"), actual, StringComparison.Ordinal);
    }

    [Fact]
    public void Logger_CanSetDefaultLoggerToBuiltInLogger()
    {
        var messages = new List<string>();
        RealmLogger.Default = RealmLogger.Function(message => messages.Add(message));

        RealmLogger.Default.Log(LogLevel.Warn, LogCategory.Realm.SDK, "This is very dangerous!");

        Assert.Equal(1, messages.Count);
        AssertLogMessageContains(messages[0], LogLevel.Warn, LogCategory.Realm.SDK, "This is very dangerous!");
    }

    [Fact]
    public void Logger_CanSetDefaultLoggerToUserDefinedLogger()
    {
        var messages = new List<string>();
        RealmLogger.Default = new UserDefinedLogger((level, category, message) => messages.Add(RealmLogger.FormatLog(level, category, message)));

        RealmLogger.Default.Log(LogLevel.Warn, LogCategory.Realm.SDK, "A log message");

        Assert.Equal(1, messages.Count);
        AssertLogMessageContains(messages[0], LogLevel.Warn, LogCategory.Realm.SDK, "A log message");
    }

    [Fact]
    public void Logger_SkipsDebugMessagesByDefault()
    {
        var messages = new List<string>();
        RealmLogger.Default = RealmLogger.Function(message => messages.Add(message));

        RealmLogger.Default.Log(LogLevel.Debug, "This is a debug message!");

        Assert.Equal(0, messages.Count);
    }

    [Fact]
    public void Logger_SetsLogLevelAtGivenCategory()
    {
        var categories = LogCategory.NameToCategory.Values;
        foreach (var category in categories)
        {
            RealmLogger.SetLogLevel(LogLevel.All, category);
            Assert.Equal(LogLevel.All, RealmLogger.GetLogLevel(category));
        }
    }

    [Fact]
    public void Logger_SetsLogLevelAtSubcategories()
    {
        var storageCategories = new[]
        {
            LogCategory.Realm.Storage.Transaction,
            LogCategory.Realm.Storage.Query,
            LogCategory.Realm.Storage.Object,
            LogCategory.Realm.Storage.Notification
        };
        foreach (var category in storageCategories)
        {
            Assert.NotEqual(LogLevel.Error, RealmLogger.GetLogLevel(category));
        }

        RealmLogger.SetLogLevel(LogLevel.Error, LogCategory.Realm.Storage);
        foreach (var category in storageCategories)
        {
            Assert.Equal(LogLevel.Error, RealmLogger.GetLogLevel(category));
        }
    }

    [Theory]
    [InlineData(LogLevel.Error)]
    [InlineData(LogLevel.Info)]
    [InlineData(LogLevel.Debug)]
    public void Logger_WhenLevelIsSet_LogsOnlyExpectedLevels(LogLevel level)
    {
        var categories = LogCategory.NameToCategory.Values;
        foreach (var category in categories)
        {
            var messages = new List<string>();
            RealmLogger.Default = RealmLogger.Function(message => messages.Add(message));
            RealmLogger.SetLogLevel(level, category);

            RealmLogger.Default.Log(level - 1, category, "This is at level - 1");
            RealmLogger.Default.Log(level, category, "This is at the same level");
            RealmLogger.Default.Log(level + 1, category, "This is at level + 1");

            Assert.Equal(2, messages.Count);
            AssertLogMessageContains(messages[0], level, category, "This is at the same level");
            AssertLogMessageContains(messages[1], level + 1, category, "This is at level + 1");
        }
    }

    [Fact]
    public void Logger_LogsAtGivenCategory()
    {
        var categories = LogCategory.NameToCategory.Values;
        foreach (var category in categories)
        {
            var messages = new List<string>();
            RealmLogger.Default = RealmLogger.Function((message) => messages.Add(message));

            RealmLogger.Default.Log(LogLevel.Warn, category, "A log message");

            Assert.Equal(1, messages.Count);
            AssertLogMessageContains(messages[0], LogLevel.Warn, category, "A log message");
        }
    }

    [Fact]
    public void Logger_LogsSdkCategoryByDefault()
    {
        var messages = new List<string>();
        RealmLogger.Default = RealmLogger.Function((message) => messages.Add(message));

        RealmLogger.Default.Log(LogLevel.Warn, "A log message");

        Assert.Equal(1, messages.Count);
        AssertLogMessageContains(messages[0], LogLevel.Warn, LogCategory.Realm.SDK, "A log message");
    }

    [Fact]
    public void Logger_CallsCustomFunction()
    {
        var messages = new List<string>();
        RealmLogger.Default = RealmLogger.Function((level, category, message) => messages.Add(RealmLogger.FormatLog(level, category, message)));

        RealmLogger.Default.Log(LogLevel.Warn, LogCategory.Realm.SDK, "A log message");

        Assert.Equal(1, messages.Count);
        AssertLogMessageContains(messages[0], LogLevel.Warn, LogCategory.Realm.SDK, "A log message");
    }

    [Fact(Skip = "We have fewer log categories since we're manually removing the Sync-related ones")]
    public void Logger_MatchesCoreCategoryNames()
    {
        var coreCategoryNames = SharedRealmHandle.GetLogCategoryNames();
        var sdkCategoriesMap = LogCategory.NameToCategory;

        Assert.Equal(coreCategoryNames.Length, sdkCategoriesMap.Count);
        foreach (var name in coreCategoryNames)
        {
            Assert.True(sdkCategoriesMap.TryGetValue(name, out var category));
            Assert.Equal(name, category!.Name);
            Assert.Same(category, LogCategory.FromName(name));
        }
    }

    [Fact]
    public void Logger_WhenNonExistentCategoryName_FromNameThrows()
    {
        var nonExistentNames = new[] { "realm", "Realm.app", string.Empty };
        foreach (var name in nonExistentNames)
        {
            Assert.Contains($"Unexpected category name: '{name}'", Assert.Throws<ArgumentException>(() => LogCategory.FromName(name)).Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void FileLogger()
    {
        var tempFilePath = Path.GetTempFileName();

        RealmLogger.SetLogLevel(LogLevel.All);
        RealmLogger.Default = RealmLogger.File(tempFilePath);

        var warnMessage = "This is very dangerous!";
        var debugMessage = "This is a debug message!";
        var errorMessage = "This is an error!";
        var timeString = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd");

        RealmLogger.Default.Log(LogLevel.Warn, warnMessage);
        RealmLogger.Default.Log(LogLevel.Debug, debugMessage);
        RealmLogger.Default.Log(LogLevel.Error, errorMessage);

        var loggedStrings = File.ReadAllLines(tempFilePath);

        Assert.Equal(3, loggedStrings.Length);

        Assert.Contains(LogLevel.Warn.ToString(), loggedStrings[0], StringComparison.Ordinal);
        Assert.Contains(timeString, loggedStrings[0], StringComparison.Ordinal);
        Assert.Contains(warnMessage, loggedStrings[0], StringComparison.Ordinal);

        Assert.Contains(LogLevel.Debug.ToString(), loggedStrings[1], StringComparison.Ordinal);
        Assert.Contains(timeString, loggedStrings[1], StringComparison.Ordinal);
        Assert.Contains(debugMessage, loggedStrings[1], StringComparison.Ordinal);

        Assert.Contains(LogLevel.Error.ToString(), loggedStrings[2], StringComparison.Ordinal);
        Assert.Contains(timeString, loggedStrings[2], StringComparison.Ordinal);
        Assert.Contains(errorMessage, loggedStrings[2], StringComparison.Ordinal);
    }
}
