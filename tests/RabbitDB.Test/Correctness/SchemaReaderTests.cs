using RabbitDB.Contracts.Attributes;
using RabbitDB.Session;
using Xunit;

namespace RabbitDbTests.Correctness;

public sealed class SchemaReaderTests
{
    private readonly DatabaseFixture _db;

    public SchemaReaderTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    // RabbitDB reads a type's schema once per process, on its first use: only this test may use FirstUseCustomer.
    // An update by criteria reads it while compiling the command, after the session opened its connection.
    [Fact]
    public void UpdateByCriteria_FirstUseOfType_UpdatesRow()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

        using (DbSession session = _db.NewSession())
        {
            session.Update<FirstUseCustomer>(x => x.Id == id, new { Name = "Annabel" });
        }

        Assert.Equal("Annabel", _db.CustomerName(id));
    }

    // PostgreSQL identity columns (GENERATED ... AS IDENTITY) make their own values, like serial columns do.
    [Fact]
    public void Insert_IdentityColumn_SetsGeneratedId()
    {
        Ticket ticket = new Ticket { Title = "First" };

        using (DbSession session = _db.NewSession())
        {
            session.Insert(ticket);
        }

        Assert.True(ticket.Id > 0);
        Assert.Equal("First", _db.Scalar($"SELECT {_db.Q("Title")} FROM {_db.Q("Ticket")} WHERE {_db.Q("Id")} = {_db.P("p0")}", ticket.Id));
    }

    // A table whose key the caller sets has no value to read back after the insert.
    [Fact]
    public void Insert_NaturalKey_InsertsRow()
    {
        using (DbSession session = _db.NewSession())
        {
            session.Insert(new Country { Code = "DE", Name = "Germany" });
        }

        Assert.Equal("Germany", _db.Scalar($"SELECT {_db.Q("Name")} FROM {_db.Q("Country")} WHERE {_db.Q("Code")} = {_db.P("p0")}", "DE"));
    }

    public sealed class Country
    {
        public string Code { get; set; }

        public string Name { get; set; }
    }

    public sealed class Ticket
    {
        public int Id { get; set; }

        public string Title { get; set; }
    }

    [Table("Customer")]
    public sealed class FirstUseCustomer
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string City { get; set; }

        public int Age { get; set; }

        public bool IsActive { get; set; }
    }
}
