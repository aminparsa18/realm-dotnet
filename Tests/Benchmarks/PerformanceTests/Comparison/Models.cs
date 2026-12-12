using System;
using Realms;

namespace PerformanceTests.Comparison
{
    /// <summary>One row of the data set, independent of the database it is written to.</summary>
    public readonly record struct ItemData(int Id, string Title, string Body, int Priority, bool IsDone, DateTimeOffset CreatedAt, int CategoryId);

    /// <summary>The deterministic data set every comparison benchmark writes to Realm and to SQLite.</summary>
    public static class DataSet
    {
        public const int CategoryCount = 10;

        /// <summary>Priorities are 0 to 9, so a filter on one priority matches about 10% of the rows.</summary>
        public const int PriorityCount = 10;

        private const string Alphabet = "abcdefghijklmnopqrstuvwxyz ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        private static readonly DateTimeOffset BaseTime = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public static string CategoryName(int categoryId) => $"Category {categoryId}";

        /// <summary>
        /// Generates <paramref name="rows"/> items with ids 1..rows: a 24 character title, a 120 character body,
        /// a priority 0-9, a done flag (30% true), a random creation time within a year and one of 10 categories.
        /// </summary>
        public static ItemData[] Generate(int rows, int seed = 12345)
        {
            var random = new Random(seed);
            var data = new ItemData[rows];
            for (var i = 0; i < rows; i++)
            {
                data[i] = new ItemData(
                    Id: i + 1,
                    Title: RandomText(random, 24),
                    Body: RandomText(random, 120),
                    Priority: random.Next(PriorityCount),
                    IsDone: random.Next(10) < 3,

                    // Whole microseconds plus the row number make every timestamp unique, so ordering by it is deterministic.
                    CreatedAt: BaseTime.AddSeconds(random.Next(0, 365 * 24 * 3600)).AddTicks(i * 10L),
                    CategoryId: random.Next(1, CategoryCount + 1));
            }

            return data;
        }

        private static string RandomText(Random random, int length)
        {
            return string.Create(length, random, static (span, rnd) =>
            {
                for (var i = 0; i < span.Length; i++)
                {
                    span[i] = Alphabet[rnd.Next(Alphabet.Length)];
                }
            });
        }
    }

    public partial class RealmCategory : IRealmObject
    {
        [PrimaryKey]
        public partial int Id { get; set; }

        public partial string Name { get; set; }
    }

    public partial class RealmItem : IRealmObject
    {
        [PrimaryKey]
        public partial int Id { get; set; }

        public partial string Title { get; set; }

        public partial string Body { get; set; }

        public partial int Priority { get; set; }

        public partial bool IsDone { get; set; }

        public partial DateTimeOffset CreatedAt { get; set; }

        public partial RealmCategory? Category { get; set; }
    }

    [SQLite.Table("Category")]
    public class SqliteCategory
    {
        [SQLite.PrimaryKey]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    [SQLite.Table("Item")]
    public class SqliteItem
    {
        [SQLite.PrimaryKey]
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        public int Priority { get; set; }

        public bool IsDone { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public int CategoryId { get; set; }
    }

    /// <summary>The result row of the join query in the relation benchmark.</summary>
    public class SqliteItemWithCategory : SqliteItem
    {
        public string CategoryName { get; set; } = string.Empty;
    }
}
