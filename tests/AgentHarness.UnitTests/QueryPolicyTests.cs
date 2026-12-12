using AgentHarness.Infrastructure;

namespace AgentHarness.UnitTests;

public sealed class QueryPolicyTests
{
    [Theory]
    [InlineData("select * from report.LowStock;", true)]
    [InlineData("SELECT * FROM dbo.Customers", false)]
    [InlineData("DELETE FROM report.LowStock", false)]
    [InlineData("SELECT * FROM report.LowStock; SELECT 1", false)]
    [InlineData("SELECT * FROM report.LowStock WHERE 1=1", false)]
    [InlineData("SELECT * FROM report.LowStock UNION SELECT * FROM report.LowStock", false)]
    public void ParserAndReportAllowlistValidateTheEntireInput(string sql, bool expected) =>
        Assert.Equal(expected, ReportingTools.Validate(sql).Allowed);
}
