using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using Realms;
using SQLite;

namespace PerformanceTests.Comparison
{
    /// <summary>
    /// The operations every benchmark is built from. Each benchmark method calls the same operation for every
    /// database, so the two sides cannot drift apart by accident.
    /// </summary>
    public static class Operations
    {
        public const string MdsItemColumns = "Id, Title, Body, Priority, IsDone, CreatedAt, CategoryId";

        private const string MdsInsertSql = "INSERT INTO Item (Id, Title, Body, Priority, IsDone, CreatedAt, CategoryId) VALUES ($id, $title, $body, $priority, $isDone, $createdAt, $categoryId)";

        /// <summary>The 32-byte-per-key-part key used by all encrypted Realms in the benchmarks (64 bytes, as Realm requires).</summary>
        public static byte[] EncryptionKey { get; } = CreateKey();

        // ---- Realm ----

        public static RealmConfiguration RealmConfig(string path, bool encrypted = false) => new(path)
        {
            Schema = new[] { typeof(RealmItem), typeof(RealmCategory) },
            EncryptionKey = encrypted ? EncryptionKey : null,
        };

        /// <summary>Adds the categories (if needed) and returns them, indexed by id - 1.</summary>
        public static RealmCategory[] EnsureRealmCategories(Realm realm)
        {
            var categories = new RealmCategory[DataSet.CategoryCount];
            realm.Write(() =>
            {
                for (var i = 0; i < categories.Length; i++)
                {
                    var id = i + 1;
                    categories[i] = realm.Find<RealmCategory>(id) ?? realm.Add(new RealmCategory { Id = id, Name = DataSet.CategoryName(id) });
                }
            });

            return categories;
        }

        public static RealmItem NewRealmItem(in ItemData d, RealmCategory[] categories) => new()
        {
            Id = d.Id,
            Title = d.Title,
            Body = d.Body,
            Priority = d.Priority,
            IsDone = d.IsDone,
            CreatedAt = d.CreatedAt,
            Category = categories[d.CategoryId - 1],
        };

        /// <summary>Creates the objects and adds them in one write transaction.</summary>
        public static void InsertRealm(Realm realm, ItemData[] data, RealmCategory[] categories)
        {
            realm.Write(() =>
            {
                foreach (var d in data)
                {
                    realm.Add(NewRealmItem(d, categories));
                }
            });
        }

        // ---- sqlite-net-pcl ----

        public static SqliteItem NewSqliteItem(in ItemData d) => new()
        {
            Id = d.Id,
            Title = d.Title,
            Body = d.Body,
            Priority = d.Priority,
            IsDone = d.IsDone,
            CreatedAt = d.CreatedAt,
            CategoryId = d.CategoryId,
        };

        public static void EnsureSqliteNetCategories(SQLiteConnection connection)
        {
            connection.RunInTransaction(() =>
            {
                for (var id = 1; id <= DataSet.CategoryCount; id++)
                {
                    connection.InsertOrReplace(new SqliteCategory { Id = id, Name = DataSet.CategoryName(id) });
                }
            });
        }

        /// <summary>Creates the objects and inserts them in one transaction (InsertAll wraps the batch in a transaction).</summary>
        public static void InsertSqliteNet(SQLiteConnection connection, ItemData[] data)
        {
            var items = new List<SqliteItem>(data.Length);
            foreach (var d in data)
            {
                items.Add(NewSqliteItem(d));
            }

            connection.InsertAll(items, runInTransaction: true);
        }

        // ---- Microsoft.Data.Sqlite ----

