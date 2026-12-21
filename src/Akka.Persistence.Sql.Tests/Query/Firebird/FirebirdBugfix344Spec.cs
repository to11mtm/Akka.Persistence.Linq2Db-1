// -----------------------------------------------------------------------
//  <copyright file="FirebirdBugfix344Spec.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using Akka.Persistence.Sql.Tests.Common.Containers;
using Akka.Persistence.Sql.Tests.Common.Query;
using Xunit;

namespace Akka.Persistence.Sql.Tests.Query.Firebird
{
    /// <summary>
    /// Need our own collection, to ensure that the database tables haven't been initialized yet
    /// </summary>
    [CollectionDefinition(nameof(FirebirdBugfix344Fixture), DisableParallelization = true)]
    public sealed class FirebirdBugfix344Fixture : ICollectionFixture<FirebirdContainer> { }
    
    [Collection(nameof(FirebirdBugfix344Fixture))]
    public class FirebirdBugfix344Spec : Bugfix344Spec<FirebirdContainer>
    {
        public FirebirdBugfix344Spec(ITestOutputHelper output, FirebirdContainer fixture) : base(output, fixture)
        {
            
        }
    }
}
