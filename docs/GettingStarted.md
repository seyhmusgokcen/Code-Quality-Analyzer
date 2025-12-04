# Getting Started with AI-Powered Code Quality Analyzer

This guide will walk you through installation, configuration, and your first analysis.

## Table of Contents

- [Prerequisites](#prerequisites)
- [Installation](#installation)
- [First Analysis](#first-analysis)
- [Understanding Results](#understanding-results)
- [Advanced Configuration](#advanced-configuration)
- [Troubleshooting](#troubleshooting)

## Prerequisites

### Required

- **.NET 8.0 SDK** or higher
  ```bash
  # Check your version
  dotnet --version
  
  # Download from: https://dotnet.microsoft.com/download
  ```

- **Git** (for cloning the repository)
  ```bash
  git --version
  ```

### Optional (for LLM Features)

- **OpenAI API Key** - For GPT-4 suggestions
- **Azure OpenAI Access** - For enterprise deployments
- **Ollama** - For local, privacy-focused LLM

## Installation

### Option 1: Clone from GitHub (Recommended)

```bash
# Clone the repository
git clone https://github.com/seyhmusgokcen/Code-Quality-Analyzer.git
cd code-quality-analyzer

# Restore NuGet packages
dotnet restore

# Build the solution
dotnet build --configuration Release

# Verify installation
dotnet test
```

### Option 2: NuGet Package (Coming Soon)

```bash
dotnet tool install --global CodeQualityAnalyzer
```

### Option 3: Build from Source

```bash
# Download source
wget https://github.com/seyhmusgokcen/Code-Quality-Analyzer/archive/main.zip
unzip main.zip
cd code-quality-analyzer-main

# Build
dotnet build --configuration Release

# Optional: Create standalone executable
dotnet publish src/Analyzer.CLI/Analyzer.CLI.csproj \
  -c Release \
  -r win-x64 \
  --self-contained \
  -o ./publish
```

## First Analysis

### Step 1: Basic Scan

Run a basic analysis without ML or LLM features:

```bash
cd code-quality-analyzer

# Analyze a project
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/your/project

# Or use the current directory
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj scan .
```

**Expected Output:**
```
Scanning repository: /path/to/your/project
ML Predictions: Disabled
Embedding Search: Disabled
LLM Suggestions: Disabled

Starting analysis...
[===================================] 100%

Analysis complete!
Total Issues: 42
├── Critical: 0
├── Error: 5
├── Warning: 23
└── Info: 14

Files Analyzed: 15
Lines of Code: 3,421
Duration: 5.23s

Results exported to: analysis-results.json
HTML report: analysis-results.html
```

### Step 2: View Results

#### JSON Output

```bash
# View in terminal
cat analysis-results.json | jq

# Open in editor
code analysis-results.json
```

#### HTML Report

```bash
# Open in default browser (Linux/Mac)
open analysis-results.html

# Windows
start analysis-results.html

# Or use a web browser
firefox analysis-results.html
```

### Step 3: Enable ML Predictions

```bash
# First, train the models (one-time setup)
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  train sample-training-data.csv ./models

# Run analysis with ML
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/project \
  --ml
```

**What ML Provides:**
- Automatic severity classification
- Code smell type prediction
- Hot path risk detection
- Confidence scores for each issue

### Step 4: Enable Vector Embeddings

```bash
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/project \
  --ml --embeddings
```

**What Embeddings Provide:**
- Similar code pattern detection
- Related issue identification
- Cross-project code similarity
- Knowledge base building

### Step 5: Enable LLM Suggestions

#### Using OpenAI

```bash
# Set API key
export OPENAI_API_KEY="sk-your-key-here"
export OPENAI_MODEL="gpt-4"

# Run analysis
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/project \
  --ml --embeddings --llm
```

#### Using Azure OpenAI

```bash
# Configure Azure
export AZURE_OPENAI_ENDPOINT="https://your-resource.openai.azure.com"
export AZURE_OPENAI_KEY="your-key"
export AZURE_OPENAI_DEPLOYMENT="gpt-4-deployment"

# Run analysis
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/project \
  --llm
```

#### Using Ollama (Local)

```bash
# Install Ollama
curl -fsSL https://ollama.ai/install.sh | sh

# Pull a model
ollama pull codellama

# Configure
export OLLAMA_MODEL="codellama"
export OLLAMA_BASE_URL="http://localhost:11434"

# Run analysis
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/project \
  --llm
```

**What LLM Provides:**
- AI-generated refactoring suggestions
- Root cause analysis
- Example code fixes
- Trade-off considerations

## Understanding Results

### Issue Structure

```json
{
  "id": "CQA001_abc123",
  "title": "Method has excessive cyclomatic complexity",
  "description": "Method 'ProcessData' has complexity of 15, exceeds threshold of 10",
  "severity": "Warning",
  "category": "Maintainability",
  "location": "Services/DataService.cs:42",
  "suggestion": "Consider extracting nested logic into helper methods",
  "llmSuggestion": "Break down this method into smaller, focused methods...",
  "similarIssuesCount": 3
}
```

### Severity Levels

| Severity | Description | Action Required |
|----------|-------------|-----------------|
| **Critical** | Security vulnerabilities, data loss risks | Fix immediately |
| **Error** | Code that will cause runtime errors | Fix before release |
| **Warning** | Code smells, potential bugs | Fix in sprint |
| **Info** | Suggestions, best practices | Consider for refactoring |

### Issue Categories

- **Maintainability**: Code complexity, duplication, size
- **Performance**: Allocations, inefficient patterns
- **Security**: Vulnerabilities, credential exposure
- **AsyncConcurrency**: Deadlock risks, async misuse
- **Architecture**: Layer violations, coupling
- **CleanCode**: Naming, magic numbers, comments
- **Testability**: Sealed classes, tight coupling

## Advanced Configuration

### Custom Analysis Options

Create a `analysis-config.json` file:

```json
{
  "enableMlPredictions": true,
  "enableEmbeddingSearch": true,
  "enableLlmSuggestions": true,
  "maxLlmCallsPerRun": 50,
  "enabledCategories": [
    "Maintainability",
    "Performance",
    "Security"
  ],
  "excludePaths": [
    "**/bin/**",
    "**/obj/**",
    "**/Migrations/**"
  ],
  "severityThresholds": {
    "complexity": 10,
    "methodLength": 50,
    "parameterCount": 5
  }
}
```

Use it:

```bash
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/project \
  --config analysis-config.json
```

### Programmatic Usage

```csharp
using Analyzer.Orchestrator;
using Analyzer.Core.Models;
using Analyzer.ML.Inference;
using Analyzer.Embeddings.VectorStore;
using Analyzer.LLM.Clients;
using Analyzer.LLM.Engine;

// Setup components
var mlPredictor = new OnnxModelPredictor();
await mlPredictor.LoadModelsAsync(
    "models/severity.onnx",
    "models/smell.onnx",
    "models/hotpath.onnx"
);

var embeddingStore = new SqliteVectorStore("embeddings.db");
await embeddingStore.InitializeAsync();

var llmClient = new OpenAIClient("sk-...", "gpt-4");
var llmEngine = new LlmSuggestionEngine(llmClient);

// Create orchestrator
var orchestrator = new AnalysisOrchestrator(
    mlPredictor,
    embeddingStore,
    llmEngine
);

// Configure analysis
var context = new AnalysisContext
{
    RepositoryPath = "/path/to/repo",
    TargetProjects = new List<string> { "MyProject.csproj" },
    Options = new AnalysisOptions
    {
        EnableMlPredictions = true,
        EnableEmbeddingSearch = true,
        EnableLlmSuggestions = true,
        MaxLlmCallsPerRun = 100
    }
};

// Run analysis
var result = await orchestrator.AnalyzeRepositoryAsync(context);

// Process results
Console.WriteLine($"Total Issues: {result.Statistics.TotalIssues}");
foreach (var issue in result.Issues.Where(i => i.Severity >= IssueSeverity.Error))
{
    Console.WriteLine($"[{issue.Severity}] {issue.Title}");
    Console.WriteLine($"  Location: {issue.Location.ToDisplayString()}");
    Console.WriteLine($"  Suggestion: {issue.Suggestion}");
}

// Export results
var jsonExporter = new JsonExporter();
await jsonExporter.ExportAsync(result, "output.json");

var htmlExporter = new HtmlExporter();
await htmlExporter.ExportAsync(result, "report.html");
```

### CI/CD Integration Examples

#### GitHub Actions

```yaml
name: Code Quality Analysis

on:
  pull_request:
    branches: [ main, develop ]
  push:
    branches: [ main ]

jobs:
  analyze:
    runs-on: ubuntu-latest
    
    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: '8.0.x'
    
    - name: Restore Analyzer
      run: |
        git clone https://github.com/seyhmusgokcen/Code-Quality-Analyzer.git analyzer
        cd analyzer
        dotnet restore
        dotnet build --configuration Release
    
    - name: Run Analysis
      env:
        OPENAI_API_KEY: ${{ secrets.OPENAI_API_KEY }}
      run: |
        cd analyzer
        dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
          scan $GITHUB_WORKSPACE \
          --ml --llm \
          --output ../analysis-results.json
    
    - name: Check Quality Gate
      run: |
        CRITICAL=$(jq '.issues | map(select(.severity == "Critical")) | length' analysis-results.json)
        if [ $CRITICAL -gt 0 ]; then
          echo "❌ Found $CRITICAL critical issues"
          exit 1
        fi
    
    - name: Upload Report
      uses: actions/upload-artifact@v3
      with:
        name: code-quality-report
        path: |
          analysis-results.json
          analysis-results.html
```

#### Azure DevOps

```yaml
trigger:
  branches:
    include:
    - main
    - develop

pool:
  vmImage: 'ubuntu-latest'

steps:
- task: UseDotNet@2
  inputs:
    version: '8.0.x'

- script: |
    git clone https://github.com/seyhmusgokcen/Code-Quality-Analyzer.git analyzer
    cd analyzer
    dotnet restore
    dotnet build --configuration Release
  displayName: 'Setup Analyzer'

- script: |
    cd analyzer
    dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
      scan $(Build.SourcesDirectory) \
      --ml --embeddings
  displayName: 'Run Code Analysis'
  env:
    OPENAI_API_KEY: $(OpenAI.ApiKey)

- task: PublishBuildArtifacts@1
  inputs:
    pathToPublish: 'analysis-results.html'
    artifactName: 'CodeQualityReport'
```

## Troubleshooting

### Common Issues

#### Issue: "MSBuild not found"

**Solution:**
```bash
# Install MSBuild
dotnet tool install -g Microsoft.Build

# Or ensure Visual Studio is installed with MSBuild
```

#### Issue: "Analyzers not detecting issues"

**Solution:**
```bash
# Ensure the project compiles
dotnet build /path/to/project

# Check for compilation errors
dotnet build --no-incremental

# Verify analyzers are loaded
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj scan . --verbose
```

#### Issue: "Out of memory during analysis"

**Solution:**
```bash
# Increase memory limit
export DOTNET_GCHeapCount=0x4
export DOTNET_gcServer=1

# Or analyze projects individually
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
  scan /path/to/project/Project1.csproj
```

#### Issue: "LLM API timeout"

**Solution:**
```bash
# Reduce concurrent requests
export MAX_LLM_CONCURRENCY=3

# Increase timeout
export LLM_TIMEOUT_SECONDS=120

# Or disable LLM temporarily
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj scan . --ml
```