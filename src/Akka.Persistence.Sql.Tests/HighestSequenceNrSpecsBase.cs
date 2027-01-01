// -----------------------------------------------------------------------
//  <copyright file="HighestSequenceNrSpecsBase.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Akka.Actor;
using Akka.Actor.Setup;
using Akka.Configuration;
using Akka.Persistence.Sql.Config;
using Akka.Persistence.Sql.Utility;
using Akka.Persistence.Sql.Tests.Common.Containers;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Interceptors;
using Xunit;

namespace Akka.Persistence.Sql.Tests
{
    /// <summary>
    ///     What has to hold for reads of the highest sequence number, with and without batching. A number that is too low
    ///     makes a recovered actor use sequence numbers twice.
    /// </summary>
    public abstract class HighestSequenceNrSpecsBase<T> where T : ITestContainer
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
        private readonly T _fixture;

        protected HighestSequenceNrSpecsBase(T fixture) => _fixture = fixture;

        [Theory(DisplayName = "Batched reads should return the same numbers as separate ones, without a transaction")]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task SameNumbers(bool compatibility, bool notInOneParameter)
        {
            await _fixture.InitializeDbAsync();
            await using var separate = await Journal.Start(_fixture, batching: false, compatibility);
            await using var batched = await Journal.Start(_fixture, batching: true, compatibility);
            // SQLite and SQL Server can not get this character in the parameter with all ids, and use another query.
            string Id(int i) => notInOneParameter ? $"pid-{i}-\ufffd" : $"pid-{i}";
            for (var id = 0; id < 30; id++)
            for (var sequenceNr = 1; sequenceNr <= id % 4; sequenceNr++)
                await separate.Write(Id(id), sequenceNr);

            if (compatibility)
            {
                // Left by older plugins: no events anymore, a lower number than the events, and a higher one.
                await using var connection = new DataConnection(new DataOptions().UseConnectionString(_fixture.ProviderName, _fixture.ConnectionString));
                foreach (var (id, number) in new[] { (0, 7), (3, 2), (7, 9) })
                {
                    await connection.ExecuteAsync(
                        "INSERT INTO journal_metadata (persistence_id, sequence_number) VALUES (@id, @number)",
                        new { id = Id(id), number });
                }
            }

            var reads = (
                from id in Enumerable.Range(0, 32)
                from min in new long[] { 0, 1, 2, 3, 8 }
                select (Id: Id(id), Min: min)).ToArray();
            var expected = new List<long>();
            foreach (var (id, min) in reads)
                expected.Add(await separate.Read(id, min));
            Assert.Contains(0, expected);
            Assert.Equal(compatibility ? 9 : 3, expected.Max());

            for (var round = 0; round < 5; round++)
                Assert.Equal(expected, await Task.WhenAll(reads.Select(r => batched.Read(r.Id, r.Min))));
            Assert.Equal(0, batched.Trace.Transactions);
            Assert.True(batched.Trace.Statements < reads.Length * 5 / 2, $"{batched.Trace.Statements} statements");
        }

        [Theory(DisplayName = "A configured isolation level should be used for the whole read")]
        [InlineData(false, "read-committed")]
        [InlineData(true, "read-committed")]
        [InlineData(true, "serializable")]
        public async Task ConfiguredIsolationLevel(bool batching, string level)
        {
            await _fixture.InitializeDbAsync();
            await using var journal = await Journal.Start(_fixture, batching, level: level);
            var ids = Enumerable.Range(0, 30).Select(i => $"pid-{i}").ToArray();
            foreach (var id in ids)
                await journal.Write(id, 1);
            journal.Trace.Reset();

            Assert.All(await Task.WhenAll(ids.Select(id => journal.Read(id, 0))), number => Assert.Equal(1, number));

            Assert.True(journal.Trace.Transactions > 0);
            Assert.Equal(0, journal.Trace.StatementsWithoutTransaction);
        }

