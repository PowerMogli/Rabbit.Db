using RabbitDB.Contracts.Attributes;
using RabbitDB.Entity.Entity;

namespace RabbitDbTests.Model;

// Plain object, mapped by convention (class name = table, property names = columns).
public class Customer
{
    public int Id { get; set; }

    public string Name { get; set; }

    public string City { get; set; }

    public int Age { get; set; }

    public bool IsActive { get; set; }
}

// Same table, change tracking by snapshot hashes (Entity default).
[Table("Customer")]
public class TrackedCustomer : Entity
{
    public int Id { get; set; }

    public string Name { get; set; }

    public string City { get; set; }

    public int Age { get; set; }

    public bool IsActive { get; set; }
}

// Same table, change tracking by PropertyChanged notifications.
[Table("Customer")]
public class NotifiedCustomer : NotifiedEntity
{
    private int _id;
    private string _name = string.Empty;
    private string _city = string.Empty;
    private int _age;
    private bool _isActive;

    public int Id { get => _id; set => SetProperty(() => Id, ref _id, value); }

    public string Name { get => _name; set => SetProperty(() => Name, ref _name, value); }

    public string City { get => _city; set => SetProperty(() => City, ref _city, value); }

    public int Age { get => _age; set => SetProperty(() => Age, ref _age, value); }

    public bool IsActive { get => _isActive; set => SetProperty(() => IsActive, ref _isActive, value); }
}

// Same table; City does not raise PropertyChanged, so notified tracking does not see its changes.
[Table("Customer")]
public class PartlyNotifiedCustomer : NotifiedEntity
{
    private int _id;
    private string _name = string.Empty;

    public int Id { get => _id; set => SetProperty(() => Id, ref _id, value); }

    public string Name { get => _name; set => SetProperty(() => Name, ref _name, value); }

    public string City { get; set; }

    public int Age { get; set; }

    public bool IsActive { get; set; }
}
