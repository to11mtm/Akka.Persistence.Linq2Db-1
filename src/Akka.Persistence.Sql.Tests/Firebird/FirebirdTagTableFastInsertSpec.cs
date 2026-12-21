using Akka.Persistence.Sql.Tests.Common.Containers;
using Xunit;

namespace Akka.Persistence.Sql.Tests.Firebird;

[Collection(nameof(FirebirdPersistenceSpec))]
public class FirebirdTagTableFastInsertSpec : TagTableFastInsertSpecBase
{
    private readonly FirebirdContainer _fixture;

    public FirebirdTagTableFastInsertSpec(ITestOutputHelper output, FirebirdContainer fixture) : base(output)
    {
        _fixture = fixture;
    }

    // LinqToDB BasicBulkCopy.MaxParameters, used for Firebird.
    protected override int ProviderMaxParameters => 999;

    // Firebird allows 256 relation contexts per statement and LinqToDB renders one per row.
    protected override int MaxRowsPerCommand => 250;

    protected override int? RaisedMaxParameters => null;

    protected override bool SupportsSingleStatementTagInsert => false;

    protected override string ProviderName => _fixture.ProviderName;

    protected override string ConnectionString(string databaseId) => _fixture.ConnectionString;
}
