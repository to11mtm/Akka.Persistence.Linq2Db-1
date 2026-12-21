// -----------------------------------------------------------------------
//  <copyright file="FirebirdSnapshotStoreSaveSnapshotSpec.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using System;
using Akka.Configuration;
using Akka.Persistence.Sql.Tests.Common.Containers;
using FluentAssertions.Extensions;
using Xunit;

namespace Akka.Persistence.Sql.Tests.Firebird
{
    [Collection(nameof(FirebirdPersistenceSpec))]
    public class FirebirdSnapshotStoreSaveSnapshotSpec: SnapshotStoreSaveSnapshotSpecBase
    {
        public FirebirdSnapshotStoreSaveSnapshotSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(Configuration(fixture), nameof(FirebirdSnapshotStoreSaveSnapshotSpec), output)
        {
        }

        private static Configuration.Config Configuration(FirebirdContainer fixture)
        {
            if (!fixture.InitializeDbAsync().Wait(10.Seconds()))
                throw new Exception("Failed to clean up database in 10 seconds");

            return ConfigurationFactory.ParseString(
                    $$"""
                      akka.persistence {
                          publish-plugin-commands = on
                          snapshot-store {
                              plugin = "akka.persistence.snapshot-store.sql"
                              sql {
                                  connection-string = "{{fixture.ConnectionString}}"
                                  provider-name = "{{fixture.ProviderName}}"
                              }
                          }
                      }
                      """)
                .WithFallback(SqlPersistence.DefaultConfiguration);
        }
    }
}
