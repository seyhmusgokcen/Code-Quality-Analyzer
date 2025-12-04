using System.Threading.Tasks;
using Analyzer.Roslyn.Maintainability;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class ComplexityAnalyzerTests
{
    [Fact]
    public async Task ComplexMethod_WithHighCyclomaticComplexity_ReportsDiagnostic()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void ComplexMethod(int value)
                        {
                            if (value > 0)
                            {
                                if (value < 10)
                                {
                                    for (int i = 0; i < value; i++)
                                    {
                                        if (i % 2 == 0)
                                        {
                                            Console.WriteLine(i);
                                        }
                                        else if (i % 3 == 0)
                                        {
                                            Console.WriteLine(i * 2);
                                        }
                                        else
                                        {
                                            Console.WriteLine(i * 3);
                                        }
                                    }
                                }
                                else
                                {
                                    while (value > 5)
                                    {
                                        value--;
                                        if (value == 7)
                                            break;
                                    }
                                }
                            }
                        }
                    }";

        await VerifyAnalyzerAsync<ComplexityAnalyzer>(test, "CQA001");
    }

    [Fact]
    public async Task SimpleMethod_NoDiagnostic()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void SimpleMethod(int value)
                        {
                            if (value > 0)
                            {
                                Console.WriteLine(value);
                            }
                        }
                    }";

        await VerifyAnalyzerAsync<ComplexityAnalyzer>(test);
    }

    [Fact]
    public async Task MethodWithLogicalOperators_IncreasesComplexity()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void MethodWithLogic(int a, int b, int c)
                        {
                            if (a > 0 && b > 0 && c > 0)
                            {
                                if (a > b || b > c || c > a)
                                {
                                    if (a == b && b == c)
                                    {
                                        Console.WriteLine(""Equal"");
                                    }
                                    else if (a != b || b != c)
                                    {
                                        Console.WriteLine(""Different"");
                                    }
                                }
                            }
                        }
                    }";

        await VerifyAnalyzerAsync<ComplexityAnalyzer>(test, "CQA001");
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