// -----------------------------------------------------------------------
//  <copyright file="FirebirdContainer.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Akka.Util;
using Docker.DotNet.Models;
using FirebirdSql.Data.FirebirdClient;

namespace Akka.Persistence.Sql.Tests.Common.Containers
{
    /// <summary>
    ///     Fixture used to run Firebird (official firebirdsql/firebird image).
    ///     The container is removed on dispose; the database files live inside the container only.
    /// </summary>
    public sealed class FirebirdContainer : DockerContainer
    {
        private const string User = "akka";
        private const string Password = "akka";
        private const string RootPassword = "masterkey";
        private const string DataDirectory = "/var/lib/firebird/data";

        private string _database = $"{DataDirectory}/bootstrap.fdb";

        public FirebirdContainer() : base("firebirdsql/firebird", "5", $"firebird-{Guid.NewGuid():N}")
        {
        }

        public override string ConnectionString => BuildConnectionString(_database);

        public override string ProviderName => LinqToDB.ProviderName.Firebird5;

        private int Port { get; } = ThreadLocalRandom.Current.Next(13000, 14000);

        protected override string ReadyMarker => "Starting Firebird";

        protected override void ConfigureContainer(CreateContainerParameters parameters)
        {
            parameters.ExposedPorts = new Dictionary<string, EmptyStruct>
            {
                ["3050/tcp"] = new(),
            };

            parameters.HostConfig = new HostConfig
            {
                PortBindings = new Dictionary<string, IList<PortBinding>>
                {
                    ["3050/tcp"] = new List<PortBinding> { new() { HostPort = $"{Port}" } },
                },
            };

            parameters.Env = new[]
            {
                $"FIREBIRD_ROOT_PASSWORD={RootPassword}",
                $"FIREBIRD_USER={User}",
                $"FIREBIRD_PASSWORD={Password}",
                "FIREBIRD_DATABASE=bootstrap.fdb",
            };
        }

        public override async Task InitializeDbAsync()
        {
            // The server accepts connections slightly after it logs its start marker.
            await WaitForServerAsync();

            GenerateDatabaseName();
            _database = $"{DataDirectory}/{DatabaseName}.fdb";

            FbConnection.CreateDatabase(ConnectionString, pageSize: 16384, forcedWrites: false, overwrite: true);
        }

        private string BuildConnectionString(string database)
            => new FbConnectionStringBuilder
            {
                DataSource = "localhost",
                Port = Port,
                Database = database,
                UserID = User,
                Password = Password,
                Charset = "UTF8",
                Pooling = true,
            }.ToString();

        private async Task WaitForServerAsync()
        {
            var deadline = DateTime.UtcNow.AddSeconds(60);
            while (true)
            {
                try
                {
                    await using var connection = new FbConnection(BuildConnectionString($"{DataDirectory}/bootstrap.fdb"));
                    await connection.OpenAsync();
                    return;
                }
                catch (Exception) when (DateTime.UtcNow < deadline)
                {
                    await Task.Delay(500);
                }
            }
        }
    }
}
