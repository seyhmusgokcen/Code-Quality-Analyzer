using System.Threading.Tasks;
using Analyzer.Roslyn.AsyncConcurrency;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class DeadlockRiskAnalyzerTests
{
    [Fact]
    public async Task TaskWait_ReportsDiagnostic()
    {
        var test = @"
                    using System.Threading.Tasks;

                    class TestClass
                    {
                        public void TestMethod()
                        {
                            var task = Task.Delay(100);
                            task.Wait();
                        }
                    }";

        await VerifyAnalyzerAsync<DeadlockRiskAnalyzer>(test, "CQA303");
    }

    [Fact]
    public async Task TaskResult_ReportsDiagnostic()
    {
        var test = @"
                    using System.Threading.Tasks;

                    class TestClass
                    {
                        public void TestMethod()
                        {
                            var task = Task.FromResult(42);
                            int result = task.Result;
                        }
                    }";

        await VerifyAnalyzerAsync<DeadlockRiskAnalyzer>(test, "CQA303");
    }

    [Fact]
    public async Task AwaitUsage_NoDiagnostic()
    {
        var test = @"
                    using System.Threading.Tasks;

                    class TestClass
                    {
                        public async Task TestMethod()
                        {
                            await Task.Delay(100);
                        }
                    }";

        await VerifyAnalyzerAsync<DeadlockRiskAnalyzer>(test);
    }

    private static async Task VerifyAnalyzerAsync<TAnalyzer>(
        string source,
        params string[] diagnosticIds)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
        {
            TestCode = source,
        };

        foreach (var id in diagnosticIds)
        {
            test.ExpectedDiagnostics.Add(
                new DiagnosticResult(id, DiagnosticSeverity.Warning));
        }

        await test.RunAsync();
    }
}