// -----------------------------------------------------------------------
//  <copyright file="FirebirdJournalSpec.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using System;
using Akka.Configuration;
using Akka.Persistence.Sql.Tests.Common.Containers;
using Akka.Persistence.TCK.Journal;
using FluentAssertions.Extensions;
using Xunit;

namespace Akka.Persistence.Sql.Tests.Firebird
{
    [Collection(nameof(FirebirdPersistenceSpec))]
    public class FirebirdJournalSpec : JournalSpec
    {
        public FirebirdJournalSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(Configuration(fixture), nameof(FirebirdJournalSpec), output)
        {
            Initialize();
        }

        protected override bool SupportsSerialization => false;

        public static Configuration.Config Configuration(FirebirdContainer fixture)
        {
            if (!fixture.InitializeDbAsync().Wait(30.Seconds()))
                throw new Exception("Failed to create database in 30 seconds");

            return ConfigurationFactory.ParseString(
                    @$"
akka.persistence {{
    publish-plugin-commands = on
    journal {{
        plugin = ""akka.persistence.journal.sql""
        sql {{
            connection-string = ""{fixture.ConnectionString}""
            provider-name = ""{fixture.ProviderName}""
        }}
    }}
}}")
                .WithFallback(SqlPersistence.DefaultConfiguration);
        }
    }
}
