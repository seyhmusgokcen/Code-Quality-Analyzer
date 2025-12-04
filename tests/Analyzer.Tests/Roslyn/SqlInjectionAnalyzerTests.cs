using System.Threading.Tasks;
using Analyzer.Roslyn.Security;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class SqlInjectionAnalyzerTests
{
    [Fact]
    public async Task SqlQuery_WithStringConcatenation_ReportsVulnerability()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void ExecuteQuery(string userId)
                        {
                            string query = ""SELECT * FROM Users WHERE Id = "" + userId;
                        }
                    }";

        await VerifyAnalyzerAsync<SqlInjectionAnalyzer>(test, "CQA201");
    }

    [Fact]
    public async Task SqlQuery_WithInterpolation_ReportsVulnerability()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void ExecuteQuery(string userId)
                        {
                            string query = $""SELECT * FROM Users WHERE Id = {userId}"";
                        }
                    }";

        await VerifyAnalyzerAsync<SqlInjectionAnalyzer>(test, "CQA201");
    }

    [Fact]
    public async Task NonSqlString_NoDiagnostic()
    {
        var test = @"
                    using System;

                    class TestClass
                    {
                        public void TestMethod(string name)
                        {
                            string message = ""Hello "" + name;
                        }
                    }";

        await VerifyAnalyzerAsync<SqlInjectionAnalyzer>(test);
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
                new DiagnosticResult(id, DiagnosticSeverity.Error));
        }

        await test.RunAsync();
    }
}