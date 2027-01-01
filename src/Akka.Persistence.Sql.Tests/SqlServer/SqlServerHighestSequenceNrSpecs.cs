// -----------------------------------------------------------------------
//  <copyright file="SqlServerHighestSequenceNrSpecs.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Akka.Persistence.Sql.Tests.Common.Containers;
using Microsoft.Data.SqlClient;
using Xunit;
#if !DEBUG
using Akka.Persistence.Sql.Tests.Common.Internal.Xunit;
#endif

namespace Akka.Persistence.Sql.Tests.SqlServer
{
#if !DEBUG
    [SkipWindows]
#endif
    [Collection(nameof(SqlServerPersistenceSpec))]
    public class SqlServerHighestSequenceNrSpecs : HighestSequenceNrSpecsBase<SqlServerContainer>
    {
        private readonly SqlServerContainer _fixture;

        public SqlServerHighestSequenceNrSpecs(SqlServerContainer fixture) : base(fixture) => _fixture = fixture;

        /// <summary>
        ///     SQL Server keeps the isolation level of the last transaction when a connection goes back to the pool.
        /// </summary>
        [Fact(DisplayName = "A read should not see uncommitted events because of the last user of its connection")]
        public async Task PooledIsolationLevel()
        {
            await _fixture.InitializeDbAsync();
            await using var journal = await Journal.Start(_fixture, batching: true);
            string[] ids = ["a", "b", "c", "d", "e", "f", "g", "h", "i", "j", "k", "l"];
            foreach (var id in ids)
                await journal.Write(id, 1);

            // Not from the pool of the journal
            await using var other = new SqlConnection(_fixture.ConnectionString + ";Application Name=other");
            await other.OpenAsync();
            await using var uncommitted = (SqlTransaction)await other.BeginTransactionAsync();
            await using var insert = new SqlCommand(
                """
                INSERT INTO journal (persistence_id, sequence_number, deleted, created, message, identifier, manifest, tags, writer_uuid)
                SELECT persistence_id, 2, deleted, created, message, identifier, manifest, tags, writer_uuid FROM journal WHERE sequence_number = 1
                """,
                other,
                uncommitted);
            Assert.Equal(ids.Length, await insert.ExecuteNonQueryAsync());

            // For example other code of the application, with the same connection string
            var pooled = await Task.WhenAll(Enumerable.Range(0, 30).Select(async _ =>
            {
                var connection = new SqlConnection(_fixture.ConnectionString);
                await connection.OpenAsync();
                await using var transaction = connection.BeginTransaction(IsolationLevel.ReadUncommitted);
                await transaction.CommitAsync();
                return connection;
            }));
            foreach (var connection in pooled)
                await connection.DisposeAsync();

            var reads = ids.Select(id => journal.Read(id, 0)).ToArray();
            await Task.WhenAny(Task.WhenAll(reads), Task.Delay(TimeSpan.FromSeconds(1)));
            await uncommitted.RollbackAsync();

            Assert.All(await Task.WhenAll(reads), number => Assert.Equal(1, number));
        }
    }
}
