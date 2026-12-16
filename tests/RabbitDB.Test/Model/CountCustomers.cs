using System.Data;
using RabbitDB.Query.StoredProcedure;

namespace RabbitDbTests.Model;

// SQL Server procedure dbo.CountCustomers with an output parameter (created by DatabaseFixture).
public class CountCustomers : SqlStoredProcedure
{
    public CountCustomers()
        : base("CountCustomers")
    {
        AddParameter("Count", 0, DbType.Int32, -1, ParameterDirection.Output);
    }

    public int Count => GetParameterValue<int>("Count");
}
