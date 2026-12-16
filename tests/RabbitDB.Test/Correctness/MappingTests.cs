using System;
using System.Collections.Generic;
using RabbitDB.Contracts.Attributes;
using RabbitDB.Entity;
using RabbitDB.Entity.Entity;
using RabbitDB.Session;
using RabbitDB.SqlBuilder;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Correctness
{
    public sealed class MappingTests
    {
        private readonly DatabaseFixture _db;

        public MappingTests(DatabaseFixture db)
        {
            _db = db;
            _db.ResetData();
        }

        // Writing compared property names with column names, so a property with [Column] was dropped or written under its own name.
        [Fact]
        public void Insert_MappedColumnName_WritesColumn()
        {
            using (DbSession session = _db.NewSession())
            {
                session.Insert(new TownCustomer { Name = "Anna", Town = "Berlin", Age = 30, IsActive = true });
            }

            Assert.Equal("Berlin", _db.Scalar($"SELECT {_db.Q("City")} FROM {_db.Q("Customer")} WHERE {_db.Q("Name")} = {_db.P("p0")}", "Anna"));
        }

        [Fact]
        public void Update_MappedColumnName_InSet()
        {
            int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

            using (DbSession session = _db.NewSession())
            {
                session.Update(new TownCustomer { Id = id, Name = "Anna", Town = "Hamburg", Age = 30, IsActive = true });
            }

            Assert.Equal("Hamburg", City(id));
        }

        [Fact]
        public void PersistChanges_MappedColumnName_WritesColumn()
        {
            int id = _db.InsertCustomer("Anna", "Berlin", 30, true);
            TrackedTownCustomer customer = new TrackedTownCustomer { Id = id };
            customer.Load();
            Assert.Equal("Berlin", customer.Town);

            customer.Town = "Hamburg";

            Assert.True(customer.PersistChanges());
            Assert.Equal("Hamburg", City(id));
        }

        // SkipWhile skipped only leading key columns, so a key after another value went into SET.
        [Fact]
        public void Update_SkipColumnNotFirst_IsSkipped()
        {
            using DbSession session = _db.NewSession();
            session.Prepare<Customer>();

            string sql = SqlBuilder<Customer>.CreateUpdateStatement(
                session.SqlDialect,
                new[] { new KeyValuePair<string, object>("Name", "Anna"), new KeyValuePair<string, object>("Id", 5) });

            Assert.DoesNotContain(_db.Q("Id"), sql.Substring(0, sql.IndexOf(" WHERE ")));
        }

        // A null value was replaced by the column's default, read as text from the schema: "'none'" with its quotes,
        // or with PostgreSQL's cast.
        [Fact]
        public void Insert_NullValue_WritesNull()
        {
            _db.Execute($"DELETE FROM {_db.Q("Note")}");

            using (DbSession session = _db.NewSession())
            {
                session.Insert(new Note { Text = null });
            }

            Assert.Equal(DBNull.Value, _db.Scalar($"SELECT {_db.Q("Text")} FROM {_db.Q("Note")}"));
        }

        private object City(int id) => _db.Scalar($"SELECT {_db.Q("City")} FROM {_db.Q("Customer")} WHERE {_db.Q("Id")} = {_db.P("p0")}", id);

        public sealed class Note
        {
            public int Id { get; set; }

            public string Text { get; set; }
        }

        [Table("Customer")]
        public sealed class TownCustomer
        {
            public int Id { get; set; }

            public string Name { get; set; }

            [Column("City")]
            public string Town { get; set; }

            public int Age { get; set; }

            public bool IsActive { get; set; }
        }
    }
}

namespace RabbitDbTests.Model
{
    // Only MappingTests uses this type.
    [Table("Customer")]
    public class TrackedTownCustomer : Entity
    {
        public int Id { get; set; }

        public string Name { get; set; }

        [Column("City")]
        public string Town { get; set; }

        public int Age { get; set; }

        public bool IsActive { get; set; }
    }
}
