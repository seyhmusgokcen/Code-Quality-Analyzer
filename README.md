# AI-Powered Code Quality Analyzer for .NET Projects

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)


A production-grade, enterprise-level code quality analyzer that combines **Roslyn static analysis**, **machine learning**, **vector embeddings**, and **LLM-powered suggestions** to provide comprehensive code quality insights for .NET projects.

## 🌟 Features

### 🔍 60+ Static Analysis Rules
- **Maintainability**: Complexity, method length, coupling, cohesion
- **Performance**: Boxing, LINQ usage, allocations, string concatenation
- **Security**: SQL injection, weak cryptography, hardcoded credentials
- **Async/Concurrency**: Async void, deadlock risks, ConfigureAwait
- **Architecture**: Layer violations, dependency inversion, circular dependencies
- **Clean Code**: Magic numbers, naming conventions, commented code
- **Testability**: Sealed classes, virtual members, dependency design

### 🤖 Machine Learning Pipeline
- **Severity Prediction**: Automatically classify issue severity levels
- **Code Smell Detection**: Identify 15+ code smell patterns
- **Hot Path Analysis**: Detect performance-critical code sections
- **ONNX Model Export**: Deploy models anywhere
- **30+ Feature Extraction**: AST and semantic analysis features

### 🔎 Vector Similarity Search
- **Code Embedding Generation**: 384-dimension semantic embeddings
- **SQLite Vector Store**: Fast, lightweight storage
- **Cosine Similarity**: Find similar code patterns
- **AST-Aware Chunking**: Intelligent code segmentation

### 💡 LLM-Powered Suggestions
- **Multi-Provider Support**: OpenAI, Azure OpenAI, Ollama
- **Smart Prompting**: Context-aware suggestion generation
- **Safety Filtering**: Detect dangerous code patterns
- **Diff Generation**: Automatic patch creation
- **PII Masking**: Secure credential handling
- **Retry Logic**: Exponential backoff with jitter

## 🚀 Quick Start

### Prerequisites

```bash
# .NET 8.0 SDK
dotnet --version  # Should be 8.0 or higher

# Optional: Ollama for local LLM
curl -fsSL https://ollama.ai/install.sh | sh
ollama pull codellama
```

### Installation

```bash
# Clone the repository
git clone https://github.com/seyhmusgokcen/Code-Quality-Analyzer.git
cd code-quality-analyzer

# Restore dependencies
dotnet restore

# Build the solution
dotnet build

# Run tests
dotnet test
```

### Basic Usage

```bash
# Scan a repository
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj scan /path/to/repo

# Scan with ML predictions
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj scan /path/to/repo --ml

# Scan with embeddings and LLM suggestions
dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj scan /path/to/repo --embeddings --llm
```

## 📖 Documentation

- [Getting Started Guide](docs/GettingStarted.md)
- [Architecture Overview](docs/Architecture.md)
- [Analyzer Rules Catalog](docs/AnalyzerRuleCatalog.md)

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                     Analyzer.CLI                            │
│                   (Command-line Interface)                  │
└────────────────────────┬────────────────────────────────────┘
                         │
┌────────────────────────▼────────────────────────────────────┐
│                 Analyzer.Orchestrator                       │
│         (Coordinates all analysis components)               │
└────┬───────────┬─────────────┬────────────┬──────────┬──────┘
     │           │             │            │          │
     │           │             │            │          │
┌────▼───┐ ┌─────▼────┐  ┌─────▼─────┐  ┌───▼──┐  ┌────▼────┐
│Roslyn  │ │    ML    │  │ Embedding │  │ LLM  │  │  Core   │
│Analyzer│ │Prediction│  │           │  │Engine│  │ Models  │
└────────┘ └──────────┘  └───────────┘  └──────┘  └─────────┘
```


## 🔧 Configuration

### Environment Variables

```bash
# OpenAI Configuration
export OPENAI_API_KEY="sk-..."
export OPENAI_MODEL="gpt-4"

# Azure OpenAI Configuration
export AZURE_OPENAI_ENDPOINT="https://your-resource.openai.azure.com"
export AZURE_OPENAI_KEY="..."
export AZURE_OPENAI_DEPLOYMENT="gpt-4"

# Ollama Configuration (Local)
export OLLAMA_MODEL="codellama"
export OLLAMA_BASE_URL="http://localhost:11434"
```

### Analysis Options

```csharp
var options = new AnalysisOptions
{
    EnableMlPredictions = true,
    EnableEmbeddingSearch = true,
    EnableLlmSuggestions = true,
    MaxLlmCallsPerRun = 100,
    EnabledCategories = new HashSet<IssueCategory>
    {
        IssueCategory.Maintainability,
        IssueCategory.Performance,
        IssueCategory.Security
    }
};
```

## 📊 Example Output

### Console Output

```
Scanning repository: /path/to/project
ML Predictions: Enabled
Embedding Search: Enabled
LLM Suggestions: Enabled

