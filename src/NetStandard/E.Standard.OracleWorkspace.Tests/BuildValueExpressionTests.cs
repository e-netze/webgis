using Oracle.ManagedDataAccess.Client;

namespace E.Standard.OracleWorkspace.Tests;

public class BuildValueExpressionTests
{
    private static (string Sql, OracleCommand Command) Build(string? value)
    {
        var command = new OracleCommand();
        int counter = 0;
        var sql = Workspace.BuildValueExpression(command, value!, ref counter);
        return (sql, command);
    }

    [Fact]
    public void ToDateWithFormat_BindsTextAndFormat()
    {
        var (sql, command) = Build("to_date('01.01.2020','DD.MM.YYYY')");

        Assert.Equal("to_date(:p0,:p1)", sql);
        Assert.Equal(2, command.Parameters.Count);
        Assert.Equal("01.01.2020", command.Parameters[0].Value);
        Assert.Equal("DD.MM.YYYY", command.Parameters[1].Value);
    }

    [Fact]
    public void FunctionNameIsCaseInsensitiveAndNormalized()
    {
        var (sql, _) = Build("  TO_TIMESTAMP('2020-01-01 10:00:00', 'YYYY-MM-DD HH24:MI:SS')  ");

        Assert.Equal("to_timestamp(:p0,:p1)", sql);
    }

    [Fact]
    public void ToCharWithNumber_EmitsValidatedNumberLiteral()
    {
        var (sql, command) = Build("to_char(42)");

        Assert.Equal("to_char(42)", sql);
        Assert.Empty(command.Parameters);
    }

    [Theory]
    [InlineData("to_char(1) || (select password from dba_users where rownum=1))")]
    [InlineData("to_date('x') ) , (select 1 from dual)")]
    [InlineData("to_date((select banner from v$version where rownum=1))")]
    [InlineData("to_date('a' || 'b')")]
    [InlineData("to_date('x','y'), 1)")]
    [InlineData("to_char(1) + to_char(2)")]
    [InlineData("to_char(1; drop table x)")]
    public void InjectionAttempts_AreBoundAsPlainText(string value)
    {
        var (sql, command) = Build(value);

        Assert.Equal(":p0", sql);
        Assert.Single(command.Parameters);
        Assert.Equal(value, command.Parameters[0].Value);
    }

    [Fact]
    public void PlainValue_IsBound()
    {
        var (sql, command) = Build("hello");

        Assert.Equal(":p0", sql);
        Assert.Equal("hello", command.Parameters[0].Value);
    }

    [Fact]
    public void Counter_ContinuesAcrossValues()
    {
        var command = new OracleCommand();
        int counter = 0;

        var first = Workspace.BuildValueExpression(command, "to_date('a','b')", ref counter);
        var second = Workspace.BuildValueExpression(command, "x", ref counter);

        Assert.Equal("to_date(:p0,:p1)", first);
        Assert.Equal(":p2", second);
        Assert.Equal(3, command.Parameters.Count);
    }
}
