using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Analyzer.Embeddings.Chunking;

public class CodeChunker
{
    private const int MaxChunkSize = 500;

    public List<CodeChunk> ChunkByMethod(string code, SyntaxTree syntaxTree)
    {
        var chunks = new List<CodeChunk>();
        var root = syntaxTree.GetRoot();

        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>();

        foreach (var method in methods)
        {
            var methodCode = method.ToString();
            var lineSpan = method.GetLocation().GetLineSpan();

            chunks.Add(new CodeChunk
            {
                Code = methodCode,
                ChunkType = ChunkType.Method,
                StartLine = lineSpan.StartLinePosition.Line,
                EndLine = lineSpan.EndLinePosition.Line,
                Identifier = method.Identifier.Text,
                FilePath = syntaxTree.FilePath
            });
        }

        return chunks;
    }

    public List<CodeChunk> ChunkByClass(string code, SyntaxTree syntaxTree)
    {
        var chunks = new List<CodeChunk>();
        var root = syntaxTree.GetRoot();

        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();

        foreach (var classDecl in classes)
        {
            var classCode = classDecl.ToString();

            if (classCode.Length > MaxChunkSize)
            {
                // Split large classes into smaller chunks
                var subChunks = ChunkByMethod(classCode, CSharpSyntaxTree.ParseText(classCode));
                chunks.AddRange(subChunks);
            }
            else
            {
                var lineSpan = classDecl.GetLocation().GetLineSpan();

                chunks.Add(new CodeChunk
                {
                    Code = classCode,
                    ChunkType = ChunkType.Class,
                    StartLine = lineSpan.StartLinePosition.Line,
                    EndLine = lineSpan.EndLinePosition.Line,
                    Identifier = classDecl.Identifier.Text,
                    FilePath = syntaxTree.FilePath
                });
            }
        }

        return chunks;
    }

    public List<CodeChunk> ChunkSemanticBlocks(string code, SyntaxTree syntaxTree)
    {
        var chunks = new List<CodeChunk>();
        var root = syntaxTree.GetRoot();

        // Chunk by semantic blocks: classes, methods, properties
        var semanticNodes = root.DescendantNodes().Where(n => n is ClassDeclarationSyntax || n is MethodDeclarationSyntax || n is PropertyDeclarationSyntax || n is ConstructorDeclarationSyntax);

        foreach (var node in semanticNodes)
        {
            var nodeCode = node.ToString();
            if (nodeCode.Length > MaxChunkSize * 2)
                continue; // Skip very large nodes

            var lineSpan = node.GetLocation().GetLineSpan();
            var chunkType = node switch
            {
                ClassDeclarationSyntax => ChunkType.Class,
                MethodDeclarationSyntax => ChunkType.Method,
                PropertyDeclarationSyntax => ChunkType.Property,
                ConstructorDeclarationSyntax => ChunkType.Constructor,
                _ => ChunkType.Other
            };

            chunks.Add(new CodeChunk
            {
                Code = nodeCode,
                ChunkType = chunkType,
                StartLine = lineSpan.StartLinePosition.Line,
                EndLine = lineSpan.EndLinePosition.Line,
                Identifier = GetNodeIdentifier(node),
                FilePath = syntaxTree.FilePath
            });
        }

        return chunks;
    }

    private string GetNodeIdentifier(SyntaxNode node)
    {
        return node switch
        {
            ClassDeclarationSyntax classDecl => classDecl.Identifier.Text,
            MethodDeclarationSyntax methodDecl => methodDecl.Identifier.Text,
            PropertyDeclarationSyntax propDecl => propDecl.Identifier.Text,
            ConstructorDeclarationSyntax ctorDecl => ctorDecl.Identifier.Text,
            _ => "unknown"
        };
    }
}