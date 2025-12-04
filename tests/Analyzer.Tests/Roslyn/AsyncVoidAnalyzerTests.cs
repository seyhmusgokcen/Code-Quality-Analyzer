using System.Threading.Tasks;
using Analyzer.Roslyn.AsyncConcurrency;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class AsyncVoidAnalyzerTests
{
    [Fact]
    public async Task AsyncVoidMethod_ReportsDiagnostic()
    {
        var test = @"
                    using System.Threading.Tasks;

                    class TestClass
                    {
                        public async void TestMethod()
                        {
                            await Task.Delay(100);
                        }
                    }";

        await VerifyAnalyzerAsync<AsyncVoidAnalyzer>(test, "CQA301");
    }

    [Fact]
    public async Task AsyncTaskMethod_NoDiagnostic()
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

        await VerifyAnalyzerAsync<AsyncVoidAnalyzer>(test);
    }

    [Fact]
    public async Task EventHandler_AsyncVoid_NoDiagnostic()
    {
        var test = @"
                    using System;
                    using System.Threading.Tasks;

                    class TestClass
                    {
                        public async void Button_Click(object sender, EventArgs e)
                        {
                            await Task.Delay(100);
                        }
                    }";

        await VerifyAnalyzerAsync<AsyncVoidAnalyzer>(test);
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