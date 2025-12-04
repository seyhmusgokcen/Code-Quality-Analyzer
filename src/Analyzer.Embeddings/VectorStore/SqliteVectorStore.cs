using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Analyzer.Core.Interfaces;
using Analyzer.Core.Models;
using Microsoft.Data.Sqlite;

namespace Analyzer.Embeddings.VectorStore;

public class SqliteVectorStore : IEmbeddingStore, IDisposable
{
    private readonly string _connectionString;
    private readonly CodeEmbeddingGenerator _embeddingGenerator;
    private SqliteConnection? _connection;

    public SqliteVectorStore(string databasePath)
    {
        _connectionString = $"Data Source={databasePath}";
        _embeddingGenerator = new CodeEmbeddingGenerator();
    }

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection(_connectionString);
        await _connection.OpenAsync();

        await using var command = _connection.CreateCommand();
        command.CommandText = @"
                                CREATE TABLE IF NOT EXISTS code_embeddings (
                                    code_id TEXT PRIMARY KEY,
                                    embedding BLOB NOT NULL,
                                    code TEXT,
                                    metadata TEXT,
                                    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
                                );
                                CREATE INDEX IF NOT EXISTS idx_created_at ON code_embeddings(created_at);
                            ";
        await command.ExecuteNonQueryAsync();
    }

    public async Task IndexCodeAsync(string code, string codeId, Dictionary<string, object> metadata, CancellationToken cancellationToken = default)
    {
        if (_connection == null)
            await InitializeAsync();

        var embedding = _embeddingGenerator.GenerateEmbedding(code);
        var embeddingBytes = SerializeEmbedding(embedding);
        var metadataJson = JsonSerializer.Serialize(metadata);

        await using var command = _connection!.CreateCommand();
        command.CommandText = @"
                                  INSERT OR REPLACE INTO code_embeddings (code_id, embedding, code, metadata)
                                  VALUES (@codeId, @embedding, @code, @metadata)
                               ";

        command.Parameters.AddWithValue("@codeId", codeId);
        command.Parameters.AddWithValue("@embedding", embeddingBytes);
        command.Parameters.AddWithValue("@code", code);
        command.Parameters.AddWithValue("@metadata", metadataJson);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<SimilarCodeResult>> SearchSimilarAsync(string queryCode, int topK = 10, CancellationToken cancellationToken = default)
    {
        if (_connection == null)
            await InitializeAsync();

        var queryEmbedding = _embeddingGenerator.GenerateEmbedding(queryCode);
        var results = new List<SimilarCodeResult>();

        // Retrieve all embeddings and compute similarities in memory
        await using var command = _connection!.CreateCommand();
        command.CommandText = "SELECT code_id, embedding, code, metadata FROM code_embeddings";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var candidates = new List<(string codeId, float[] embedding, string code, string metadata, double similarity)>();

        while (await reader.ReadAsync(cancellationToken))
        {
            var codeId = reader.GetString(0);
            var embeddingBytes = (byte[])reader[1];
            var code = reader.IsDBNull(2) ? "" : reader.GetString(2);
            var metadataJson = reader.IsDBNull(3) ? "{}" : reader.GetString(3);

            var embedding = DeserializeEmbedding(embeddingBytes);
            var similarity = ComputeCosineSimilarity(queryEmbedding, embedding);

            candidates.Add((codeId, embedding, code, metadataJson, similarity));
        }

        // Sort by similarity and take top K
        var topResults = candidates.OrderByDescending(c => c.similarity)
                                   .Take(topK);

        foreach (var result in topResults)
        {
            var metadata = JsonSerializer.Deserialize<Dictionary<string, object>>(result.metadata)
                ?? new Dictionary<string, object>();

            results.Add(new SimilarCodeResult
            {
                CodeId = result.codeId,
                SimilarityScore = result.similarity,
                Metadata = metadata,
                Code = result.code
            });
        }

        return results;
    }

    public async Task<bool> ExistsAsync(string codeId, CancellationToken cancellationToken = default)
    {
        if (_connection == null)
            await InitializeAsync();

        await using var command = _connection!.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM code_embeddings WHERE code_id = @codeId";
        command.Parameters.AddWithValue("@codeId", codeId);

        var count = (long)(await command.ExecuteScalarAsync(cancellationToken) ?? 0L);
        return count > 0;
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        if (_connection == null)
            await InitializeAsync();

        await using var command = _connection!.CreateCommand();
        command.CommandText = "DELETE FROM code_embeddings";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private byte[] SerializeEmbedding(float[] embedding)
    {
        var bytes = new byte[embedding.Length * sizeof(float)];
        Buffer.BlockCopy(embedding, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private float[] DeserializeEmbedding(byte[] bytes)
    {
        var embedding = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, embedding, 0, bytes.Length);
        return embedding;
    }

    private double ComputeCosineSimilarity(float[] vector1, float[] vector2)
    {
        if (vector1.Length != vector2.Length)
            throw new ArgumentException("Vectors must have the same dimension");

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

    public void Dispose()
    {
        _connection?.Dispose();
    }
}