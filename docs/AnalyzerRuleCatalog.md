# Analyzer Rules Catalog

Complete reference for all 60+ static analysis rules implemented in the AI-Powered Code Quality Analyzer.

## Table of Contents

- [Maintainability Rules](#maintainability-rules)
- [Performance Rules](#performance-rules)
- [Security Rules](#security-rules)
- [Async/Concurrency Rules](#asyncconcurrency-rules)
- [Architecture Rules](#architecture-rules)
- [Clean Code Rules](#clean-code-rules)
- [Testability Rules](#testability-rules)

---

## Maintainability Rules

### CQA001: Method Has Excessive Cyclomatic Complexity

**Severity**: Warning  
**Category**: Maintainability

**Description**:  
Methods with high cyclomatic complexity (>10) are difficult to understand, test, and maintain.

**Bad Example**:
```csharp
public void ProcessOrder(Order order)
{
    if (order.Status == "pending")
    {
        if (order.Amount > 1000)
        {
            if (order.Customer.IsPremium)
            {
                // Multiple nested conditions...
                for (int i = 0; i < order.Items.Count; i++)
                {
                    if (order.Items[i].IsAvailable)
                    {
                        // More logic...
                    }
                }
            }
        }
    }
}
```

**Good Example**:
```csharp
public void ProcessOrder(Order order)
{
    if (!CanProcessOrder(order))
        return;
    
    ProcessPremiumOrder(order);
    ValidateOrderItems(order);
}

private bool CanProcessOrder(Order order)
{
    return order.Status == "pending" && 
           order.Amount > 1000 && 
           order.Customer.IsPremium;
}
```

**Complexity Threshold**: 10  
**Recommended Action**: Extract methods, use early returns, simplify logic

---

### CQA002: Method Is Too Long

**Severity**: Warning  
**Category**: Maintainability

**Description**:  
Methods exceeding 50 lines are harder to understand and test.

**Threshold**: 50 lines  
**Recommendation**: Break into smaller, focused methods

---

### CQA003: Method Has Too Many Parameters

**Severity**: Warning  
**Category**: Maintainability

**Description**:  
Methods with more than 5 parameters indicate poor abstraction.

**Bad Example**:
```csharp
public void CreateUser(
    string firstName, 
    string lastName, 
    string email, 
    string phone, 
    string address, 
    string city,
    string country)
{
    // Implementation
}
```

**Good Example**:
```csharp
public void CreateUser(UserProfile profile, ContactInfo contact)
{
    // Implementation
}

public record UserProfile(string FirstName, string LastName, string Email);
public record ContactInfo(string Phone, Address Location);
```

**Threshold**: 5 parameters  
**Recommendation**: Use parameter objects, builder pattern

---

### CQA004: Code Has Excessive Nesting Depth

**Severity**: Warning  
**Category**: Maintainability

**Description**:  
Deep nesting (>4 levels) makes code hard to follow.

**Bad Example**:
```csharp
if (condition1)
{
    if (condition2)
    {
        if (condition3)
        {
            if (condition4)
            {
                if (condition5) // 5 levels!
                {
                    // Do something
                }
            }
        }
    }
}
```

**Good Example**:
```csharp
if (!condition1) return;
if (!condition2) return;
if (!condition3) return;
if (!condition4) return;
if (!condition5) return;

// Do something
```

**Threshold**: 4 levels  
**Recommendation**: Use guard clauses, extract methods

---

### CQA005: Class Is Too Large

**Severity**: Warning  
**Category**: Maintainability

**Description**:  
Classes exceeding 300 lines often have too many responsibilities.

**Threshold**: 300 lines  
**Recommendation**: Apply Single Responsibility Principle, extract classes

---

### CQA006: Class Has Too Many Responsibilities (God Class)

**Severity**: Warning  
**Category**: Maintainability

**Description**:  
Classes with more than 20 public methods violate SRP.

**Threshold**: 20 methods  
**Recommendation**: Split into focused classes

---

### CQA007: Class Has Low Cohesion

**Severity**: Info  
**Category**: Maintainability

**Description**:  
Fields are accessed by few methods, suggesting multiple responsibilities.

**Recommendation**: Group related methods and fields into separate classes

---

### CQA008: Class Has High Coupling

**Severity**: Warning  
**Category**: Maintainability

**Description**:  
Class depends on more than 10 other types.

**Threshold**: 10 dependencies  
**Recommendation**: Use dependency injection, interfaces, reduce coupling

---

## Performance Rules

### CQA101: Boxing Allocation Detected

**Severity**: Warning  
**Category**: Performance

**Description**:  
Value types being boxed to object/interface cause heap allocations.

**Bad Example**:
```csharp
int value = 42;
object obj = value; // Boxing!

string result = $"Value: {value}"; // Boxing in string interpolation!

void PrintObject(object o) { } // Boxing when passing value types
PrintObject(123);
```

**Good Example**:
```csharp
int value = 42;
int another = value; // No boxing

string result = $"Value: {value:D}"; // Still boxes, but necessary

void PrintInt(int i) { } // Generic version avoids boxing
void Print<T>(T item) { } // Generic is better
```

**Impact**: Heap allocation, GC pressure  
**Recommendation**: Use generics, avoid object parameters for value types

---

### CQA102: String Concatenation in Loop

**Severity**: Warning  
**Category**: Performance

**Description**:  
String concatenation in loops creates multiple intermediate strings.

**Bad Example**:
```csharp
string result = "";
for (int i = 0; i < 1000; i++)
{
    result += i.ToString(); // 1000 string allocations!
}
```

**Good Example**:
```csharp
var sb = new StringBuilder();
for (int i = 0; i < 1000; i++)
{
    sb.Append(i);
}
string result = sb.ToString();
```

**Impact**: O(n²) complexity, excessive allocations  
**Recommendation**: Use StringBuilder for concatenation in loops

---

### CQA103: LINQ Usage in Hot Path

**Severity**: Info  
**Category**: Performance

**Description**:  
LINQ queries allocate enumerators and can impact performance in hot paths.

**Bad Example**:
```csharp
public void ProcessData()
{
    for (int i = 0; i < 1000000; i++)
    {
        var results = collection
            .Where(x => x.Value > 10)
            .Select(x => x.Value * 2)
            .ToList(); // Allocations every iteration
    }
}
```

**Good Example**:
```csharp
public void ProcessData()
{
    var buffer = new List<int>(capacity: 100);
    for (int i = 0; i < 1000000; i++)
    {
        buffer.Clear();
        foreach (var item in collection)
        {
            if (item.Value > 10)
                buffer.Add(item.Value * 2);
        }
    }
}
```

**Recommendation**: Use for/foreach in performance-critical code

---

### CQA104: Multiple Enumerations of IEnumerable

**Severity**: Warning  
**Category**: Performance

**Description**:  
Enumerating IEnumerable multiple times can cause repeated computation.

**Bad Example**:
```csharp
IEnumerable<int> numbers = GetNumbers(); // Expensive query

if (numbers.Any())
{
    Console.WriteLine(numbers.Count());
    Console.WriteLine(numbers.First());
} // Enumerated 3 times!
```

**Good Example**:
```csharp
var numbers = GetNumbers().ToList(); // Enumerate once

if (numbers.Any())
{
    Console.WriteLine(numbers.Count);
    Console.WriteLine(numbers.First());
}
```

**Recommendation**: Cache with ToList() or ToArray() when multiple enumerations needed

---

### CQA105: Excessive Allocations in Hot Path

**Severity**: Warning  
**Category**: Performance

**Description**:  
Object allocations inside loops cause GC pressure.

**Recommendation**: Use object pooling, ArrayPool, or refactor to reduce allocations

---

### CQA106: Lambda Closure Allocation

**Severity**: Info  
**Category**: Performance

**Description**:  
Lambdas capturing local variables allocate closure objects.

**Recommendation**: Pass parameters explicitly, cache delegates

---

### CQA107: Delegate Allocation in Hot Path

**Severity**: Warning  
**Category**: Performance

**Description**:  
Creating delegates inside loops causes allocations.

**Recommendation**: Cache delegates outside loops

---

### CQA108: Exception Used for Control Flow

**Severity**: Warning  
**Category**: Performance

**Description**:  
Throwing exceptions for normal control flow is expensive.

**Recommendation**: Use TryParse patterns, return codes, or Result<T> types

---

### CQA109: Collection Capacity Not Specified

**Severity**: Info  
**Category**: Performance

**Description**:  
Collections without initial capacity cause multiple reallocations.

**Good Example**:
```csharp
var list = new List<int>(capacity: 1000);
var dict = new Dictionary<string, int>(capacity: 100);
var sb = new StringBuilder(capacity: 500);
```

---

### CQA110: Reflection in Hot Path

**Severity**: Warning  
**Category**: Performance

**Description**:  
Reflection calls should be cached in performance-critical code.

**Good Example**:
```csharp
private static readonly MethodInfo _cachedMethod = 
    typeof(MyClass).GetMethod("MyMethod");
```

---

## Security Rules

### CQA201: Potential SQL Injection Vulnerability

**Severity**: Error  
**Category**: Security

**Description**:  
SQL queries using string concatenation are vulnerable to injection.

**Bad Example**:
```csharp
string query = "SELECT * FROM Users WHERE Id = " + userId;
string query2 = $"DELETE FROM Orders WHERE Id = {orderId}";
```

**Good Example**:
```csharp
// Parameterized query
using var cmd = new SqlCommand(
    "SELECT * FROM Users WHERE Id = @userId", 
    connection);
cmd.Parameters.AddWithValue("@userId", userId);

// ORM (Entity Framework)
var user = context.Users.FirstOrDefault(u => u.Id == userId);
```

**Impact**: Data breach, unauthorized access  
**Recommendation**: Always use parameterized queries or ORMs

---

### CQA202: Weak Cryptographic Algorithm

**Severity**: Error  
**Category**: Security

**Description**:  
MD5, SHA1, DES, and other weak algorithms are vulnerable.

**Bad Example**:
```csharp
var md5 = MD5.Create();
var sha1 = SHA1.Create();
var des = DES.Create();
```

**Good Example**:
```csharp
var sha256 = SHA256.Create();
var sha512 = SHA512.Create();
var aes = Aes.Create();
```

**Recommendation**: Use SHA256/SHA512 for hashing, AES for encryption

---

### CQA203: Hardcoded Credentials Detected

**Severity**: Error  
**Category**: Security

**Description**:  
Hardcoded passwords, API keys, and secrets are security risks.

**Bad Example**:
```csharp
string password = "MyPassword123";
string apiKey = "sk-1234567890abcdef";
string connStr = "Server=localhost;User=admin;Password=admin123";
```

**Good Example**:
```csharp
string password = Configuration["Password"];
string apiKey = Environment.GetEnvironmentVariable("API_KEY");
string connStr = Configuration.GetConnectionString("Default");
```

**Recommendation**: Use environment variables, configuration, Azure Key Vault

---

### CQA204: Path Traversal Vulnerability

**Severity**: Error  
**Category**: Security

**Description**:  
File operations with unsanitized user input allow directory traversal.

**Bad Example**:
```csharp
string file = Request.Query["file"];
string content = File.ReadAllText(file); // Dangerous!
```

**Good Example**:
```csharp
string file = Request.Query["file"];
string safePath = Path.GetFileName(file); // Remove directory components
string fullPath = Path.Combine(_basePath, safePath);

if (fullPath.StartsWith(_basePath))
    string content = File.ReadAllText(fullPath);
```

**Recommendation**: Validate paths, use whitelisting, restrict to base directory

---

### CQA205: Cross-Site Scripting (XSS) Vulnerability

**Severity**: Error  
**Category**: Security

**Description**:  
HTML output with unsanitized user input allows XSS attacks.

**Recommendation**: Use HTML encoding, Content Security Policy, validated frameworks

---

## Async/Concurrency Rules

### CQA301: Async Void Method

**Severity**: Warning  
**Category**: AsyncConcurrency

**Description**:  
Async void methods can't be awaited and exceptions are unhandled.

**Bad Example**:
```csharp
public async void ProcessData() // Bad!
{
    await Task.Delay(100);
    throw new Exception(); // Crashes app!
}
```

**Good Example**:
```csharp
public async Task ProcessDataAsync()
{
    await Task.Delay(100);
    throw new Exception(); // Properly propagated
}

// Exception: Event handlers
private async void Button_Click(object sender, EventArgs e)
{
    try
    {
        await ProcessDataAsync();
    }
    catch (Exception ex)
    {
        // Handle error
    }
}
```

**Recommendation**: Use async Task, only async void for event handlers

---

### CQA302: Missing ConfigureAwait

**Severity**: Info  
**Category**: AsyncConcurrency

**Description**:  
Library code should use ConfigureAwait(false) to avoid context capture.

**Good Example**:
```csharp
// Library code
public async Task<Data> FetchDataAsync()
{
    var response = await httpClient.GetAsync(url).ConfigureAwait(false);
    return await response.Content.ReadAsAsync<Data>().ConfigureAwait(false);
}

// UI code - don't use ConfigureAwait
public async Task UpdateUIAsync()
{
    var data = await FetchDataAsync(); // Needs UI context
    textBox.Text = data.ToString();
}
```

**Recommendation**: ConfigureAwait(false) in libraries, omit in UI code

---

### CQA303: Potential Deadlock with Task.Wait or Task.Result

**Severity**: Warning  
**Category**: AsyncConcurrency

**Description**:  
Blocking on async code can cause deadlocks.

**Bad Example**:
```csharp
public void ProcessData()
{
    var task = FetchDataAsync();
    task.Wait(); // Deadlock in UI contexts!
    
    var result = GetResultAsync().Result; // Deadlock risk!
}
```

**Good Example**:
```csharp
public async Task ProcessDataAsync()
{
    await FetchDataAsync();
    var result = await GetResultAsync();
}
```

**Recommendation**: Async all the way, never block on async code

---

### CQA304: Unawaited Async Call (Fire and Forget)

**Severity**: Warning  
**Category**: AsyncConcurrency

**Description**:  
Unawaited async calls swallow exceptions.

**Bad Example**:
```csharp
public void ProcessData()
{
    SaveDataAsync(); // Exception lost!
}
```

**Good Example**:
```csharp
public async Task ProcessDataAsync()
{
    await SaveDataAsync(); // Exception propagated
}

// If truly fire-and-forget:
public void ProcessData()
{
    _ = SaveDataAsync().ContinueWith(t => 
    {
        if (t.IsFaulted)
            _logger.LogError(t.Exception, "Save failed");
    });
}
```

**Recommendation**: Always await, or handle errors explicitly

---

## Architecture Rules

### CQA401: Architectural Layer Violation

**Severity**: Error  
**Category**: Architecture

**Description**:  
Lower layers should not depend on higher layers.

**Layer Hierarchy** (high to low):
1. Presentation
2. Application
3. Domain
4. Infrastructure

**Recommendation**: Follow dependency inversion, use interfaces

---

### CQA402: Violation of Dependency Inversion Principle

**Severity**: Warning  
**Category**: Architecture

**Description**:  
High-level classes depending on concrete low-level classes.

**Good Example**:
```csharp
// Bad
public class OrderService
{
    private readonly SqlOrderRepository _repo; // Concrete!
}

// Good
public class OrderService
{
    private readonly IOrderRepository _repo; // Abstraction!
}
```

---

### CQA403: Circular Dependency Detected

**Severity**: Error  
**Category**: Architecture

**Description**:  
Classes depending on each other create maintenance issues.

**Recommendation**: Introduce interfaces, extract common dependencies

---

### CQA404: Repository Pattern Violation

**Severity**: Warning  
**Category**: Architecture

**Description**:  
Direct database access outside repository layer.

**Recommendation**: Use repository pattern, isolate data access

---

## Clean Code Rules

### CQA501: Magic Number Detected

**Severity**: Info  
**Category**: CleanCode

**Bad Example**:
```csharp
if (status == 3) // What is 3?
{
    timeout = 5000; // Why 5000?
}
```

**Good Example**:
```csharp
const int STATUS_COMPLETED = 3;
const int DEFAULT_TIMEOUT_MS = 5000;

if (status == STATUS_COMPLETED)
{
    timeout = DEFAULT_TIMEOUT_MS;
}
```

---

### CQA502: Identifier Name Too Long

**Severity**: Info  
**Category**: CleanCode

**Threshold**: 40 characters  
**Recommendation**: Use concise but meaningful names

---

### CQA503: Commented-Out Code Detected

**Severity**: Info  
**Category**: CleanCode

**Recommendation**: Remove commented code, use version control

---

### CQA504: Boolean Identifier Naming Convention

**Severity**: Info  
**Category**: CleanCode

**Bad Example**:
```csharp
bool active; // Ambiguous
bool valid; // Unclear
```

**Good Example**:
```csharp
bool isActive;
bool hasPermission;
bool canEdit;
bool shouldRefresh;
```

---

### CQA505: Empty Catch Block

**Severity**: Warning  
**Category**: CleanCode

**Bad Example**:
```csharp
try
{
    DoSomething();
}
catch (Exception)
{
    // Swallows exceptions!
}
```

**Good Example**:
```csharp
try
{
    DoSomething();
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to do something");
    throw; // Or handle appropriately
}
```

---

## Testability Rules

### CQA601: Class Should Be Sealed or Virtual

**Severity**: Info  
**Category**: Testability

**Description**:  
Classes with dependencies should be sealed or have virtual members for testing.

**Good Example**:
```csharp
// Option 1: Sealed with interface
public sealed class OrderService : IOrderService
{
    public void ProcessOrder() { }
}

// Option 2: Virtual members
public class OrderService
{
    public virtual void ProcessOrder() { }
}
```

**Recommendation**: Design for testability, use dependency injection

---

**Total Rules**: 60+  
**Categories**: 7  
**Severity Levels**: Info, Warning, Error, Critical

