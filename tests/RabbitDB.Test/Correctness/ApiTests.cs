using System;
using RabbitDB.Entity;
using RabbitDB.Entity.Entity;
using RabbitDB.Storage;
using Xunit;

namespace RabbitDbTests.Correctness;

public sealed class ApiTests
{
    // SqlServerCe never had a dialect; the values of the others stay as they were.
    [Fact]
    public void DbEngine_ListsSupportedEngines()
    {
        Assert.Equal(new[] { "SqlServer", "MySql", "PostgreSql", "Oracle", "SqLite" }, Enum.GetNames<DbEngine>());
        Assert.Equal(new[] { 0, 2, 3, 4, 5 }, Array.ConvertAll(Enum.GetValues<DbEngine>(), engine => (int)engine));
    }

    // The fixture registers only RabbitDbTests.Model.*; an unregistered type threw a NullReferenceException.
    [Fact]
    public void Registrar_Unregistered_ThrowsClearMessage()
    {
        UnregisteredCustomer customer = new UnregisteredCustomer { Id = 1 };

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => customer.Load());

        Assert.Contains(typeof(UnregisteredCustomer).FullName, error.Message);
        Assert.Contains("Registrar", error.Message);
    }

    public class UnregisteredCustomer : Entity
    {
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
