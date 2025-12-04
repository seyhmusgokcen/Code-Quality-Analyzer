public class CodeChunk
{
    public required string Code { get; init; }
    public required ChunkType ChunkType { get; init; }
    public required int StartLine { get; init; }
    public required int EndLine { get; init; }
    public required string Identifier { get; init; }
    public required string FilePath { get; init; }
}