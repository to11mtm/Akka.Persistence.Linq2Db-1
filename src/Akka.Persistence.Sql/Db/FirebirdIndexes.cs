// -----------------------------------------------------------------------
//  <copyright file="FirebirdIndexes.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Akka.Persistence.Sql.Config;

namespace Akka.Persistence.Sql.Db
{
    internal readonly record struct FirebirdIndex(string Name, string CreateStatement);

    /// <summary>
    ///     Index definitions for Firebird. These mirror the statement footers of the other providers,
    ///     but are executed as separate statements because Firebird has no multi-statement batches
    ///     outside of EXECUTE BLOCK, which is how LinqToDB already wraps its CREATE TABLE.
    ///     Identifiers are quoted because LinqToDB creates the tables with quoted, case-preserved names.
    /// </summary>
    internal static class FirebirdIndexes
    {
        // Maximum identifier length in Firebird 4 and later (31 in Firebird 3).
        private const int MaxIdentifierLength = 63;

        // Firebird has no schemas, so the schema name is not part of any object name.
        public static IEnumerable<FirebirdIndex> ForJournal(JournalConfig config)
        {
            var table = config.TableConfig.EventJournalTable.Name;
            var columns = config.TableConfig.EventJournalTable.ColumnNames;

            yield return Create($"{table}_uq", table, unique: true, columns.PersistenceId, columns.SequenceNumber);
            yield return Create($"{table}_{columns.Created}_idx", table, unique: false, columns.Created);
            yield return Create($"{table}_{columns.SequenceNumber}_idx", table, unique: false, columns.SequenceNumber);
        }

        public static IEnumerable<FirebirdIndex> ForTags(JournalConfig config)
        {
            var table = config.TableConfig.TagTable.Name;
            var columns = config.TableConfig.TagTable.ColumnNames;

            yield return Create(
                $"{table}_{columns.PersistenceId}_{columns.SequenceNumber}_idx",
                table,
                unique: false,
                columns.PersistenceId,
                columns.SequenceNumber);
            yield return Create($"{table}_{columns.Tag}_idx", table, unique: false, columns.Tag);
        }

        public static IEnumerable<FirebirdIndex> ForSnapshots(SnapshotConfig config)
        {
            var table = config.TableConfig.SnapshotTable.Name;
            var columns = config.TableConfig.SnapshotTable.ColumnNames;

            yield return Create($"{table}_{columns.SequenceNumber}_idx", table, unique: false, columns.SequenceNumber);
            yield return Create($"{table}_{columns.Created}_idx", table, unique: false, columns.Created);
        }

        private static FirebirdIndex Create(string name, string table, bool unique, params string[] columns)
        {
            name = Fit(name);
            var columnList = string.Join(", ", columns.Select(c => $"\"{c}\""));
            return new FirebirdIndex(
                name,
                $"CREATE {(unique ? "UNIQUE " : string.Empty)}INDEX \"{name}\" ON \"{table}\" ({columnList})");
        }

        /// <summary>
        ///     Shortens a generated index name to the identifier limit, keeping it stable and distinct
        ///     by replacing the tail with a hash of the full name.
        /// </summary>
        private static string Fit(string name)
        {
            if (name.Length <= MaxIdentifierLength)
                return name;

            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)), 0, 4).ToLowerInvariant();
            return $"{name.Substring(0, MaxIdentifierLength - hash.Length - 1)}_{hash}";
        }
    }
}
