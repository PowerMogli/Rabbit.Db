using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using RabbitDB.Contracts.Reader;
using RabbitDB.Session;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Characterization;

// Pins down what works today, before any fix.
public sealed class CrudTests
{
    private readonly DatabaseFixture _db;

    public CrudTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Fact]
    public void Insert_SetsGeneratedId_AndStoresRow()
    {
        Customer customer = new Customer { Name = "Anna", City = "Berlin", Age = 30, IsActive = true };

        using (DbSession session = _db.NewSession())
        {
            session.Insert(customer);
        }

        Assert.True(customer.Id > 0);
        Assert.Equal("Anna", _db.CustomerName(customer.Id));
    }

    [Fact]
    public void GetEntity_ByPrimaryKey_ReturnsRow()
    {
        int id = _db.InsertCustomer("Ben", null, 41, false);

        Customer customer;
        using (DbSession session = _db.NewSession())
        {
            customer = session.GetEntity<Customer>(id);
        }

        Assert.Equal(id, customer.Id);
        Assert.Equal("Ben", customer.Name);
        Assert.Null(customer.City);
        Assert.Equal(41, customer.Age);
        Assert.False(customer.IsActive);
    }

    [Fact]
    public void GetEntitySet_FiltersWithLinq()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        int ben = _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);
        string capturedName = "Anna";

        Assert.Equal(new[] { ben }, Ids(x => x.Name == "Ben"));
        Assert.Equal(new[] { anna }, Ids(x => x.Name == capturedName));
        Assert.Equal(new[] { cara }, Ids(x => x.Age < 30));
        Assert.Equal(new[] { anna }, Ids(x => x.Age > 26 && x.Age < 35));
        Assert.Equal(new[] { ben, cara }, Ids(x => x.Name == "Ben" || x.Name == "Cara"));
        Assert.Equal(new[] { ben }, Ids(x => x.City == null));
        Assert.Equal(new[] { cara }, Ids(x => x.Name.StartsWith("Ca")));
    }

    [Fact]
    public void GetEntitySet_FiltersOnBoolComparison()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        int ben = _db.InsertCustomer("Ben", null, 41, false);
        _db.InsertCustomer("Cara", "Hamburg", 25, true);

        Assert.Equal(new[] { anna }, Ids(x => x.IsActive == true && x.Age > 26));
        Assert.Equal(new[] { ben }, Ids(x => !x.IsActive));
    }

    [Fact]
    public void GetEntitySet_FiltersWithListContains()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);
        List<int> wanted = new List<int> { anna, cara };

        Assert.Equal(new[] { anna, cara }, Ids(x => wanted.Contains(x.Id)));
    }

    // C# 14 binds array.Contains to MemoryExtensions.Contains (a span), not to Enumerable.Contains.
    [Fact]
    public void GetEntitySet_FiltersWithArrayContains()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);
        int[] wanted = { anna, cara };

        Assert.Equal(new[] { anna, cara }, Ids(x => wanted.Contains(x.Id)));
    }

    [Fact]
    public void GetEntitySet_EmptyListContains_ReturnsNoRows()
    {
        _db.InsertCustomer("Anna", "Berlin", 30, true);
        List<int> wanted = new List<int>();

        Assert.Empty(Ids(x => wanted.Contains(x.Id)));
    }

    [Fact]
    public void GetEntitySet_WithSqlAndPositionalArgument()
    {
        _db.InsertCustomer("Anna", "Berlin", 30, true);
        int ben = _db.InsertCustomer("Ben", null, 41, false);

        int[] ids;
        using (DbSession session = _db.NewSession())
        {
            ids = session.GetEntitySet<Customer>($"SELECT * FROM {_db.Q("Customer")} WHERE {_db.Q("Age")} > @0", 35)
                         .Select(customer => customer.Id)
                         .ToArray();
        }

        Assert.Equal(new[] { ben }, ids);
    }

    [Fact]
    public void GetEntityReader_ReadsAllRows()
    {
        _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);

        List<string> names = new List<string>();
        using (DbSession session = _db.NewSession())
        using (IEntityReader<Customer> reader = session.GetEntityReader<Customer>())
        {
            while (reader.Read())
            {
                names.Add(reader.Current.Name);
            }
        }

        Assert.Equal(new[] { "Anna", "Ben" }, names.OrderBy(name => name));
    }

    [Fact]
    public void Update_Entity_WritesAllColumns()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

        using (DbSession session = _db.NewSession())
        {
            Customer customer = session.GetEntity<Customer>(id);
            customer.Name = "Annabel";
            customer.Age = 31;
            session.Update(customer);
        }

        Assert.Equal("Annabel", _db.CustomerName(id));
        Assert.Equal(31, Convert.ToInt32(_db.Scalar($"SELECT {_db.Q("Age")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = @p0", id)));
    }

    [Fact]
    public void Update_ByCriteria_SetsGivenColumns()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        int ben = _db.InsertCustomer("Ben", null, 41, false);

        using (DbSession session = _db.NewSession())
        {
            session.Update<Customer>(x => x.Id == anna, new { Name = "Annabel" });
        }

        Assert.Equal("Annabel", _db.CustomerName(anna));
        Assert.Equal("Ben", _db.CustomerName(ben));
    }

    [Fact]
    public void Delete_RemovesRow()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

        using (DbSession session = _db.NewSession())
        {
            session.Delete(session.GetEntity<Customer>(id));
        }

        Assert.Equal(0, _db.CustomerCount());
    }

    [Fact]
    public void ExecuteCommand_AndGetScalarValue_UsePositionalArguments()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

        int age;
        using (DbSession session = _db.NewSession())
        {
            session.ExecuteCommand($"UPDATE {_db.Q("Customer")} SET {_db.Q("Age")} = @0 WHERE {_db.Q("Id")} = @1", 99, id);
            age = session.GetScalarValue<int>($"SELECT {_db.Q("Age")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = @0", id);
        }

        Assert.Equal(99, age);
    }

    [Fact]
    public void GetScalarValue_Count_ReturnsInt()
    {
        Assert.SkipUnless(_db.IsSqlServer, "Known bug: PostgreSQL returns COUNT(*) as bigint, and GetScalarValue<int> casts the Int64 hard. "
                                           + "Remove this skip when fixing.");
        _db.InsertCustomer("Anna", "Berlin", 30, true);

        int count;
        using (DbSession session = _db.NewSession())
        {
            count = session.GetScalarValue<int>($"SELECT COUNT(*) FROM {_db.Q("Customer")}");
        }

        Assert.Equal(1, count);
    }

    private int[] Ids(Expression<Func<Customer, bool>> condition)
    {
        using DbSession session = _db.NewSession();
        return session.GetEntitySet(condition).Select(customer => customer.Id).OrderBy(id => id).ToArray();
    }
}
