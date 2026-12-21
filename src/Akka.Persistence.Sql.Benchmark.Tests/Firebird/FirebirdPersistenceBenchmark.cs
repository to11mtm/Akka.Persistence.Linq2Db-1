// -----------------------------------------------------------------------
//  <copyright file="FirebirdPersistenceBenchmark.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using Akka.Persistence.Sql.Tests.Common.Containers;
using Xunit;

namespace Akka.Persistence.Sql.Benchmark.Tests.Firebird
{
    [CollectionDefinition(nameof(FirebirdPersistenceBenchmark), DisableParallelization = true)]
    public sealed class FirebirdPersistenceBenchmark : ICollectionFixture<FirebirdContainer> { }
}
