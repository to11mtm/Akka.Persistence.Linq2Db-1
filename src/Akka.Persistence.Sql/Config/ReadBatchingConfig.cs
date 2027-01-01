// -----------------------------------------------------------------------
//  <copyright file="ReadBatchingConfig.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using System;
using System.Globalization;

namespace Akka.Persistence.Sql.Config
{
    /// <summary>
    ///     Settings of a queue that combines concurrent reads of different persistence ids.
    /// </summary>
    public abstract class ReadBatchingConfig
    {
        private const int DefaultParallelism = 8;

        private protected ReadBatchingConfig(string settingName, bool enabled, int? parallelism, int batchSize)
        {
            if (parallelism < 1)
                throw new ArgumentOutOfRangeException(nameof(parallelism), parallelism, $"{settingName}.parallelism must be at least 1.");
            if (batchSize < 1)
                throw new ArgumentOutOfRangeException(nameof(batchSize), batchSize, $"{settingName}.batch-size must be at least 1.");

            Enabled = enabled;
            Parallelism = parallelism;
            BatchSize = batchSize;
        }

        private protected ReadBatchingConfig(string settingName, Configuration.Config config)
            : this(
                settingName,
                config.GetBoolean($"{settingName}.enabled", true),
                ParseParallelism(settingName, config.GetString($"{settingName}.parallelism", "auto")),
                config.GetInt($"{settingName}.batch-size", 25)) { }

        /// <summary>
        ///     If false, every read runs its own query on its own connection.
        /// </summary>
        public bool Enabled { get; }

        /// <summary>
        ///     Maximum number of queries, and so connections, running at the same time.
        ///     <c>null</c> (<c>auto</c> in HOCON) uses 1 for SQLite and 8 for all other databases.
        /// </summary>
        public int? Parallelism { get; }

        /// <summary>
        ///     Maximum number of persistence ids combined into one query.
        /// </summary>
        public int BatchSize { get; }

        // Transactions take the write lock of SQLite by default, also for reads, and Microsoft.Data.Sqlite sleeps
        // when it is taken. Parallel reads are then far slower than reads one after another.
        internal int ParallelismFor(bool isSqlite)
            => Parallelism ?? (isSqlite ? 1 : DefaultParallelism);

        private static int? ParseParallelism(string settingName, string value)
        {
            if (string.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
                return null;

            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parallelism)
                ? parallelism
                : throw new ArgumentException($"{settingName}.parallelism must be a number or auto, but was '{value}'.", nameof(value));
        }
    }

    /// <summary>
    ///     Settings of the queue that combines concurrent reads of the highest sequence number of different
    ///     persistence ids.
    /// </summary>
    public sealed class HighestSequenceNrBatchingConfig : ReadBatchingConfig
    {
        internal const string SettingName = "highest-sequence-nr-batching";

        public HighestSequenceNrBatchingConfig(bool enabled, int? parallelism, int batchSize)
            : base(SettingName, enabled, parallelism, batchSize) { }

        internal HighestSequenceNrBatchingConfig(Configuration.Config config) : base(SettingName, config) { }
    }
}
