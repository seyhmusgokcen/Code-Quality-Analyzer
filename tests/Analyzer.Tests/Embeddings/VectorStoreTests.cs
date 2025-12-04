using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Analyzer.Embeddings.VectorStore;
using FluentAssertions;
using Xunit;

namespace Analyzer.Tests.Embeddings;

public class VectorStoreTests
{
    [Fact]
    public async Task IndexAndSearch_FindsSimilarCode()
    {
        var dbPath = Path.GetTempFileName();

        try
        {
            using var store = new SqliteVectorStore(dbPath);
            await store.InitializeAsync();

            var code1 = @"
                        public void ProcessData(List<int> items)
                        {
                            foreach (var item in items)
                            {
                                Console.WriteLine(item);
                            }
                        }";

            var code2 = @"
                        public void ProcessData(List<int> values)
                        {
                            foreach (var val in values)
                            {
                                Console.WriteLine(val);
                            }
                        }";

            var code3 = @"
                        public async Task FetchData()
                        {
                            await Task.Delay(100);
                        }";

            await store.IndexCodeAsync(code1, "code1", new Dictionary<string, object> { ["type"] = "loop" });
            await store.IndexCodeAsync(code2, "code2", new Dictionary<string, object> { ["type"] = "loop" });
            await store.IndexCodeAsync(code3, "code3", new Dictionary<string, object> { ["type"] = "async" });

            var results = await store.SearchSimilarAsync(code1, 2);

            results.Should().NotBeEmpty();
            results.Should().HaveCount(2);
            results[0].CodeId.Should().Be("code1"); // Most similar to itself
            results[1].CodeId.Should().Be("code2"); // More similar than code3
        }
        finally
        {
            File.Delete(dbPath);
        }
    }

    [Fact]
    public async Task ExistsAsync_ChecksCorrectly()
    {
        var dbPath = Path.GetTempFileName();

        try
        {
            using var store = new SqliteVectorStore(dbPath);
            await store.InitializeAsync();

            var code = "public void Test() { }";

            var existsBefore = await store.ExistsAsync("test-id");
            existsBefore.Should().BeFalse();

            await store.IndexCodeAsync(code, "test-id", new Dictionary<string, object>());

            var existsAfter = await store.ExistsAsync("test-id");
            existsAfter.Should().BeTrue();
        }
        finally
        {
            File.Delete(dbPath);
        }
    }

    [Fact]
    public async Task ClearAsync_RemovesAllData()
    {
        var dbPath = Path.GetTempFileName();

        try
        {
            using var store = new SqliteVectorStore(dbPath);
            await store.InitializeAsync();

            await store.IndexCodeAsync("code1", "id1", new Dictionary<string, object>());
            await store.IndexCodeAsync("code2", "id2", new Dictionary<string, object>());

            var resultsBefore = await store.SearchSimilarAsync("code", 10);
            resultsBefore.Should().NotBeEmpty();

            await store.ClearAsync();

            var resultsAfter = await store.SearchSimilarAsync("code", 10);
            resultsAfter.Should().BeEmpty();
        }
        finally
        {
            File.Delete(dbPath);
        }
    }
}