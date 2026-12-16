using System;
using RabbitDB.Session;
using Xunit;

namespace RabbitDbTests.Correctness;

public sealed class CommandTests
{
    private readonly DatabaseFixture _db;

    public CommandTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    // A null positional argument threw a NullReferenceException instead of writing NULL.
    [Fact]
    public void ExecuteCommand_NullArgument_WritesNull()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

        using (DbSession session = _db.NewSession())
        {
            session.ExecuteCommand($"UPDATE {_db.Q("Customer")} SET {_db.Q("City")} = @0 WHERE {_db.Q("Id")} = @1", null, id);
        }

        Assert.Equal(DBNull.Value, _db.Scalar($"SELECT {_db.Q("City")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = @p0", id));
    }

    // A NULL result was cast hard and threw.
    [Fact]
    public void GetScalarValue_Null_ReturnsDefault()
    {
        int id = _db.InsertCustomer("Ben", null, 41, false);

        using DbSession session = _db.NewSession();
        string city = session.GetScalarValue<string>($"SELECT {_db.Q("City")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = @0", id);
        int? noRow = session.GetScalarValue<int?>($"SELECT {_db.Q("Age")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = @0", id + 1);
        int age = session.GetScalarValue<int>($"SELECT {_db.Q("Age")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = @0", id + 1);

        Assert.Null(city);
        Assert.Null(noRow);
        Assert.Equal(0, age);
    }

    [Fact]
    public void ExecuteCommand_NullInNamedArguments_WritesNull()
    {
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

        using (DbSession session = _db.NewSession())
        {
            session.ExecuteCommand(
                $"UPDATE {_db.Q("Customer")} SET {_db.Q("City")} = @town WHERE {_db.Q("Id")} = @id",
                new { town = (string)null, id });
        }

        Assert.Equal(DBNull.Value, _db.Scalar($"SELECT {_db.Q("City")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = @p0", id));
    }
}
