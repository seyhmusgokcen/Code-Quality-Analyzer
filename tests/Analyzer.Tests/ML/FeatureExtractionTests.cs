using System;
using Analyzer.ML.FeatureExtraction;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Analyzer.Tests.ML;

public class FeatureExtractionTests
{
    [Fact]
    public void ExtractFeatures_ComplexMethod_ReturnsHighComplexity()
    {
        var code = @"
                    public class TestClass
                    {
                        public void ComplexMethod(int value)
                        {
                            if (value > 0)
                            {
                                for (int i = 0; i < value; i++)
                                {
                                    if (i % 2 == 0)
                                        Console.WriteLine(i);
                                    else if (i % 3 == 0)
                                        Console.WriteLine(i * 2);
                                }
                            }
                        }
                    }";

        var (features, _) = ExtractFeaturesFromCode(code);

        features.CyclomaticComplexity.Should().BeGreaterThan(5);
        features.HasLoop.Should().BeTrue();
        features.NumberOfBranches.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ExtractFeatures_AsyncMethod_DetectsAsync()
    {
        var code = @"
                    using System.Threading.Tasks;

                    public class TestClass
                    {
                        public async Task AsyncMethod()
                        {
                            await Task.Delay(100);
                            await Task.CompletedTask;
                        }
                    }";

        var (features, _) = ExtractFeaturesFromCode(code);

        features.HasAsyncMethod.Should().BeTrue();
        features.NumberOfAsyncCalls.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ExtractFeatures_MethodWithMagicNumbers_DetectsMagicNumbers()
    {
        var code = @"
                    public class TestClass
                    {
                        public void MethodWithMagicNumbers()
                        {
                            int timeout = 5000;
                            int maxRetries = 3;
                            int bufferSize = 4096;
                        }
                    }";

        var (features, _) = ExtractFeaturesFromCode(code);

        features.HasMagicNumbers.Should().BeTrue();
    }

    [Fact]
    public void ExtractFeatures_MethodWithLINQ_DetectsLinq()
    {
        var code = @"
                    using System.Linq;
                    using System.Collections.Generic;

                    public class TestClass
                    {
                        public void MethodWithLinq()
                        {
                            var list = new List<int> { 1, 2, 3 };
                            var result = list.Where(x => x > 1).Select(x => x * 2).ToList();
                        }
                    }";

        var (features, _) = ExtractFeaturesFromCode(code);

        features.HasLinqUsage.Should().BeTrue();
    }

    [Fact]
    public void ExtractFeatures_MethodWithTryCatch_DetectsTryCatch()
    {
        var code = @"
                    using System;

                    public class TestClass
                    {
                        public void MethodWithException()
                        {
                            try
                            {
                                throw new Exception();
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine(ex.Message);
                            }
                        }
                    }";

        var (features, _) = ExtractFeaturesFromCode(code);

        features.HasTryCatch.Should().BeTrue();
    }

    [Fact]
    public void ExtractFeatures_MethodWithManyParameters_CountsCorrectly()
    {
        var code = @"
                    public class TestClass
                    {
                        public void MethodWithParams(int a, int b, int c, int d, int e, int f)
                        {
                        }
                    }";

        var (features, _) = ExtractFeaturesFromCode(code);

        features.NumberOfParameters.Should().Be(6);
    }

    [Fact]
    public void ExtractFeatures_NestedCode_CalculatesDepth()
    {
        var code = @"
                    public class TestClass
                    {
                        public void NestedMethod()
                        {
                            if (true)
                            {
                                if (true)
                                {
                                    if (true)
                                    {
                                        if (true)
                                        {
                                            Console.WriteLine(""Deep"");
                                        }
                                    }
                                }
                            }
                        }
                    }";

        var (features, _) = ExtractFeaturesFromCode(code);

        features.NestingDepth.Should().BeGreaterThanOrEqualTo(4);
    }

    private (Core.Models.CodeFeatures, SemanticModel) ExtractFeaturesFromCode(string code)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create("test")
            .AddReferences(MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddReferences(MetadataReference.CreateFromFile(typeof(System.Threading.Tasks.Task).Assembly.Location))
            .AddReferences(MetadataReference.CreateFromFile(typeof(System.Linq.Enumerable).Assembly.Location))
            .AddReferences(MetadataReference.CreateFromFile(typeof(Console).Assembly.Location))
            .AddSyntaxTrees(syntaxTree);

        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var extractor = new AstFeatureExtractor();
        var root = syntaxTree.GetRoot();
        var features = extractor.ExtractFeatures(root, semanticModel);

        return (features, semanticModel);
    }
}