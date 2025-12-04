using Xunit;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Analyzer.Embeddings.Chunking;

namespace Analyzer.Tests.Embeddings;

public class CodeChunkerTests
{
    [Fact]
    public void ChunkByMethod_ExtractsAllMethods()
    {
        var code = @"
                    public class TestClass
                    {
                        public void Method1() { }
                        public void Method2() { }
                        private void Method3() { }
                    }";

        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var chunker = new CodeChunker();

        var chunks = chunker.ChunkByMethod(code, syntaxTree);

        chunks.Should().HaveCount(3);
        chunks.Should().AllSatisfy(c => c.ChunkType.Should().Be(ChunkType.Method));
    }

    [Fact]
    public void ChunkByClass_ExtractsClasses()
    {
        var code = @"
                    public class TestClass1
                    {
                        public void Method() { }
                    }

                    public class TestClass2
                    {
                        public void Method() { }
                    }";

        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var chunker = new CodeChunker();

        var chunks = chunker.ChunkByClass(code, syntaxTree);

        chunks.Should().HaveCountGreaterThan(0);
        chunks.Should().Contain(c => c.Identifier == "TestClass1");
        chunks.Should().Contain(c => c.Identifier == "TestClass2");
    }

    [Fact]
    public void ChunkSemanticBlocks_ExtractsMultipleTypes()
    {
        var code = @"
                    public class TestClass
                    {
                        public int Property { get; set; }
    
                        public TestClass() { }
    
                        public void Method() { }
                    }";

        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var chunker = new CodeChunker();

        var chunks = chunker.ChunkSemanticBlocks(code, syntaxTree);

        chunks.Should().Contain(c => c.ChunkType == ChunkType.Class);
        chunks.Should().Contain(c => c.ChunkType == ChunkType.Property);
        chunks.Should().Contain(c => c.ChunkType == ChunkType.Constructor);
        chunks.Should().Contain(c => c.ChunkType == ChunkType.Method);
    }
}