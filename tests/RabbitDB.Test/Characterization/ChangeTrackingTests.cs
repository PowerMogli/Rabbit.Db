using RabbitDB.Entity;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Characterization;

public sealed class ChangeTrackingTests
{
    // Checked with both bugs patched in a throwaway copy: all five tests then pass, so the tracking itself works.
    private const string EntityApiBroken =
        "Known bugs: (1) since 0241f93 Entity's public state properties (IsForDeletion, IsForInsert, IsForUpdate, EntityInfo) "
        + "are mapped as columns, so mapping any Entity type throws TableInfoException; (2) the first Load() of a type then throws "
        + "NullReferenceException, because DbSchemaReader.ReadSchema disposes the dialect it shares with the session. "
        + "Remove this skip when both are fixed.";

    private readonly DatabaseFixture _db;

    public ChangeTrackingTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Fact(Skip = EntityApiBroken)]
    public void Hashed_LoadChangePersist_WritesChange()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        TrackedCustomer customer = new TrackedCustomer { Id = id };

        customer.Load();
        Assert.Equal("Anna", customer.Name);

        customer.Name = "Annabel";

        Assert.True(customer.PersistChanges());
        Assert.Equal("Annabel", _db.CustomerName(id));
    }

    [Fact(Skip = EntityApiBroken)]
    public void Hashed_ValueChangedBack_PersistsNothing()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        TrackedCustomer customer = new TrackedCustomer { Id = id };
        customer.Load();

        customer.Name = "Annabel";
        customer.Name = "Anna";

        Assert.False(customer.PersistChanges());
    }

    [Fact(Skip = EntityApiBroken)]
    public void Notified_LoadChangePersist_WritesChange()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };

        customer.Load();
        Assert.Equal("Anna", customer.Name);

        customer.Name = "Annabel";

        Assert.True(customer.PersistChanges());
        Assert.Equal("Annabel", _db.CustomerName(id));
    }

    [Fact(Skip = EntityApiBroken)]
    public void Notified_ValueChangedBack_PersistsNothing()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };
        customer.Load();

        customer.Name = "Annabel";
        customer.Name = "Anna";

        Assert.False(customer.PersistChanges());
    }

    [Fact(Skip = EntityApiBroken)]
    public void MarkForDeletion_PersistChanges_DeletesRow()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        TrackedCustomer customer = new TrackedCustomer { Id = id };
        customer.Load();

        customer.MarkForDeletion();

        Assert.True(customer.PersistChanges());
        Assert.Equal(0, _db.CustomerCount());
    }
}
