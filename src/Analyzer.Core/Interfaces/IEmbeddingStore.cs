namespace Analyzer.Core.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Models;

public interface IEmbeddingStore
{
    Task IndexCodeAsync(string code, string codeId, Dictionary<string, object> metadata, CancellationToken cancellationToken = default);
    Task<List<SimilarCodeResult>> SearchSimilarAsync(string queryCode, int topK = 10, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string codeId, CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}