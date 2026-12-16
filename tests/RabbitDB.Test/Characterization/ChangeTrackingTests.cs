using System;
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
    public void Notified_TwoPropertiesChanged_WritesBoth()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };
        customer.Load();

        customer.Name = "Annabel";
        customer.Age = 31;

        Assert.True(customer.PersistChanges());
        Assert.Equal("Annabel", _db.CustomerName(id));
        Assert.Equal(31, Age(id));
    }

    [Fact]
    public void Notified_ChangeAgainAfterPersist_WritesNewValue()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };
        customer.Load();
        customer.Name = "Annabel";
        Assert.True(customer.PersistChanges());

        customer.Name = "Anni";

        Assert.True(customer.PersistChanges());
        Assert.Equal("Anni", _db.CustomerName(id));
    }

    // Notified tracking sees only properties that raise PropertyChanged.
    [Fact]
    public void Notified_PropertyWithoutNotification_IsNotTracked()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        PartlyNotifiedCustomer customer = new PartlyNotifiedCustomer { Id = id };
        customer.Load();

        customer.City = "Hamburg";

        Assert.False(customer.PersistChanges());
    }

    // After a persist, the persisted value is what "changed back" compares against, not the loaded one.
    [Fact]
    public void Hashed_ChangeBackAfterPersist_WritesValue()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        TrackedCustomer customer = new TrackedCustomer { Id = id };
        customer.Load();
        customer.Name = "Annabel";
        Assert.True(customer.PersistChanges());

        customer.Name = "Anna";

        Assert.True(customer.PersistChanges());
        Assert.Equal("Anna", _db.CustomerName(id));
    }

    [Fact]
    public void Notified_ChangeBackAfterPersist_WritesValue()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };
        customer.Load();
        customer.Name = "Annabel";
        Assert.True(customer.PersistChanges());

        customer.Name = "Anna";

        Assert.True(customer.PersistChanges());
        Assert.Equal("Anna", _db.CustomerName(id));
    }

    // A persisted change is no longer pending: persisting again without a change writes nothing.
    [Fact]
    public void Hashed_PersistAgainWithoutChange_PersistsNothing()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        TrackedCustomer customer = new TrackedCustomer { Id = id };
        customer.Load();
        customer.Name = "Annabel";
        Assert.True(customer.PersistChanges());

        Assert.False(customer.PersistChanges());
    }

    [Fact]
    public void Notified_PersistAgainWithoutChange_PersistsNothing()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };
        customer.Load();
        customer.Name = "Annabel";
        Assert.True(customer.PersistChanges());

        Assert.False(customer.PersistChanges());
    }

    // SetProperty compared the old value with instanceField.Equals(...), which threw for a null field.
    [Fact]
    public void Notified_SetValueOnNullField_Works()
    {
        int id = _db.InsertCustomer("Ben", null, 41, false);
        NotifiedCustomer customer = new NotifiedCustomer { Id = id };
        customer.Load();

        customer.City = "Hamburg";

        Assert.True(customer.PersistChanges());
        Assert.Equal("Hamburg", _db.Scalar($"SELECT {_db.Q("City")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = {_db.P("p0")}", id));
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

    private int Age(int id) =>
        Convert.ToInt32(_db.Scalar($"SELECT {_db.Q("Age")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = {_db.P("p0")}", id));
}
