using Xunit;
using FluentAssertions;
using Analyzer.LLM.DiffGeneration;

namespace Analyzer.Tests.LLM;

public class DiffPatchGeneratorTests
{
    [Fact]
    public void GenerateDiffPatch_ShowsChanges()
    {
        var generator = new DiffPatchGenerator();
        var original = "public void OldMethod()\n{\n    Console.WriteLine(\"old\");\n}";
        var suggested = "public void NewMethod()\n{\n    Console.WriteLine(\"new\");\n}";

        var diff = generator.GenerateDiffPatch(original, suggested);

        diff.Should().Contain("---");
        diff.Should().Contain("+++");
        diff.Should().Contain("-");
        diff.Should().Contain("+");
    }

    [Fact]
    public void ExtractCodeFromSuggestion_ExtractsCSharpBlock()
    {
        var generator = new DiffPatchGenerator();
        var response = @"
                        Here's the refactored code:

                        ```csharp
                        public void ImprovedMethod()
                        {
                            Console.WriteLine(""Improved"");
                        }
                        ```

                        This is better because...";

        var code = generator.ExtractCodeFromSuggestion(response);

        code.Should().NotBeEmpty();
        code.Should().Contain("ImprovedMethod");
        code.Should().NotContain("```");
    }

    [Fact]
    public void ExtractAllCodeBlocks_ExtractsMultiple()
    {
        var generator = new DiffPatchGenerator();
        var response = @"
                        First option:
                        ```csharp
                        public void Option1() { }
                        ```

                        Second option:
                        ```csharp
                        public void Option2() { }
                        ```";

        var blocks = generator.ExtractAllCodeBlocks(response);

        blocks.Should().HaveCount(2);
        blocks[0].Should().Contain("Option1");
        blocks[1].Should().Contain("Option2");
    }
}