using RabbitDB.Contracts.Attributes;
using RabbitDB.Entity;
using RabbitDB.Entity.Entity;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Correctness
{
    public sealed class TrackingTests
    {
        private readonly DatabaseFixture _db;

        public TrackingTests(DatabaseFixture db)
        {
            _db = db;
            _db.ResetData();
        }

        [Fact]
        public void Tracking_EntitiesWithEqualHashCode_AreIndependent()
        {
            int annaId = _db.InsertCustomer("Anna", "Berlin", 30, true);
            int bertId = _db.InsertCustomer("Bert", "Hamburg", 40, true);
            SameHashCustomer anna = new SameHashCustomer { Id = annaId };
            SameHashCustomer bert = new SameHashCustomer { Id = bertId };
            anna.Load();
            bert.Load();

            bert.Name = "Bertram";

            Assert.True(bert.PersistChanges());
            Assert.Equal("Bertram", _db.CustomerName(bertId));
            Assert.Equal("Anna", _db.CustomerName(annaId));
        }
    }
}

namespace RabbitDbTests.Model
{
    // Two different rows whose objects report the same hash code, as value-based GetHashCode overrides do.
    // Only TrackingTests uses this type.
    [Table("Customer")]
    public class SameHashCustomer : Entity
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string City { get; set; }

        public int Age { get; set; }

        public bool IsActive { get; set; }

        public override int GetHashCode() => 1;
    }
}
