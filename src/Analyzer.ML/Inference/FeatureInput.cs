namespace Analyzer.ML.Inference;

public class FeatureInput
{
    public float CyclomaticComplexity { get; set; }
    public float LinesOfCode { get; set; }
    public float NumberOfParameters { get; set; }
    public float NestingDepth { get; set; }
    public float NumberOfDependencies { get; set; }
    public float NumberOfBranches { get; set; }
    public float NumberOfReturns { get; set; }
    public float CommentDensity { get; set; }
    public float FanIn { get; set; }
    public float FanOut { get; set; }
}