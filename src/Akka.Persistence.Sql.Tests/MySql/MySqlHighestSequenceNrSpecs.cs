// -----------------------------------------------------------------------
//  <copyright file="MySqlHighestSequenceNrSpecs.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using Akka.Persistence.Sql.Tests.Common.Containers;
using Xunit;
#if !DEBUG
using Akka.Persistence.Sql.Tests.Common.Internal.Xunit;
#endif

namespace Akka.Persistence.Sql.Tests.MySql
{
#if !DEBUG
    [SkipWindows]
#endif
    [Collection(nameof(MySqlPersistenceSpec))]
    public class MySqlHighestSequenceNrSpecs : HighestSequenceNrSpecsBase<MySqlContainer>
    {
        public MySqlHighestSequenceNrSpecs(MySqlContainer fixture) : base(fixture) { }
    }
}
