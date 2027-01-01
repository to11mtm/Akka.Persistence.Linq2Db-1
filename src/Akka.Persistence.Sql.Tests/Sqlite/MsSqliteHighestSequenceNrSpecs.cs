// -----------------------------------------------------------------------
//  <copyright file="MsSqliteHighestSequenceNrSpecs.cs" company="Akka.NET Project">
//      Copyright (C) 2013-2023 .NET Foundation <https://github.com/akkadotnet/akka.net>
//  </copyright>
// -----------------------------------------------------------------------

using Akka.Persistence.Sql.Tests.Common.Containers;
using Xunit;

namespace Akka.Persistence.Sql.Tests.Sqlite
{
    [Collection(nameof(MsSqlitePersistenceSpec))]
    public class MsSqliteHighestSequenceNrSpecs : HighestSequenceNrSpecsBase<MsSqliteContainer>
    {
        public MsSqliteHighestSequenceNrSpecs(MsSqliteContainer fixture) : base(fixture) { }
    }
}