        public static void EnsureMdsCategories(SqliteConnection connection)
        {
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT OR REPLACE INTO Category (Id, Name) VALUES ($id, $name)";
            var id = command.Parameters.Add("$id", SqliteType.Integer);
            var name = command.Parameters.Add("$name", SqliteType.Text);
            for (var i = 1; i <= DataSet.CategoryCount; i++)
            {
                id.Value = i;
                name.Value = DataSet.CategoryName(i);
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        }

        /// <summary>Inserts the rows with one prepared command inside one transaction.</summary>
        public static void InsertMds(SqliteConnection connection, ItemData[] data)
        {
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = MdsInsertSql;
            var parameters = AddInsertParameters(command);

            foreach (var d in data)
            {
                Bind(parameters, d);
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        }

        /// <summary>Inserts one row in its own implicit (auto-commit) transaction.</summary>
        public static void InsertOneMds(SqliteConnection connection, in ItemData d)
        {
            using var command = connection.CreateCommand();
            command.CommandText = MdsInsertSql;
            Bind(AddInsertParameters(command), d);
            command.ExecuteNonQuery();
        }

        public static SqliteItem ReadMds(SqliteDataReader reader) => new()
        {
            Id = reader.GetInt32(0),
            Title = reader.GetString(1),
            Body = reader.GetString(2),
            Priority = reader.GetInt32(3),
            IsDone = reader.GetInt32(4) != 0,
            CreatedAt = new DateTimeOffset(reader.GetInt64(5), TimeSpan.Zero),
            CategoryId = reader.GetInt32(6),
        };

        public static List<SqliteItem> QueryMds(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            var result = new List<SqliteItem>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(ReadMds(reader));
            }

            return result;
        }

        public static long ScalarMds(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            return Convert.ToInt64(command.ExecuteScalar());
        }

        public static int ExecuteMds(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            return command.ExecuteNonQuery();
        }

        // ---- Using the data: touching every column makes lazy (Realm) and eager (SQLite) loading comparable ----

        public static long Touch(RealmItem item) => item.Id + item.Title.Length + item.Body.Length + item.Priority + (item.IsDone ? 1 : 0) + (item.CreatedAt.UtcTicks & 0xFFFF);

        public static long Touch(SqliteItem item) => item.Id + item.Title.Length + item.Body.Length + item.Priority + (item.IsDone ? 1 : 0) + (item.CreatedAt.UtcTicks & 0xFFFF);

        public static long Touch(IEnumerable<RealmItem> items)
        {
            long sum = 0;
            foreach (var item in items)
            {
                sum += Touch(item);
            }

            return sum;
        }

        public static long Touch(IEnumerable<SqliteItem> items)
        {
            long sum = 0;
            foreach (var item in items)
            {
                sum += Touch(item);
            }

            return sum;
        }

        /// <summary>Picks <paramref name="count"/> existing ids pseudo-randomly, the same ones for every database.</summary>
        public static int[] RandomIds(int rows, int count, int seed = 777)
        {
            var random = new Random(seed);
            var ids = new int[count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = random.Next(1, rows + 1);
            }

            return ids;
        }

        private static SqliteParameter[] AddInsertParameters(SqliteCommand command) => new[]
        {
            command.Parameters.Add("$id", SqliteType.Integer),
            command.Parameters.Add("$title", SqliteType.Text),
            command.Parameters.Add("$body", SqliteType.Text),
            command.Parameters.Add("$priority", SqliteType.Integer),
            command.Parameters.Add("$isDone", SqliteType.Integer),
            command.Parameters.Add("$createdAt", SqliteType.Integer),
            command.Parameters.Add("$categoryId", SqliteType.Integer),
        };

        private static void Bind(SqliteParameter[] parameters, in ItemData d)
        {
            parameters[0].Value = d.Id;
            parameters[1].Value = d.Title;
            parameters[2].Value = d.Body;
            parameters[3].Value = d.Priority;
            parameters[4].Value = d.IsDone ? 1 : 0;
            parameters[5].Value = d.CreatedAt.UtcTicks;
            parameters[6].Value = d.CategoryId;
        }

        private static byte[] CreateKey()
        {
            var key = new byte[64];
            new Random(2024).NextBytes(key);
            return key;
        }
    }
}
