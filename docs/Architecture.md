# Architecture Overview

This document provides a comprehensive overview of the AI-Powered Code Quality Analyzer's architecture, design patterns, and technical decisions.

## Table of Contents

- [High-Level Architecture](#high-level-architecture)
- [Component Design](#component-design)
- [Data Flow](#data-flow)
- [Design Patterns](#design-patterns)
- [Technology Stack](#technology-stack)
- [Scalability & Performance](#scalability--performance)

## High-Level Architecture

### System Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                         USER INTERFACE                          │
│  ┌────────────┐  ┌──────────────┐  ┌─────────────────────────┐  │
│  │    CLI     │  │  VS Plugin   │  │   API Server (Future)   │  │
│  └──────┬─────┘  └───────┬──────┘  └────────────┬────────────┘  │
└─────────┼────────────────┼──────────────────────┼───────────────┘
          │                │                      │
          └────────────────┼──────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────────┐
│                    ORCHESTRATION LAYER                          │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │              Analyzer.Orchestrator                       │   │
│  │  • Workflow coordination                                 │   │
│  │  • Component lifecycle management                        │   │
│  │  • Result aggregation                                    │   │
│  └──────────────────────────────────────────────────────────┘   │
└────────────┬────────────┬───────────┬──────────┬────────────────┘
             │            │           │          │
        ┌────▼────┐  ┌────▼────┐  ┌───▼───┐  ┌───▼────┐
        │ Roslyn  │  │   ML    │  │Embed. │  │  LLM   │
        │Analyzers│  │Pipeline │  │Store  │  │ Engine │
        └────┬────┘  └────┬────┘  └───┬───┘  └───┬────┘
             │            │           │          │
             └────────────┴────┬──────┴──────────┘
                               │
                   ┌───────────▼───────────┐
                   │      CORE DOMAIN      │
                   │    • Models           │
                   │    • Interfaces       │
                   │    • Extensions       │
                   └───────────────────────┘
```

### Layer Responsibilities

| Layer | Responsibility | Technology |
|-------|---------------|------------|
| **Presentation** | User interaction, CLI commands | .NET CLI, Console |
| **Orchestration** | Workflow coordination, aggregation | C# async/await |
| **Analysis** | Static code analysis | Roslyn APIs |
| **ML** | Predictions, feature extraction | ML.NET, ONNX |
| **Embeddings** | Vector similarity search | SQLite, HNSW |
| **LLM** | AI-powered suggestions | HTTP, OpenAI/Azure/Ollama |
| **Core** | Domain models, contracts | C# records, interfaces |

## Component Design

### 1. Analyzer.Core

**Purpose**: Domain models and shared contracts

**Key Components**:
```csharp
// Domain Models
AnalysisIssue         // Represents a detected issue
AnalysisContext       // Analysis configuration
AnalysisResult        // Aggregated results
CodeFeatures          // ML feature vector

// Interfaces
ICodeAnalyzer         // Analyzer contract
IMlPredictor          // ML predictor contract
IEmbeddingStore       // Vector store contract
ILlmSuggestionEngine  // LLM engine contract
```

**Design Principles**:
- **Dependency Inversion**: High-level modules depend on abstractions
- **Single Responsibility**: Each model has one clear purpose
- **Immutability**: Records with init-only properties where possible

### 2. Analyzer.Roslyn

**Purpose**: Static code analysis using Roslyn compiler APIs

**Architecture**:
```
Analyzer.Roslyn/
├── Maintainability/
│   ├── ComplexityAnalyzer.cs
│   ├── LongMethodAnalyzer.cs
│   ├── ParameterCountAnalyzer.cs
│   ├── CouplingAnalyzer.cs
│   └── ...
├── Performance/
│   ├── BoxingAnalyzer.cs
│   ├── StringConcatenationAnalyzer.cs
│   ├── LinqPerformanceAnalyzer.cs
│   └── ...
├── Security/
│   ├── SqlInjectionAnalyzer.cs
│   ├── WeakCryptographyAnalyzer.cs
│   └── ...
└── [Other Categories]/
```

**Analyzer Pattern**:
```csharp
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ComplexityAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics 
        => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        // Analysis logic with semantic model access
    }
}
```

**Key Features**:
- **Semantic Analysis**: Full access to type information
- **Concurrent Execution**: Thread-safe analyzer design
- **Incremental Analysis**: Efficient re-analysis on changes
- **Symbol Analysis**: Cross-file reference tracking

### 3. Analyzer.ML

**Purpose**: Machine learning predictions and feature engineering

**Architecture**:
```
Analyzer.ML/
├── FeatureExtraction/
│   ├── AstFeatureExtractor.cs     // AST-based features
│   ├── FeatureWalker.cs            // Syntax tree walker
│   └── SemanticFeatureExtractor.cs // Semantic features
├── Training/
│   ├── ModelTrainer.cs             // Model training pipeline
│   ├── TrainingData.cs             // Data contracts
│   └── DatasetBuilder.cs           // Dataset generation
└── Inference/
    ├── OnnxModelPredictor.cs       // ONNX runtime inference
    └── PredictionModels.cs         // Prediction schemas
```

**ML Pipeline**:
```
Raw Code
   ↓
[AST Parsing] → SyntaxTree
   ↓
[Feature Extraction] → 30+ Features
   ↓
[ML.NET Pipeline]
   ├─ Feature Concatenation
   ├─ Normalization (MinMax)
   ├─ Model Training (SDCA/LBFGS/FastTree)
   └─ Evaluation
   ↓
[ONNX Export] → .onnx files
   ↓
[ONNX Runtime] → Predictions
```

**Models**:

1. **Severity Prediction** (Multiclass Classification)
   - Input: 10 features (complexity, size, dependencies)
   - Output: Info, Warning, Error, Critical
   - Algorithm: SDCA Maximum Entropy

2. **Smell Type Classification** (Multiclass Classification)
   - Input: 9 features (structure metrics)
   - Output: God Class, Long Method, Complex Method, etc.
   - Algorithm: LBFGS Maximum Entropy

3. **Hot Path Risk** (Binary Classification)
   - Input: 6 features (allocations, loops, async)
   - Output: Hot Path (true/false)
   - Algorithm: FastTree

### 4. Analyzer.Embeddings

**Purpose**: Vector similarity search for code patterns

**Architecture**:
```
Analyzer.Embeddings/
├── CodeEmbeddingGenerator.cs    // 384-dim embeddings
├── VectorStore/
│   └── SqliteVectorStore.cs     // SQLite-based storage
├── Chunking/
│   └── CodeChunker.cs           // AST-aware chunking
└── Search/
    └── HnswIndex.cs             // HNSW algorithm (optional)
```

**Embedding Pipeline**:
```
Source Code
   ↓
[Tokenization] → Tokens
   ↓
[Feature Extraction]
   ├─ Syntax features (20 dims)
   ├─ Semantic features (15 dims)
   └─ Token features (349 dims)
   ↓
[Normalization] → Unit vector (384 dims)
   ↓
[Storage] → SQLite with BLOB
   ↓
[Similarity Search] → Cosine similarity
```

**Vector Store Schema**:
```sql
CREATE TABLE code_embeddings (
    code_id TEXT PRIMARY KEY,
    embedding BLOB NOT NULL,        -- Float32 array
    code TEXT,
    metadata TEXT,                  -- JSON
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_created_at ON code_embeddings(created_at);
```

**Search Algorithm**:
1. Generate query embedding
2. Retrieve all stored embeddings
3. Calculate cosine similarity for each
4. Sort by similarity score
5. Return top-K results

### 5. Analyzer.LLM

**Purpose**: AI-powered code suggestions

**Architecture**:
```
Analyzer.LLM/
├── Clients/
│   ├── OpenAIClient.cs           // OpenAI API
│   ├── AzureOpenAIClient.cs      // Azure OpenAI
│   └── OllamaClient.cs           // Local Ollama
├── Engine/
│   ├── LlmSuggestionEngine.cs    // Orchestration
│   └── LlmClientFactory.cs       // Client creation
├── Prompts/
│   └── PromptBuilder.cs          // Prompt engineering
├── Safety/
│   └── SafetyFilter.cs           // Pattern detection
├── DiffGeneration/
│   └── DiffPatchGenerator.cs     // Code diff creation
└── Resilience/
    └── RetryPolicy.cs            // Exponential backoff
```

**Request Flow**:
```
Issue + Source Code
   ↓
[Prompt Building]
   ├─ System prompt
   ├─ User prompt
   └─ PII masking
   ↓
[HTTP Client] → API Request
   ↓
[Retry Logic] (3 attempts, exponential backoff)
   ↓
[Response Parsing] → JSON
   ↓
[Code Extraction] → Markdown parsing
   ↓
[Safety Check]
   ├─ Dangerous patterns
   ├─ SQL injection risks
   └─ File operations
   ↓
[Diff Generation] → Unified diff
   ↓
LlmSuggestion
```

**Resilience Strategy**:
```csharp
// Exponential backoff with jitter
Attempt 1: Fail → Wait 1s + rand(0-100ms)
Attempt 2: Fail → Wait 2s + rand(0-200ms)
Attempt 3: Fail → Wait 4s + rand(0-400ms)
Attempt 4: Fail → Throw exception
```

### 6. Analyzer.Orchestrator

**Purpose**: Coordinate all analysis components

**Workflow**:
```csharp
public async Task<AnalysisResult> AnalyzeRepositoryAsync(
    AnalysisContext context,
    CancellationToken cancellationToken)
{
    // 1. Load workspace
    var workspace = await LoadWorkspaceAsync(context);
    
    // 2. Initialize components
    await InitializeEmbeddingStoreAsync();
    
    // 3. For each project
    foreach (var project in workspace.CurrentSolution.Projects)
    {
        var compilation = await project.GetCompilationAsync();
        
        // 4. For each file
        foreach (var syntaxTree in compilation.SyntaxTrees)
        {
            // 5. Run Roslyn analyzers
            var issues = await RunAnalyzersAsync(compilation, syntaxTree);
            
            // 6. Extract features & ML predictions
            if (mlEnabled)
                await RunMlPredictionsAsync(issues);
            
            // 7. Index in vector store
            if (embeddingsEnabled)
                await IndexCodeAsync(syntaxTree);
            
            // 8. Search similar issues
            if (embeddingsEnabled)
                await SearchSimilarIssuesAsync(issues);
        }
    }
    
    // 9. Generate LLM suggestions
    if (llmEnabled)
        await GenerateLlmSuggestionsAsync(criticalIssues);
    
    // 10. Aggregate results
    return BuildAnalysisResult(allIssues);
}
```

## Data Flow

### Analysis Pipeline

```
       ┌─────────────────┐
       │  User Request   │
       └────────┬────────┘
                ▼
       ┌─────────────────┐
       │ Load Workspace  │ ← MSBuild Locator
       │ (MSBuildWorkspace)
       └────────┬────────┘
                ▼
       ┌─────────────────┐
       │  Parse Projects │ → Compilation objects
       └────────┬────────┘
                ▼
       ┌─────────────────┐
       │  For Each File  │
       └────────┬────────┘
                ▼
    ┌───────────┴─────────────┐
    │                         │
    ▼                         ▼
┌─────────┐           ┌──────────────┐
│ Roslyn  │           │   Feature    │
│Analyzers│           │  Extraction  │
└────┬────┘           └──────┬───────┘
     │                       │
     ▼                       ▼
┌─────────────┐      ┌──────────────┐
│   Issues    │      │ ML Features  │
└────┬────────┘      └──────┬───────┘
     │                       │
     │                       ▼
     │              ┌──────────────┐
     │              │ ML Predictor │
     │              └──────┬───────┘
     │                     │
     └──────────┬──────────┘
                ▼
       ┌──────────────────┐
       │ Enriched Issues  │
       └─────────┬────────┘
                 │
    ┌────────────┼───────────┐
    │            │           │
    ▼            ▼           ▼
┌──────────┐ ┌────────┐ ┌───────────┐
│Embeddings│ │  Code  │ │ LLM       │
│ Search   │ │Indexing│ │Suggestions│
└────┬─────┘ └────┬───┘ └─────┬─────┘
     │            │           │
     └────────────┼───────────┘
                  ▼
         ┌────────────────┐
         │ Final Results  │
         └───────┬────────┘
                 │
        ┌────────┴───────┐
        │                │
        ▼                ▼
    ┌──────┐         ┌──────┐
    │ JSON │         │ HTML │
    └──────┘         └──────┘
```

## Design Patterns

### 1. Strategy Pattern

**Location**: `Analyzer.Roslyn`

Each analyzer implements the same `DiagnosticAnalyzer` interface, allowing dynamic selection and execution.

```csharp
// Strategy interface
public abstract class DiagnosticAnalyzer
{
    public abstract void Initialize(AnalysisContext context);
    public abstract ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; }
}

// Concrete strategies
public class ComplexityAnalyzer : DiagnosticAnalyzer { }
public class SecurityAnalyzer : DiagnosticAnalyzer { }
```

### 2. Factory Pattern

**Location**: `Analyzer.LLM`

```csharp
public class LlmClientFactory
{
    public static ILlmClient CreateFromEnvironment()
    {
        // Detect and create appropriate client
        if (HasOpenAIKey()) return new OpenAIClient(...);
        if (HasAzureConfig()) return new AzureOpenAIClient(...);
        return new OllamaClient(...);
    }
}
```

### 3. Repository Pattern

**Location**: `Analyzer.Embeddings`

```csharp
public interface IEmbeddingStore
{
    Task IndexCodeAsync(...);
    Task<List<SimilarCodeResult>> SearchSimilarAsync(...);
    Task<bool> ExistsAsync(...);
    Task ClearAsync();
}

public class SqliteVectorStore : IEmbeddingStore
{
    // Implementation details hidden
}
```

### 4. Adapter Pattern

**Location**: `Analyzer.LLM.Clients`

Different LLM providers have different APIs; adapters provide uniform interface.

```csharp
public interface ILlmClient
{
    Task<LlmResponse> GenerateCompletionAsync(LlmRequest request);
}

// Adapters
public class OpenAIClient : ILlmClient { /* OpenAI-specific */ }
public class AzureOpenAIClient : ILlmClient { /* Azure-specific */ }
public class OllamaClient : ILlmClient { /* Ollama-specific */ }
```

### 5. Builder Pattern

**Location**: `Analyzer.LLM.Prompts`

```csharp
public class PromptBuilder
{
    public (string system, string user) BuildSuggestionPrompt(
        AnalysisIssue issue,
        string sourceCode)
    {
        return (
            BuildSystemPrompt(),
            BuildUserPromptForIssue(issue, sourceCode)
        );
    }
}
```

### 6. Visitor Pattern

**Location**: `Analyzer.ML.FeatureExtraction`

```csharp
public class FeatureWalker : CSharpSyntaxWalker
{
    public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        // Extract method-specific features
    }
    
    public override void VisitIfStatement(IfStatementSyntax node)
    {
        // Track branching complexity
    }
}
```

## Technology Stack

### Core Technologies

| Component | Technology | Version | Purpose |
|-----------|-----------|---------|---------|
| **Language** | C# | 12.0 | Primary language |
| **Runtime** | .NET | 8.0 | Execution platform |
| **Compiler API** | Roslyn | 4.8.0 | Code analysis |
| **ML Framework** | ML.NET | 3.0.1 | Machine learning |
| **ML Runtime** | ONNX Runtime | 1.16.3 | Inference |
| **Database** | SQLite | 3.x | Vector storage |
| **Testing** | xUnit | 2.6.2 | Unit testing |
| **Assertions** | FluentAssertions | 6.12.0 | Test assertions |

### External APIs

- **OpenAI API**: GPT-4 for code suggestions
- **Azure OpenAI**: Enterprise LLM deployment
- **Ollama**: Local LLM inference

## Scalability & Performance

### Performance Characteristics

| Operation | Complexity | Notes |
|-----------|-----------|-------|
| Roslyn Analysis | O(n) | Linear with code size |
| ML Prediction | O(1) | Constant per issue |
| Embedding Generation | O(n) | Linear with code length |
| Vector Search | O(m×d) | m=stored vectors, d=dimensions |
| LLM Suggestion | O(1) | Network-bound |

### Optimization Strategies

#### 1. Concurrent Execution

```csharp
// Roslyn analyzers run in parallel
context.EnableConcurrentExecution();

// LLM requests with semaphore limiting
var semaphore = new SemaphoreSlim(maxConcurrency: 5);
```

#### 2. Caching

```csharp
// Compilation caching
var compilation = await project.GetCompilationAsync();

// Semantic model reuse
var semanticModel = compilation.GetSemanticModel(syntaxTree);
```

#### 3. Incremental Processing

```csharp
// Only analyze changed files
if (await embeddingStore.ExistsAsync(codeId))
    continue; // Skip already indexed
```

#### 4. Resource Management

```csharp
// Dispose resources properly
using var store = new SqliteVectorStore(dbPath);
using var httpClient = new HttpClient();
```

### Scalability Limits

| Resource | Limit | Mitigation |
|----------|-------|-----------|
| **Memory** | ~2GB per 100K LOC | Analyze projects separately |
| **Embeddings** | ~1M vectors (SQLite) | Use HNSW index or partitioning |
| **LLM Calls** | API rate limits | Batch processing, retry logic |
| **Concurrent Analyzers** | CPU cores | Automatic by Roslyn |

### Future Enhancements

- **Distributed Analysis**: Split across multiple machines
- **Cloud Storage**: Azure Blob / S3 for embeddings
- **Streaming Results**: Real-time progress updates
- **Caching Layer**: Redis for frequently accessed data

---

**Architecture designed for extensibility, maintainability, and performance at scale**
