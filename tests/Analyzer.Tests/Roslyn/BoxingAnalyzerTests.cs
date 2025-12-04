using System.Threading.Tasks;
using Analyzer.Roslyn.Performance;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class BoxingAnalyzerTests
{
    [Fact]
    public async Task ValueType_AssignedToObject_ReportsBoxing()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void TestMethod()
                        {
                            int value = 42;
                            object obj = value;
                        }
                    }";

        await VerifyAnalyzerAsync<BoxingAnalyzer>(test, "CQA101");
    }

    [Fact]
    public async Task StringInterpolation_WithValueType_ReportsBoxing()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void TestMethod()
                        {
                            int value = 42;
                            string result = $""Value: {value}"";
                        }
                    }";

        await VerifyAnalyzerAsync<BoxingAnalyzer>(test, "CQA101");
    }

    [Fact]
    public async Task ValueType_UsedDirectly_NoDiagnostic()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void TestMethod()
                        {
                            int value = 42;
                            int another = value + 10;
                            Console.WriteLine(another);
                        }
                    }";

        await VerifyAnalyzerAsync<BoxingAnalyzer>(test);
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