        [Theory(DisplayName = "A read should not get the result of a read that started before it")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task NeverJoinsARunningRead(bool batching)
        {
            await _fixture.InitializeDbAsync();
            await using var writer = await Journal.Start(_fixture, batching: false);
            await using var reader = await Journal.Start(_fixture, batching);
            string[] ids = ["a", "b", "c"];
            foreach (var id in ids)
                await writer.Write(id, 1);

            for (var round = 1; round <= 5; round++)
            {
                // Has its result from the database, but does not return yet.
                var held = reader.Hold.Next();
                var first = ids.Select(id => reader.Read(id, 0)).ToArray();
                await held.Reached.WaitAsync(Timeout);

                foreach (var id in ids)
                    await writer.Write(id, round + 1);
                var second = ids.Select(id => reader.Read(id, 0)).ToArray();
                // Enough for the journal actor to start or queue them.
                await Task.Delay(50);
                held.Release();

                Assert.All(await Task.WhenAll(second).WaitAsync(Timeout), number => Assert.Equal(round + 1, number));
                // At least one of these really had an old number, or the test would prove nothing.
                Assert.Contains(round, (await Task.WhenAll(first).WaitAsync(Timeout)).Select(number => (int)number));
            }
        }

        [Theory(DisplayName = "A read should see a write of the same id that was started before it")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SeesPendingWrites(bool batching)
        {
            await _fixture.InitializeDbAsync();
            await using var journal = await Journal.Start(_fixture, batching);
            var ids = Enumerable.Range(0, 20).Select(i => $"pid-{i}").ToArray();
            for (var sequenceNr = 1; sequenceNr <= 15; sequenceNr++)
            {
                var writes = new List<Task>();
                var reads = new List<Task<long>>();
                foreach (var id in ids)
                {
                    writes.Add(journal.Write(id, sequenceNr));
                    reads.Add(journal.Read(id, 0));
                }

                Assert.All(await Task.WhenAll(reads).WaitAsync(Timeout), number => Assert.Equal(sequenceNr, number));
                await Task.WhenAll(writes).WaitAsync(Timeout);
            }
        }

        protected sealed class Journal : IAsyncDisposable
        {
            private readonly ActorSystem _system;
            private readonly IActorRef _journal;

            private Journal(T fixture, bool batching, bool compatibility, string level)
            {
                var options = new DataOptions()
                    .UseConnectionString(fixture.ProviderName, fixture.ConnectionString)
                    .UseInterceptor(Hold)
                    .UseTracing(TraceLevel.Info, Trace.Count);
                var setup = new MultiDataOptionsSetup();
                setup.AddDataOptions("akka.persistence.journal.sql", options);
                _system = ActorSystem.Create(
                    "highest-sequence-nr",
                    ActorSystemSetup.Create(
                        setup,
                        BootstrapSetup.Create().WithConfig(
                            ConfigurationFactory.ParseString(
                                    $$"""
                                      akka.persistence.journal {
                                          plugin = "akka.persistence.journal.sql"
                                          sql {
                                              provider-name = "{{fixture.ProviderName}}"
                                              connection-string = "{{fixture.ConnectionString}}"
                                              tag-write-mode = Csv
                                              read-isolation-level = {{level}}
                                              delete-compatibility-mode = {{(compatibility ? "on" : "off")}}
                                              highest-sequence-nr-batching.enabled = {{(batching ? "on" : "off")}}
                                          }
                                      }
                                      """)
                                .WithFallback(SqlPersistence.DefaultConfiguration))));
                _journal = Persistence.Instance.Apply(_system).JournalFor(null!);
            }

            public Counter Trace { get; } = new();
            public HoldOnClose Hold { get; } = new();

            public static async Task<Journal> Start(T fixture, bool batching, bool compatibility = false, string level = "unspecified")
            {
                var journal = new Journal(fixture, batching, compatibility, level);
                await journal._journal.Ask<Initialized>(IsInitialized.Instance, Timeout);
                journal.Trace.Reset();
                return journal;
            }

            /// <summary>What a recovering actor asks, with an upper bound that prevents the replay.</summary>
            public async Task<long> Read(string persistenceId, long min)
            {
                var result = await _journal.Ask<object>(
                    (Func<IActorRef, object>)(receiver => new ReplayMessages(min + 1, 0, 0, persistenceId, receiver)), Timeout, CancellationToken.None);
                return result is RecoverySuccess success
                    ? success.HighestSequenceNr
                    : throw new InvalidOperationException($"Read of {persistenceId} failed: {result}");
            }

            public async Task Write(string persistenceId, long sequenceNr)
            {
                var write = new AtomicWrite(new Persistent("event", sequenceNr, persistenceId));
                var result = await _journal.Ask<object>(
                    (Func<IActorRef, object>)(receiver => new WriteMessages([write], receiver, 1)), Timeout, CancellationToken.None);
                Assert.IsType<WriteMessagesSuccessful>(result);
            }

            public async ValueTask DisposeAsync() => await _system.Terminate();
        }

        /// <summary>Holds up the connection of a read after it got its result, and before the caller gets it.</summary>
        protected sealed class HoldOnClose : DataContextInterceptor
        {
            private Held? _next;

            public Held Next() => _next = new Held();

            public override async Task OnClosingAsync(DataContextEventData eventData)
            {
                if (Interlocked.Exchange(ref _next, null) is { } held)
                    await held.Wait();
            }

            public sealed class Held
            {
                private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
                private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

                public Task Reached => _reached.Task;
                public void Release() => _released.TrySetResult();

                public Task Wait()
                {
                    _reached.TrySetResult();
                    return _released.Task;
                }
            }
        }

        protected sealed class Counter
        {
            private int _transactions;
            private int _statements;
            private int _withoutTransaction;

            public int Transactions => Volatile.Read(ref _transactions);
            public int Statements => Volatile.Read(ref _statements);
            public int StatementsWithoutTransaction => Volatile.Read(ref _withoutTransaction);

            public void Reset() => _transactions = _statements = _withoutTransaction = 0;

            public void Count(TraceInfo info)
            {
                if (info.TraceInfoStep != TraceInfoStep.BeforeExecute)
                    return;

                if (info.Operation == TraceOperation.BeginTransaction)
                    Interlocked.Increment(ref _transactions);
                else if (info.Operation == TraceOperation.ExecuteReader)
                {
                    Interlocked.Increment(ref _statements);
                    if (info.DataConnection.Transaction is null)
                        Interlocked.Increment(ref _withoutTransaction);
                }
            }
        }
    }
}
