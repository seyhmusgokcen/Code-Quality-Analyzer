using System.Threading.Tasks;
using Analyzer.Roslyn.Security;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Analyzer.Tests.Roslyn;

public class WeakCryptographyAnalyzerTests
{
    [Fact]
    public async Task MD5Usage_ReportsVulnerability()
    {
        var test = @"
                    using System.Security.Cryptography;

                    class TestClass
                    {
                        public void Hash()
                        {
                            var md5 = new MD5CryptoServiceProvider();
                        }
                    }";

        await VerifyAnalyzerAsync<WeakCryptographyAnalyzer>(test, "CQA202");
    }

    [Fact]
    public async Task SHA1Usage_ReportsVulnerability()
    {
        var test = @"
                    using System.Security.Cryptography;

                    class TestClass
                    {
                        public void Hash()
                        {
                            var sha1 = SHA1.Create();
                        }
                    }";

        await VerifyAnalyzerAsync<WeakCryptographyAnalyzer>(test, "CQA202");
    }

    [Fact]
    public async Task StrongCryptography_NoDiagnostic()
    {
        var test = @"
                    using System.Security.Cryptography;

                    class TestClass
                    {
                        public void Hash()
                        {
                            var sha256 = SHA256.Create();
                        }
                    }";

        await VerifyAnalyzerAsync<WeakCryptographyAnalyzer>(test);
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