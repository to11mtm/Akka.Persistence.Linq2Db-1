// -----------------------------------------------------------------------
//  <copyright file="FirebirdCurrentEventsByPersistenceIdSpec.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using Akka.Persistence.Sql.Config;
using Akka.Persistence.Sql.Tests.Common.Containers;
using Akka.Persistence.Sql.Tests.Common.Query;
using Akka.Persistence.Sql.Tests.Firebird;
using Xunit;

namespace Akka.Persistence.Sql.Tests.Query.Firebird.TagTable
{
    [Collection(nameof(FirebirdPersistenceSpec))]
    public class FirebirdCurrentEventsByPersistenceIdSpec : BaseCurrentEventsByPersistenceIdSpec<FirebirdContainer>
    {
        public FirebirdCurrentEventsByPersistenceIdSpec(ITestOutputHelper output, FirebirdContainer fixture)
            : base(TagMode.TagTable, output, nameof(FirebirdCurrentEventsByPersistenceIdSpec), fixture) { }
    }
}
