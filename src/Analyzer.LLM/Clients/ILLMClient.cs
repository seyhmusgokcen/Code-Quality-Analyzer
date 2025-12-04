using System.Threading;
using System.Threading.Tasks;

public interface ILLMClient
{
    Task<LLMResponse> GenerateCompletionAsync(LLMRequest request, CancellationToken cancellationToken = default);
    string ProviderName { get; }
}