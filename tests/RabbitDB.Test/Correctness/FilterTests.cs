using System;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using RabbitDB.Contracts.Attributes;
using RabbitDB.Session;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Correctness;

public sealed class FilterTests
{
    private readonly DatabaseFixture _db;

    public FilterTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Fact]
    public void Where_BareBoolMember_Works()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);

        Assert.Equal(new[] { anna, cara }, Ids(x => x.IsActive));
        Assert.Equal(new[] { anna }, Ids(x => x.IsActive && x.Age > 26));
        Assert.Equal(new[] { anna }, Ids(x => x.Age > 26 && x.IsActive));
    }

    // OR was written without a space after it, so a following NOT became "ORNOT".
    [Fact]
    public void Where_OrWithNegatedCondition_Works()
    {
        _db.InsertCustomer("Anna", "Berlin", 30, true);
        int ben = _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);

        Assert.Equal(new[] { ben, cara }, Ids(x => x.Age > 40 || !x.Name.StartsWith("A")));
    }

    // LIKE, IN and the string functions wrote the property name instead of the mapped column name.
    [Fact]
    public void StringFunctions_UseMappedColumnName()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);

        Assert.Equal(new[] { anna }, MappedIds(x => x.Town.StartsWith("Ber")));
        Assert.Equal(new[] { cara }, MappedIds(x => x.Town.ToUpper() == "HAMBURG"));
        Assert.Equal(new[] { anna }, MappedIds(x => x.Town.Substring(0, 3) == "Ber"));
        Assert.Equal(new[] { anna }, MappedIds(x => x.Town.Length == 6));
    }

    [Fact]
    public void ListContains_UsesMappedColumnName()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);
        string[] towns = { "Berlin", "Hamburg" };

        Assert.Equal(new[] { anna, cara }, MappedIds(x => towns.Contains(x.Town)));
    }

    // A null element made the parameter code throw. In C#, Contains(null) matches null, so SQL needs IS NULL.
    [Fact]
    public void ListContains_WithNull_MatchesNullRows()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        int ben = _db.InsertCustomer("Ben", null, 41, false);
        int cara = _db.InsertCustomer("Cara", "Hamburg", 25, true);
        string[] withNull = { "Berlin", null };
        string[] onlyNull = { null };

        Assert.Equal(new[] { anna, ben }, Ids(x => withNull.Contains(x.City)));
        Assert.Equal(new[] { ben }, Ids(x => onlyNull.Contains(x.City)));
        Assert.Equal(new[] { anna }, Ids(x => x.IsActive && withNull.Contains(x.City)));
        Assert.Equal(new[] { cara }, Ids(x => !withNull.Contains(x.City)));
    }

    // GetColumnValue always returned default (issue #1).
    [Fact]
    public void GetColumnValue_ReturnsValue()
    {
        int anna = _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);

        using DbSession session = _db.NewSession();
        Assert.Equal("Berlin", session.GetColumnValue<Customer, string>(x => x.City, x => x.Id == anna));
        Assert.Equal(41, session.GetColumnValue<Customer, int>(x => x.Age, x => x.Name == "Ben"));
        Assert.Equal("Berlin", session.GetColumnValue<MappedCustomer, string>(x => x.Town, x => x.Name.StartsWith("An")));
        Assert.Null(session.GetColumnValue<Customer, string>(x => x.City, x => x.Name == "Nobody"));
    }

    // SQLite returns a DATETIME column as text: reading it must not depend on the machine's culture.
    [Fact]
    public void Load_DateTime_UnderOtherCalendar_ReadsSameValue()
    {
        _db.Execute($"DELETE FROM {_db.Q("Meeting")}");
        DateTime christmas = new DateTime(2026, 12, 24, 18, 0, 0, 123);
        int party = InsertMeeting("Party", christmas);

        CultureInfo culture = CultureInfo.CurrentCulture;
        try
        {
            // Umm al-Qura calendar: a culture-dependent parse reads 2026 as a Hijri year.
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            using DbSession session = _db.NewSession();
            Assert.Equal(christmas, session.GetEntitySet<Meeting>(x => x.Id == party).Single().StartsAt);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    // DateTime values were written as text in the current culture, which dropped the milliseconds.
    [Fact]
    public void Where_DateTimeValue_FindsRow()
    {
        _db.Execute($"DELETE FROM {_db.Q("Meeting")}");
        DateTime christmas = new DateTime(2026, 12, 24, 18, 0, 0, 123);
        int party = InsertMeeting("Party", christmas);
        int later = InsertMeeting("Later", christmas.AddDays(7));

        Assert.Equal(new[] { party }, MeetingIds(x => x.StartsAt == christmas));
        Assert.Equal(new[] { later }, MeetingIds(x => x.StartsAt > christmas));
        Assert.Equal(new[] { party }, MeetingIds(x => x.StartsAt == new DateTime(2026, 12, 24, 18, 0, 0, 123)));

        // A built expression holds the value as a constant, as query builders make them.
        ParameterExpression meeting = Expression.Parameter(typeof(Meeting), "x");
        Expression<Func<Meeting, bool>> built = Expression.Lambda<Func<Meeting, bool>>(
            Expression.Equal(Expression.Property(meeting, nameof(Meeting.StartsAt)), Expression.Constant(christmas)),
            meeting);
        Assert.Equal(new[] { party }, MeetingIds(built));
    }

    private int InsertMeeting(string title, DateTime startsAt) =>
        _db.InsertRow("Meeting", new[] { "Title", "StartsAt" }, title, startsAt);

    private int[] MeetingIds(Expression<Func<Meeting, bool>> condition)
    {
        using DbSession session = _db.NewSession();
        return session.GetEntitySet(condition).Select(meeting => meeting.Id).OrderBy(id => id).ToArray();
    }

    private int[] Ids(Expression<Func<Customer, bool>> condition)
    {
        using DbSession session = _db.NewSession();
        return session.GetEntitySet(condition).Select(customer => customer.Id).OrderBy(id => id).ToArray();
    }

    private int[] MappedIds(Expression<Func<MappedCustomer, bool>> condition)
    {
        using DbSession session = _db.NewSession();
        return session.GetEntitySet(condition).Select(customer => customer.Id).OrderBy(id => id).ToArray();
    }

    public sealed class Meeting
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public DateTime StartsAt { get; set; }
    }

    [Table("Customer")]
    public sealed class MappedCustomer
    {
        public int Id { get; set; }

        public string Name { get; set; }

        [Column("City")]
        public string Town { get; set; }

        public int Age { get; set; }

        public bool IsActive { get; set; }
    }
}