Starting analysis...

Analysis complete!
Total Issues: 127
├── Critical: 3
├── Error: 12
├── Warning: 68
└── Info: 44

Files Analyzed: 45
Lines of Code: 12,543
Duration: 23.45s

Results exported to: analysis-results.json
HTML report: analysis-results.html
```

### JSON Output

```json
{
  "repositoryPath": "/path/to/project",
  "totalIssues": 127,
  "filesAnalyzed": 45,
  "linesOfCode": 12543,
  "completedAt": "2024-01-15T10:30:00Z",
  "duration": 23.45,
  "issues": [
    {
      "id": "CQA001_12345",
      "title": "Method has excessive cyclomatic complexity",
      "description": "Method 'ProcessData' has cyclomatic complexity of 15",
      "severity": "Warning",
      "category": "Maintainability",
      "location": "Controllers/DataController.cs:45",
      "llmSuggestion": "Consider refactoring into smaller methods...",
      "similarIssuesCount": 3
    }
  ]
}
```

### HTML Report

The HTML report provides an interactive, visually appealing overview with:
- Executive summary with metrics
- Issue categorization and filtering
- Color-coded severity levels
- Expandable AI suggestions
- Code snippets with syntax highlighting

## 🎯 Use Cases

### 1. CI/CD Integration

```yaml
# GitHub Actions Example
- name: Code Quality Analysis
  run: |
    dotnet run --project src/Analyzer.CLI/Analyzer.CLI.csproj \
      scan $GITHUB_WORKSPACE \
      --ml --embeddings
    
- name: Upload Report
  uses: actions/upload-artifact@v3
  with:
    name: code-quality-report
    path: analysis-results.html
```

### 2. Pre-Commit Hook

```bash
#!/bin/bash
# .git/hooks/pre-commit

dotnet run --project Analyzer.CLI scan . --ml > analysis.json

CRITICAL_COUNT=$(jq '.issues | map(select(.severity == "Critical")) | length' analysis.json)

if [ $CRITICAL_COUNT -gt 0 ]; then
  echo "❌ Found $CRITICAL_COUNT critical issues. Commit blocked."
  exit 1
fi
```

### 3. Programmatic Usage

```csharp
using Analyzer.Orchestrator;
using Analyzer.Core.Models;

var orchestrator = new AnalysisOrchestrator();

var context = new AnalysisContext
{
    RepositoryPath = "/path/to/repo",
    TargetProjects = new List<string>(),
    Options = new AnalysisOptions
    {
        EnableMlPredictions = true,
        EnableLlmSuggestions = true
    }
};

var result = await orchestrator.AnalyzeRepositoryAsync(context);

Console.WriteLine($"Found {result.Statistics.TotalIssues} issues");
```

## 🧪 Testing

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverageReporter=html

# Run specific test category
dotnet test --filter Category=Roslyn
dotnet test --filter Category=ML
dotnet test --filter Category=Integration
```

### Test Coverage

- **Roslyn Analyzers**: 95%+ coverage
- **ML Pipeline**: 90%+ coverage
- **Embeddings**: 92%+ coverage
- **LLM Engine**: 88%+ coverage
- **Overall**: 91%+ coverage


### Development Setup

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/amazing-feature`
3. Commit your changes: `git commit -m 'Add amazing feature'`
4. Push to the branch: `git push origin feature/amazing-feature`
5. Open a Pull Request

## 📝 License

This project is licensed under the MIT License - see the [LICENSE](.license) file for details.

## 🙏 Acknowledgments

- **Microsoft Roslyn Team** - For the excellent compiler platform
- **ML.NET Team** - For the machine learning framework
- **OpenAI** - For GPT models and API
- **Anthropic** - For Claude models
- **Ollama** - For local LLM infrastructure

## 👨‍💻 Author

**Seyhmus Gokcen**
- GitHub: [Seyhmus Gokcen](https://github.com/seyhmusgokcen)
- LinkedIn: [Seyhmus Gokcen](https://www.linkedin.com/in/seyhmus-gokcen/)
- Email: seyhmusgokcen@gmail.com

## 🗺️ Roadmap

- [ ] Visual Studio Extension
- [ ] VS Code Extension
- [ ] Real-time analysis during coding
- [ ] Team collaboration features
- [ ] Custom rule creation UI
- [ ] Integration with SonarQube
- [ ] Support for F# and VB.NET
- [ ] Cloud-based analysis service
