using Xunit;
using FluentAssertions;
using Analyzer.LLM.Safety;
using Analyzer.LLM.Enums;

namespace Analyzer.Tests.LLM;

public class SafetyFilterTests
{
    [Fact]
    public void CheckSafety_DangerousPattern_Detected()
    {
        var filter = new SafetyFilter();
        var suggestion = "You should run: rm -rf /";

        var result = filter.CheckSafety(suggestion);

        result.IsSafe.Should().BeFalse();
        result.Warnings.Should().NotBeEmpty();
        result.RiskLevel.Should().Be(RiskLevel.High);
    }

    [Fact]
    public void CheckSafety_SqlExecution_Detected()
    {
        var filter = new SafetyFilter();
        var suggestion = "Use EXEC(@sql) to run the query";

        var result = filter.CheckSafety(suggestion);

        result.IsSafe.Should().BeFalse();
        result.Warnings.Should().Contain(w => w.Contains("SQL"));
    }

    [Fact]
    public void CheckSafety_FileDelete_Warning()
    {
        var filter = new SafetyFilter();
        var suggestion = "Use File.Delete(path) to remove the file";

        var result = filter.CheckSafety(suggestion);

        result.Warnings.Should().Contain(w => w.Contains("deletion"));
    }

    [Fact]
    public void CheckSafety_SafeCode_PassesCheck()
    {
        var filter = new SafetyFilter();
        var suggestion = @"
                            Refactor the method to reduce complexity:
                            public void Process(List<int> items)
                            {
                                foreach (var item in items)
                                {
                                    Console.WriteLine(item);
                                }
                            }";

        var result = filter.CheckSafety(suggestion);

        result.IsSafe.Should().BeTrue();
        result.RiskLevel.Should().Be(RiskLevel.None);
    }
}