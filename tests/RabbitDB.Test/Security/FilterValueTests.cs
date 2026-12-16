using System;
using System.Linq;
using System.Linq.Expressions;
using RabbitDB.Contracts.Session;
using RabbitDB.Expressions;
using RabbitDB.Session;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Security;

// Values in LINQ filters must reach the database as parameters, never as SQL text.
public sealed class FilterValueTests
{
    private const string Payload = "' OR 1=1 --";

    private readonly DatabaseFixture _db;

    public FilterValueTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Theory]
    [InlineData("StartsWith")]
    [InlineData("EndsWith")]
    [InlineData("Contains")]
    public void StringFunctions_WriteValueAsParameter(string method)
    {
        Expression<Func<Customer, bool>> filter = method switch
        {
            "StartsWith" => x => x.Name.StartsWith(Payload),
            "EndsWith" => x => x.Name.EndsWith(Payload),
            _ => x => x.Name.Contains(Payload)
        };

        (string sql, object[] parameters) = Write(filter);

        Assert.DoesNotContain("1=1", sql);
        Assert.Contains(parameters, parameter => parameter is string text && text.Contains("1=1"));
    }

    [Fact]
    public void StringFunctions_ValueWithQuote_FindRow()
    {
        int obrien = _db.InsertCustomer("O'Brien", null, 50, true);
        _db.InsertCustomer("Brien", null, 51, true);

        Assert.Equal(new[] { obrien }, Ids(x => x.Name.StartsWith("O'B")));
        Assert.Equal(new[] { obrien }, Ids(x => x.Name.EndsWith("'Brien")));
        Assert.Equal(new[] { obrien }, Ids(x => x.Name.Contains("'Bri")));
    }

    [Fact]
    public void StartsWith_InjectionPayload_ReturnsNoRows()
    {
        _db.InsertCustomer("Anna", "Berlin", 30, true);
        string input = Payload;

        Assert.Empty(Ids(x => x.Name.StartsWith(input)));
    }

    [Fact]
    public void StartsWith_LikeWildcards_MatchLiterally()
    {
        int underscore = _db.InsertCustomer("A_1", null, 1, true);
        _db.InsertCustomer("AB1", null, 2, true);
        int percent = _db.InsertCustomer("50% off", null, 3, true);
        _db.InsertCustomer("500 off", null, 4, true);
        int bracket = _db.InsertCustomer("[x] y", null, 5, true);
        _db.InsertCustomer("x y", null, 6, true);

        Assert.Equal(new[] { underscore }, Ids(x => x.Name.StartsWith("A_")));
        Assert.Equal(new[] { percent }, Ids(x => x.Name.StartsWith("50%")));
        Assert.Equal(new[] { bracket }, Ids(x => x.Name.StartsWith("[x]")));
    }

    [Fact]
    public void StringConstant_WriteAsParameter()
    {
        (string sql, object[] parameters) = Write(x => x.Name == "O'Brien");

        Assert.DoesNotContain("Brien", sql);
        Assert.Contains("O'Brien", parameters);
    }

    [Fact]
    public void StringConstant_WithQuote_FindsRow()
    {
        int obrien = _db.InsertCustomer("O'Brien", null, 50, true);
        _db.InsertCustomer("Brien", null, 51, true);

        Assert.Equal(new[] { obrien }, Ids(x => x.Name == "O'Brien"));
    }

    // A string appended to the WHERE clause is SQL injection by design: filters go through expressions or parameters.
    [Fact]
    public void Sessions_OfferNoRawPredicate()
    {
        Type[] sessionTypes = { typeof(ReadOnlySession), typeof(DbSession), typeof(IReadOnlySession) };

        Assert.DoesNotContain(
            sessionTypes.SelectMany(type => type.GetMethods()).SelectMany(method => method.GetParameters()),
            parameter => parameter.Name == "additionalPredicate");
    }

    private (string Sql, object[] Parameters) Write(Expression<Func<Customer, bool>> filter)
    {
        using DbSession session = _db.NewSession();
        ExpressionWriter<Customer> writer = new ExpressionWriter<Customer>(session.SqlDialect.BuilderHelper, null);
        return (writer.Write(filter), writer.Parameters);
    }

    private int[] Ids(Expression<Func<Customer, bool>> condition)
    {
        using DbSession session = _db.NewSession();
        return session.GetEntitySet(condition).Select(customer => customer.Id).OrderBy(id => id).ToArray();
    }
}
