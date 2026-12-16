using RabbitDB.Entity;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Characterization;

public sealed class ChangeTrackingTests
{
    private readonly DatabaseFixture _db;

    public ChangeTrackingTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Fact]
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

    [Fact]
    public void Hashed_ValueChangedBack_PersistsNothing()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        TrackedCustomer customer = new TrackedCustomer { Id = id };
        customer.Load();

        customer.Name = "Annabel";
        customer.Name = "Anna";

        Assert.False(customer.PersistChanges());
    }

    [Fact]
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

    [Fact]
    public void Notified_ValueChangedBack_PersistsNothing()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };
        customer.Load();

        customer.Name = "Annabel";
        customer.Name = "Anna";

        Assert.False(customer.PersistChanges());
    }

    [Fact]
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
