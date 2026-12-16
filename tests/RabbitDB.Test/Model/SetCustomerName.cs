using System.Data;
using RabbitDB.Query.StoredProcedure;

namespace RabbitDbTests.Model;

// SQL Server procedure dbo.SetCustomerName (created by DatabaseFixture).
public class SetCustomerName : SqlStoredProcedure
{
    public SetCustomerName(int id, string name)
        : base("SetCustomerName")
    {
        AddParameter("Id", id, DbType.Int32);
        AddParameter("Name", name, DbType.String, 100);
    }
}
