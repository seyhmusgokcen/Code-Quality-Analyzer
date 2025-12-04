using System;
using System.Collections.Generic;
using System.Linq;

namespace Analyzer.Embeddings.Search;

public class HnswIndex
{
    private readonly int _dimension;
    private readonly int _maxConnections;
    private readonly int _efConstruction;
    private readonly List<HnswNode> _nodes;
    private readonly Random _random;

    public HnswIndex(int dimension, int maxConnections = 16, int efConstruction = 200)
    {
        _dimension = dimension;
        _maxConnections = maxConnections;
        _efConstruction = efConstruction;
        _nodes = new List<HnswNode>();
        _random = new Random(42);
    }

    public void AddVector(float[] vector, string id, Dictionary<string, object> metadata)
    {
        var node = new HnswNode
        {
            Id = id,
            Vector = vector,
            Metadata = metadata,
            Connections = new List<int>()
        };

        var nodeIndex = _nodes.Count;
        _nodes.Add(node);

        if (_nodes.Count == 1)
            return;

        // Find nearest neighbors and create connections
        var nearestNeighbors = FindNearestNeighbors(vector, _efConstruction);

        foreach (var (neighborIndex, _) in nearestNeighbors.Take(_maxConnections))
        {
            node.Connections.Add(neighborIndex);

            if (_nodes[neighborIndex].Connections.Count < _maxConnections)
            {
                _nodes[neighborIndex].Connections.Add(nodeIndex);
            }
        }
    }

    public List<(string id, double similarity, Dictionary<string, object> metadata)> Search(float[] query, int k)
    {
        if (_nodes.Count == 0)
            return new List<(string, double, Dictionary<string, object>)>();

        var nearestNeighbors = FindNearestNeighbors(query, Math.Max(k, _efConstruction));

        return [.. nearestNeighbors.Take(k).Select(n => (_nodes[n.index].Id, n.similarity, _nodes[n.index].Metadata))];
    }

    private List<(int index, double similarity)> FindNearestNeighbors(float[] query, int count)
    {
        var candidates = new List<(int index, double similarity)>();

        for (int i = 0; i < _nodes.Count; i++)
        {
            var similarity = ComputeCosineSimilarity(query, _nodes[i].Vector);
            candidates.Add((i, similarity));
        }

        return [.. candidates.OrderByDescending(c => c.similarity).Take(count)];
    }

    private double ComputeCosineSimilarity(float[] vector1, float[] vector2)
    {
        double dotProduct = 0;
        double magnitude1 = 0;
        double magnitude2 = 0;

        for (int i = 0; i < vector1.Length; i++)
        {
            dotProduct += vector1[i] * vector2[i];
            magnitude1 += vector1[i] * vector1[i];
            magnitude2 += vector2[i] * vector2[i];
        }

        magnitude1 = Math.Sqrt(magnitude1);
        magnitude2 = Math.Sqrt(magnitude2);

        if (magnitude1 == 0 || magnitude2 == 0)
            return 0;

        return dotProduct / (magnitude1 * magnitude2);
    }

    private class HnswNode
    {
        public required string Id { get; init; }
        public required float[] Vector { get; init; }
        public required Dictionary<string, object> Metadata { get; init; }
        public required List<int> Connections { get; init; }
    }
}