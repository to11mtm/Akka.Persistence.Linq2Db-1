// -----------------------------------------------------------------------
//  <copyright file="FirebirdSqlJournalPerfSpec.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using System;
using System.Threading.Tasks;
using Akka.Configuration;
using Akka.Persistence.Sql.Config;
using Akka.Persistence.Sql.Tests.Common.Containers;
using FluentAssertions.Extensions;
using Xunit;

namespace Akka.Persistence.Sql.Benchmark.Tests.Firebird
{
    /// <summary>
    ///     CSV perf spec.
    /// </summary>
    [Collection(nameof(FirebirdPersistenceBenchmark))]
    public class FirebirdSqlCsvJournalPerfSpec : BaseFirebirdSqlJournalPerfSpec
    {
        public FirebirdSqlCsvJournalPerfSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(
                TagMode.Csv,
                nameof(FirebirdSqlCsvJournalPerfSpec),
                output,
                fixture)
        {
        }
    }

    /// <summary>
    ///     CSV perf spec with forced event tagging (2 tags per event).
    /// </summary>
    [Collection(nameof(FirebirdPersistenceBenchmark))]
    public class FirebirdSqlCsvTaggedJournalPerfSpec : BaseFirebirdSqlJournalPerfSpec
    {
        public FirebirdSqlCsvTaggedJournalPerfSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(
                TagMode.Csv,
                nameof(FirebirdSqlCsvTaggedJournalPerfSpec),
                output,
                fixture,
                forceTagging: true)
        {
        }
    }

    /// <summary>
    ///     TagTable perf spec.
    /// </summary>
    [Collection(nameof(FirebirdPersistenceBenchmark))]
    public class FirebirdSqlTagTableJournalPerfSpec : BaseFirebirdSqlJournalPerfSpec
    {
        public FirebirdSqlTagTableJournalPerfSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(
                TagMode.TagTable,
                nameof(FirebirdSqlTagTableJournalPerfSpec),
                output,
                fixture)
        {
        }
    }

    /// <summary>
    ///     TagTable perf spec with forced event tagging (2 tags per event); AsQueryable insert is off.
    /// </summary>
    [Collection(nameof(FirebirdPersistenceBenchmark))]
    public class FirebirdSqlTagTableTaggedJournalPerfSpec : BaseFirebirdSqlJournalPerfSpec
    {
        public FirebirdSqlTagTableTaggedJournalPerfSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(
                TagMode.TagTable,
                nameof(FirebirdSqlTagTableTaggedJournalPerfSpec),
                output,
                fixture,
                forceTagging: true)
        {
        }
    }

    /// <summary>
    ///     TagTable perf spec with forced event tagging and <c>tagtable-asqueryable-insert-mode = inline</c>.
    /// </summary>
    [Collection(nameof(FirebirdPersistenceBenchmark))]
    public class FirebirdSqlTagTableAsQueryableTaggedJournalPerfSpec : BaseFirebirdSqlJournalPerfSpec
    {
        public FirebirdSqlTagTableAsQueryableTaggedJournalPerfSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(
                TagMode.TagTable,
                nameof(FirebirdSqlTagTableAsQueryableTaggedJournalPerfSpec),
                output,
                fixture,
                tagTableQueryableInsertMode: TagTableQueryableInsertMode.Inline,
                forceTagging: true)
        {
        }
    }

    /// <summary>
    ///     TagTable perf spec with forced event tagging and <c>tagtable-asqueryable-insert-mode = parameterized</c>.
    /// </summary>
    [Collection(nameof(FirebirdPersistenceBenchmark))]
    public class FirebirdSqlTagTableAsQueryableParameterizedTaggedJournalPerfSpec : BaseFirebirdSqlJournalPerfSpec
    {
        public FirebirdSqlTagTableAsQueryableParameterizedTaggedJournalPerfSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(
                TagMode.TagTable,
                nameof(FirebirdSqlTagTableAsQueryableParameterizedTaggedJournalPerfSpec),
                output,
                fixture,
                tagTableQueryableInsertMode: TagTableQueryableInsertMode.Parameterized,
                forceTagging: true)
        {
        }
    }

    public abstract class BaseFirebirdSqlJournalPerfSpec : SqlJournalPerfSpec<FirebirdContainer>
    {
        /// <summary>
        ///     Base constructor for Firebird journal perf specs.
        ///     <para>
        ///         <paramref name="payloadSizeBytes"/> lets you attach a random <c>byte[]</c>
        ///         blob to every persisted <see cref="Cmd"/> so we can measure realistic I/O.
        ///     </para>
        /// </summary>
        protected BaseFirebirdSqlJournalPerfSpec(
            TagMode tagMode,
            string name,
            ITestOutputHelper output,
            FirebirdContainer fixture,
            TagTableQueryableInsertMode tagTableQueryableInsertMode = TagTableQueryableInsertMode.Off,
            bool forceTagging = false,
            int payloadSizeBytes = 0)
            : base(
                Configuration(fixture, tagMode, tagTableQueryableInsertMode, forceTagging),
                name,
                output,
                40,
                eventsCount: TestConstants.DockerNumMessages,
                payloadSizeBytes: payloadSizeBytes) { }

        private static Configuration.Config Configuration(
            FirebirdContainer fixture,
            TagMode tagMode,
            TagTableQueryableInsertMode tagTableQueryableInsertMode = TagTableQueryableInsertMode.Off,
            bool forceTagging = false)
        {
            if (!fixture.InitializeDbAsync().Wait(30.Seconds()))
                throw new Exception("Failed to clean up database in 30 seconds");

            var taggingConfig = forceTagging
                ? """
                  akka.persistence.journal.sql {
                      event-adapter-bindings {
                          "Akka.Persistence.Sql.Benchmark.Tests.Cmd, Akka.Persistence.Sql.Benchmark.Tests" = perf-tagger
                      }
                      event-adapters {
                          perf-tagger = "Akka.Persistence.Sql.Benchmark.Tests.CmdEventTagger, Akka.Persistence.Sql.Benchmark.Tests"
                      }
                  }
                  """
                : "";

            return ConfigurationFactory.ParseString(
                    $$"""
akka.persistence {
    publish-plugin-commands = on
    journal {
        plugin = "akka.persistence.journal.sql"
        sql {
            connection-string = "{{fixture.ConnectionString}}"
            provider-name = "{{fixture.ProviderName}}"
            tag-write-mode = {{tagMode}}
            use-clone-connection = true
            auto-initialize = true
            tagtable-asqueryable-insert-mode = "{{tagTableQueryableInsertMode.ToString().ToLowerInvariant()}}"
        }
    }
}
""")
                .WithFallback(ConfigurationFactory.ParseString(taggingConfig))
                .WithFallback(SqlPersistence.DefaultConfiguration);
        }

        [Fact]
        public async Task PersistenceActor_Must_measure_PersistGroup1000()
            => await RunGroupBenchmarkAsync(1000, 10);
    }
}
