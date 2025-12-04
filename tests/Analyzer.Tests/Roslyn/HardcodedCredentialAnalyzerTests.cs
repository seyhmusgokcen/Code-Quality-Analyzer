using System.Threading.Tasks;
using Analyzer.Roslyn.Security;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class HardcodedCredentialAnalyzerTests
{
    [Fact]
    public async Task HardcodedPassword_ReportsVulnerability()
    {
        var test = @"
                    class TestClass
                    {
                        private string password = ""MySecretPassword123"";
                    }";

        await VerifyAnalyzerAsync<HardcodedCredentialAnalyzer>(test, "CQA203");
    }

    [Fact]
    public async Task HardcodedApiKey_ReportsVulnerability()
    {
        var test = @"
                    class TestClass
                    {
                        public void Configure()
                        {
                            string apiKey = ""sk-1234567890abcdef"";
                        }
                    }";

        await VerifyAnalyzerAsync<HardcodedCredentialAnalyzer>(test, "CQA203");
    }

    [Fact]
    public async Task EmptyCredential_NoDiagnostic()
    {
        var test = @"
                    class TestClass
                    {
                        private string password = """";
                    }";

        await VerifyAnalyzerAsync<HardcodedCredentialAnalyzer>(test);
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