using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Analyzer.Embeddings;

public class CodeEmbeddingGenerator
{
    private readonly int _embeddingDimension;
    private readonly Random _random;

    public CodeEmbeddingGenerator(int embeddingDimension = 384)
    {
        _embeddingDimension = embeddingDimension;
        _random = new Random(42);
    }

    public float[] GenerateEmbedding(string code)
    {
        // Simplified embedding generation using deterministic hash-based approach
        // In production, this would use a transformer model like CodeBERT

        var embedding = new float[_embeddingDimension];
        var hash = ComputeHash(code);

        // Use hash to seed embedding generation
        var localRandom = new Random(BitConverter.ToInt32(hash, 0));

        // Generate embedding with semantic-aware features
        var tokens = TokenizeCode(code);
        var syntaxFeatures = ExtractSyntaxFeatures(code);
        var semanticFeatures = ExtractSemanticFeatures(code);

        for (int i = 0; i < _embeddingDimension; i++)
        {
            float value = 0;

            // Token-based component
            if (i < tokens.Count)
            {
                value += HashToken(tokens[i]) * 0.4f;
            }

            // Syntax features component
            int syntaxIndex = i % syntaxFeatures.Length;
            value += syntaxFeatures[syntaxIndex] * 0.3f;

            // Semantic features component
            int semanticIndex = i % semanticFeatures.Length;
            value += semanticFeatures[semanticIndex] * 0.2f;

            // Random component for diversity
            value += (float)(localRandom.NextDouble() - 0.5) * 0.1f;

            embedding[i] = value;
        }

        // Normalize embedding
        return NormalizeVector(embedding);
    }

    private byte[] ComputeHash(string input)
    {
        using var sha256 = SHA256.Create();
        return sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
    }

    private List<string> TokenizeCode(string code)
    {
        var tokens = new List<string>();
        var words = code.Split(new[] { ' ', '\n', '\r', '\t', '{', '}', '(', ')', ';', ',', '.' },
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var word in words)
        {
            if (!string.IsNullOrWhiteSpace(word))
            {
                tokens.Add(word.ToLowerInvariant());
            }
        }

        return tokens;
    }

    private float[] ExtractSyntaxFeatures(string code)
    {
        var features = new float[20];

        features[0] = code.Count(c => c == '{');  // Block count
        features[1] = code.Count(c => c == '(');  // Parenthesis count
        features[2] = code.Count(c => c == ';');  // Statement count
        features[3] = code.Split('\n').Length;    // Line count
        features[4] = code.Contains("if") ? 1 : 0;
        features[5] = code.Contains("for") ? 1 : 0;
        features[6] = code.Contains("while") ? 1 : 0;
        features[7] = code.Contains("try") ? 1 : 0;
        features[8] = code.Contains("async") ? 1 : 0;
        features[9] = code.Contains("await") ? 1 : 0;
        features[10] = code.Contains("class") ? 1 : 0;
        features[11] = code.Contains("interface") ? 1 : 0;
        features[12] = code.Contains("public") ? 1 : 0;
        features[13] = code.Contains("private") ? 1 : 0;
        features[14] = code.Contains("static") ? 1 : 0;
        features[15] = code.Contains("void") ? 1 : 0;
        features[16] = code.Contains("return") ? 1 : 0;
        features[17] = code.Contains("new") ? 1 : 0;
        features[18] = code.Contains("null") ? 1 : 0;
        features[19] = code.Length / 100.0f;  // Normalized length

        return NormalizeVector(features);
    }

    private float[] ExtractSemanticFeatures(string code)
    {
        var features = new float[15];

        features[0] = code.Contains("List") || code.Contains("Array") ? 1 : 0;
        features[1] = code.Contains("Dictionary") || code.Contains("Map") ? 1 : 0;
        features[2] = code.Contains("Task") || code.Contains("async") ? 1 : 0;
        features[3] = code.Contains("Exception") || code.Contains("throw") ? 1 : 0;
        features[4] = code.Contains("Repository") || code.Contains("Service") ? 1 : 0;
        features[5] = code.Contains("Controller") || code.Contains("Handler") ? 1 : 0;
        features[6] = code.Contains("Model") || code.Contains("Entity") ? 1 : 0;
        features[7] = code.Contains("Interface") || code.Contains("Abstract") ? 1 : 0;
        features[8] = code.Contains("Factory") || code.Contains("Builder") ? 1 : 0;
        features[9] = code.Contains("string") || code.Contains("String") ? 1 : 0;
        features[10] = code.Contains("int") || code.Contains("double") ? 1 : 0;
        features[11] = code.Contains("bool") || code.Contains("Boolean") ? 1 : 0;
        features[12] = code.Contains("linq") || code.Contains("Select") ? 1 : 0;
        features[13] = code.Contains("lock") || code.Contains("Monitor") ? 1 : 0;
        features[14] = code.Contains("test") || code.Contains("Test") ? 1 : 0;

        return NormalizeVector(features);
    }

    private float HashToken(string token)
    {
        int hash = 0;
        foreach (char c in token)
        {
            hash = hash * 31 + c;
        }
        return (hash % 1000) / 1000.0f;
    }

    private float[] NormalizeVector(float[] vector)
    {
        float magnitude = 0;
        foreach (var value in vector)
        {
            magnitude += value * value;
        }
        magnitude = (float)Math.Sqrt(magnitude);

        if (magnitude > 0)
        {
            for (int i = 0; i < vector.Length; i++)
            {
                vector[i] /= magnitude;
            }
        }

        return vector;
    }
}