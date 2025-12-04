using System.Threading.Tasks;
using Analyzer.Roslyn.Maintainability;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class ParameterCountAnalyzerTests
{
    [Fact]
    public async Task Method_WithTooManyParameters_ReportsDiagnostic()
    {
        var test = @"
                    class TestClass
                    {
                        public void MethodWithManyParams(int a, int b, int c, int d, int e, int f)
                        {
                        }
                    }";

        await VerifyAnalyzerAsync<ParameterCountAnalyzer>(test, "CQA003");
    }

    [Fact]
    public async Task Constructor_WithTooManyParameters_ReportsDiagnostic()
    {
        var test = @"
                    class TestClass
                    {
                        public TestClass(int a, int b, int c, int d, int e, int f, int g, int h)
                        {
                        }
                    }";

        await VerifyAnalyzerAsync<ParameterCountAnalyzer>(test, "CQA010");
    }

    [Fact]
    public async Task Method_WithAcceptableParameters_NoDiagnostic()
    {
        var test = @"
                    class TestClass
                    {
                        public void MethodWithFewParams(int a, int b, int c)
                        {
                        }
                    }";

        await VerifyAnalyzerAsync<ParameterCountAnalyzer>(test);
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