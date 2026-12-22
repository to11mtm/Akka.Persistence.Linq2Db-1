# Firebird support (experiment)

Branch `experiment/firebird`, based on `experiment/pg-insert-output-cte`. Target: Firebird 5 through
linq2db (`ProviderName.Firebird5`) and `FirebirdSql.Data.FirebirdClient` 10.3.4.

## What works

Run against the official `firebirdsql/firebird:5` image:

- Journal TCK (`FirebirdJournalSpec`) and snapshot TCK (`FirebirdSnapshotSpec`, `FirebirdSnapshotStoreSaveSnapshotSpec`).
- End-to-end and `DataOptions` end-to-end specs.
- All read-journal query specs, for both `tag-write-mode = Csv` and `TagTable`, plus the throttle specs and bugfix 344.
- `tagtable-asqueryable-insert-mode` `off`, `inline` and `parameterized` (`FirebirdTagTableFastInsertSpec`).
  linq2db renders `InsertWithOutput` over an `AsQueryable` source as `INSERT ... SELECT ... RETURNING`,
  and Firebird 5 returns every inserted row, so the ordering correlation works.

## What does not, and why

- Query cancellation specs are not ported. They hold a query by locking the journal table and look for the
  blocked session. Firebird readers use MVCC and never block on a table, so there is nothing to hold.
- `FirebirdDdlValidationSpec` does not exist: the generated DDL scripts (FluentMigrator based) have no Firebird variant.
- Single-statement, UNNEST and tags-as-json modes are PostgreSQL / SQL Server only and stay off. The fast-insert
  specs skip those cases and the "raise the parameter limit" case (no headroom is claimed above linq2db's 999).
- The embedded setup is not done, see below.

## Firebird specifics found

- linq2db creates tables with quoted, case-preserved lowercase names, wrapped in `EXECUTE BLOCK`, with the
  identity column implemented as a generator plus a `BEFORE INSERT` trigger (even for the Firebird 5 dialect).
  All hand-written SQL must therefore quote identifiers.
- A statement footer cannot be appended to that `EXECUTE BLOCK`, so the unique index and secondary indexes
  are created as separate statements (`Db/FirebirdIndexes.cs`, `AkkaDataConnection.EnsureFirebirdIndexesAsync`).
  Existence is checked in `RDB$INDICES`.
- Identifier limit is 63 characters in Firebird 4+ (31 in 3.0). Generated index names such as
  `<tag table>_persistence_id_sequence_nr_idx` exceed it with long table names, so they are shortened with a hash
  suffix. Table and column names are used as configured.
- Firebird allows 256 relation contexts per statement and linq2db renders each `AsQueryable` row as its own
  select, so one fast-path command is capped at 250 rows (`AkkaDataConnection.MaxRowsPerQueryableInsert`).
  With 999 parameters per command (linq2db's default for this provider) the parameter limit is the tighter one
  for parameterized mode (166 rows of 6 parameters).
- Schemas do not exist; `schema-name` is ignored for the index statements.
- linq2db reports the data provider as `Firebird4` dialect even when `Firebird5` is requested.

## Possible follow-up (not implemented)

Firebird has no data-modifying CTE, so the PostgreSQL single-statement shape does not carry over. A candidate to
measure is one `EXECUTE BLOCK` that inserts the journal rows with `RETURNING` and inserts the tag rows from the
returned orderings in the same block, which would save the second round trip. It is untested.

## Embedded (local, serverless) setup: skipped

`FirebirdSql.Data.FirebirdClient` can run embedded (`ServerType=Embedded`) but needs native Firebird binaries
(`fbclient.dll`, `engine13.dll`, ICU, ...). There is no package from the Firebird project itself. The NuGet
packages that ship them are:

| Package | Publisher | Notes |
| --- | --- | --- |
| `FirebirdDb.Embedded.V5.NativeAssets.Windows.X64` 3.0.6 (+ `NativeAssetManager`) | JakeSays | Firebird 5.0.4, individual, not a verified publisher |
| `Firebird.Embedded` 3.0.0 | Ronald Rogers | Firebird 3 |
| `Spartez.Firebird.Embedded` 3.0.6 | Ronald Rogers, Spartez | Firebird 3 |
| `Firebird.v2-5-x.Embedded` 2.5.6 | rene hankel | Firebird 2.5, old |

All are re-packaged third-party binaries from individual publishers; none is verified on nuget.org, and
the packages cannot be checked against the official release hashes without downloading the official archive
separately. Native DLLs loaded into the test process are a supply-chain risk, so no package was restored and no
embedded fixture was written. To enable it later, someone should pick a package, verify its binaries against the
hashes of the official Firebird release, and add an `FirebirdEmbeddedContainer : ITestContainer` modelled on
`MsSqliteContainer` that creates the database in a per-run temp directory and deletes it on dispose.

## Running

Docker Desktop (Linux containers) is required; the image is pulled on first use.

```
dotnet test src/Akka.Persistence.Sql.Tests -c Debug --filter "FullyQualifiedName~.Firebird."
```

Debug is used because the Release configuration skips Docker-based specs on Windows for the other databases;
the Firebird specs have no such skip.

Benchmarks (one process and one container per result, see the comment in the script):

```
dotnet build src/Akka.Persistence.Sql.Benchmark.Tests -c Release
AKKA_PERSISTENCE_SQL_BENCH_ITERATIONS=3 PASSES=1 CLEAN_OUT=1 \
  bash experiments/pg-single-statement-insert/bench-tagtable-modes.sh firebird "$TMPDIR/fb-bench"
```

`CLEAN_OUT=1` prints the summary and deletes the output directory (logs included) on exit.

Results of the full run: [TAGTABLE-MODES-2026-12-20.md](TAGTABLE-MODES-2026-12-20.md).

## How cleanup is guaranteed

- `FirebirdContainer` derives from `DockerContainer`, whose `Dispose`/`DisposeAsync` stop and force-remove the
  container. The database files are created inside the container (`/var/lib/firebird/data`), so removing the
  container removes them; nothing is written to the host and no volumes are mounted.
- The benchmark script writes logs only to the output directory it is given and, with `CLEAN_OUT=1`, removes it
  from an `EXIT` trap.
- Hard-killing the test process (for example stopping a running `dotnet test`) bypasses `Dispose` and leaves the
  container behind; that is true of the existing PostgreSQL and SQL Server fixtures too. Check with
  `docker ps -a --filter name=firebird-`.
