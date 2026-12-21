// -----------------------------------------------------------------------
//  <copyright file="FirebirdDataOptionsEndToEndSpec.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using Akka.Persistence.Sql.Tests.Common.Containers;
using Xunit;

namespace Akka.Persistence.Sql.Tests.Firebird
{
    [Collection(nameof(FirebirdPersistenceSpec))]
    public class FirebirdDataOptionsEndToEndSpec: SqlDataOptionsEndToEndSpecBase<FirebirdContainer>
    {
        public FirebirdDataOptionsEndToEndSpec(ITestOutputHelper output, FirebirdContainer fixture) 
            : base(nameof(FirebirdDataOptionsEndToEndSpec), output, fixture) { }
    }
}
