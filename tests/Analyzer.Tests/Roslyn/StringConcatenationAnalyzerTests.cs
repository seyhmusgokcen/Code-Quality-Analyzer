using System.Threading.Tasks;
using Analyzer.Roslyn.Performance;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class StringConcatenationAnalyzerTests
{
    [Fact]
    public async Task StringConcatenation_InLoop_ReportsDiagnostic()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void TestMethod()
                        {
                            string result = """";
                            for (int i = 0; i < 10; i++)
                            {
                                result += i.ToString();
                            }
                        }
                    }";

        await VerifyAnalyzerAsync<StringConcatenationAnalyzer>(test, "CQA102");
    }

    [Fact]
    public async Task StringConcatenation_OutsideLoop_NoDiagnostic()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void TestMethod()
                        {
                            string result = ""Hello"" + "" "" + ""World"";
                        }
                    }";

        await VerifyAnalyzerAsync<StringConcatenationAnalyzer>(test);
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