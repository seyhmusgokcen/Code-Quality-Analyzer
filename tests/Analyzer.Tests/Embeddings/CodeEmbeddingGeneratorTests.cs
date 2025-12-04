using System;
using System.Linq;
using Analyzer.Embeddings;
using FluentAssertions;
using Xunit;

namespace Analyzer.Tests.Embeddings;

public class CodeEmbeddingGeneratorTests
{
    [Fact]
    public void GenerateEmbedding_ProducesDeterministicOutput()
    {
        var generator = new CodeEmbeddingGenerator(384);
        var code = "public void TestMethod() { }";

        var embedding1 = generator.GenerateEmbedding(code);
        var embedding2 = generator.GenerateEmbedding(code);

        embedding1.Should().BeEquivalentTo(embedding2);
    }

    [Fact]
    public void GenerateEmbedding_ProducesCorrectDimension()
    {
        var dimension = 384;
        var generator = new CodeEmbeddingGenerator(dimension);
        var code = "public void TestMethod() { }";

        var embedding = generator.GenerateEmbedding(code);

        embedding.Length.Should().Be(dimension);
    }

    [Fact]
    public void GenerateEmbedding_ProducesNormalizedVector()
    {
        var generator = new CodeEmbeddingGenerator(384);
        var code = "public void TestMethod() { }";

        var embedding = generator.GenerateEmbedding(code);

        var magnitude = Math.Sqrt(embedding.Sum(x => x * x));
        magnitude.Should().BeApproximately(1.0, 0.01);
    }

    [Fact]
    public void GenerateEmbedding_SimilarCode_ProducesSimilarEmbeddings()
    {
        var generator = new CodeEmbeddingGenerator(384);

        var code1 = "public void Process() { for (int i = 0; i < 10; i++) { } }";
        var code2 = "public void Process() { for (int j = 0; j < 10; j++) { } }";
        var code3 = "public async Task FetchAsync() { await Task.Delay(100); }";

        var emb1 = generator.GenerateEmbedding(code1);
        var emb2 = generator.GenerateEmbedding(code2);
        var emb3 = generator.GenerateEmbedding(code3);

        var similarity12 = CosineSimilarity(emb1, emb2);
        var similarity13 = CosineSimilarity(emb1, emb3);

        similarity12.Should().BeGreaterThan(similarity13);
    }

    private double CosineSimilarity(float[] v1, float[] v2)
    {
        double dot = 0, mag1 = 0, mag2 = 0;
        for (int i = 0; i < v1.Length; i++)
        {
            dot += v1[i] * v2[i];
            mag1 += v1[i] * v1[i];
            mag2 += v2[i] * v2[i];
        }
        return dot / (Math.Sqrt(mag1) * Math.Sqrt(mag2));
    }
}