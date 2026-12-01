# C# Coding Standards & Best Practices (BOXCHATTER Backend)

> Tài liệu chuẩn hóa quy tắc viết code C# cho toàn bộ dự án `BoxChatter.Server`. Mọi code triển khai ở các Phase phải tuân thủ nghiêm ngặt các quy tắc dưới đây.

## 1. Naming Conventions

| Rule | Description | Example |
| :--- | :--- | :--- |
| Private Variables & Parameters | Use `camelCase` for private variables (with `_` prefix for private fields) and parameters. | `private int _myVariable;`<br>`public void MyMethod(int myParameter) { ... }` |
| Properties & Methods | Use `PascalCase` for Properties and Method Names. | `public int MyProperty { get; set; }`<br>`public void MyMethod() { ... }` |
| Class, Record, Struct & Interface | Use `PascalCase` for class, record, struct, and interface names (Interfaces start with `I`). | `public class MyClass { ... }`<br>`public interface IMyInterface { ... }` |
| Constants | Use `PascalCase` for constants. | `public const int MaxValue = 100;` |
| Meaningful Names | Use meaningful and descriptive names for variables, methods, and classes. | `public class FileManager { ... }`<br>`public void CalculateTotalRevenue() { ... }`<br>`int numberOfStudents = 25;` |
| String Interpolation | Use string interpolation to concatenate short strings. | `Console.WriteLine($"My name is {name} and I am {age} years old.");` |
| Implicit Typing | Use implicit typing (`var`) for local variables when the type is obvious from the right side of the assignment, or when the precise type is not important. | `var myList = new List<int>();`<br>`var myVariable = "Hello";` |

## 2. Indentation and Spacing

| Rule | Description | Example |
| :--- | :--- | :--- |
| Spacing | Use spaces between operators and operands in expressions. | `int result = 10 + 5;` |
| Indentation | Use indentation (4 spaces) to clearly indicate code blocks. | `if (condition)`<br>`{`<br>`    DoSomething();`<br>`}` |
| Braces | Always use braces `{}` to indicate the scope of code blocks, even for single-line statements. | `if (condition)`<br>`{`<br>`    DoSomething();`<br>`}` |

## 3. Comments

### 3.1. Code Comments
Use comments to provide clear and concise documentation for code.

```csharp
// Calculate the total price including tax
double totalPrice = CalculateTotalPrice(subTotal);
```

### 3.2. XML Documentation
Use XML documentation comments (`/// <summary>`) for all public members.

```csharp
/// <summary>
/// Calculates the total price including tax.
/// </summary>
/// <param name="subTotal">The subtotal of the items.</param>
/// <returns>The total price including tax.</returns>
public double CalculateTotalPrice(double subTotal)
{
    // Implementation
}
```

## 4. Error Handling

### 4.1. Exception Handling
Use `try-catch` blocks to handle exceptions meaningfully.

### 4.2. Avoid Empty Catch Blocks
Never leave `catch` blocks empty; always log or rethrow/handle explicitly.

### 4.3. IDisposable
Use the `using` statement for objects that implement `IDisposable`.

### 4.4. Middleware
Use Middleware for global error handling (`ProblemDetails` / custom exception middleware).

## 5. Code Organization

### 5.1. Namespace Organization
Group related classes and types together in a logical namespace.

### 5.2. Project Structure
Split responsibilities into clean folders:
- `Controllers`
- `Services`
- `Models` (separated into `Requests`, `Responses`, `Settings`)
- `Repositories`
- `Interfaces`
- `Configurations`
- `Middleware`
- `Extensions`
- `Helpers`

### 5.3. Routing
Follow RESTful routing conventions:
```csharp
[HttpGet("/api/posts")]
[HttpGet("/api/posts/{id}")]
[HttpPost("/api/posts")]
[HttpPut("/api/posts/{id}")]
[HttpDelete("/api/posts/{id}")]
```

### 5.4. Security
- Use JWT tokens for authentication and authorization.
- Utilize refresh tokens for refreshing JWT tokens.
- **Never commit configuration or secret files to Git:** All `appsettings.json` and `appsettings.*.json` files (as well as `.env` / `.env.*`) must be excluded via `.gitignore` and never committed or pushed to the repository. Only sanitized template files (`appsettings.Example.json`, `appsettings.*.Example.json`, `.env.example`) containing placeholders may be committed. Use `dotnet user-secrets` for local development and environment variables / secret managers for deployed environments.

### 5.5. HTTP Status Codes
Use appropriate HTTP status codes for API responses:
- `200` OK
- `201` Created
- `400` Bad Request
- `401` Unauthorized
- `403` Forbidden
- `404` Not Found
- `409` Conflict
- `500` Internal Server Error

### 5.6. Testing
Implement all three test layers where applicable:
- Unit Tests
- Integration Tests
- End-to-End Tests

### 5.7. Data Access
- Follow the **Repository pattern** for accessing data.
- Design the database structure according to application requirements.

### 5.8. Models
Separate models cleanly into:
- `Requests`
- `Responses`
- `Settings`

### 5.9. Partial Classes
Use `partial` classes to split large classes into multiple files for better maintainability.

### 5.10. Namespace Declaration (CRITICAL)
**Avoid using file-scoped namespaces (`namespace X;`).**
Always use traditional block-scoped namespace declarations:
```csharp
namespace BoxChatter.API.Controllers
{
    public class PostsController : ControllerBase
    {
    }
}
```

## 6. API Design

*   **Clear Responsibility:** Keep endpoints focused and single-purpose.
*   **Versioning:** Consider API versioning (e.g. `/api/v1/...`) if endpoints evolve with breaking changes.
*   **Security:** JWT tokens + HTTPS.
*   **Dependency Injection:** Inject dependencies via constructors (`Interfaces`) for testability and loose coupling.
*   **Asynchronous Programming:** Consistently use `async` / `await` (and `CancellationToken`) for all I/O operations.

## 7. Unit Test & Coverage

*   **Code Coverage:** Minimum **80%**, target **90%**.
*   **Frameworks & Libraries:**
    *   **xUnit**
    *   **FluentAssertions**
    *   **Moq**
*   **Triple AAA Pattern:** Every unit test must be organized clearly into:
    1. `// Arrange`
    2. `// Act`
    3. `// Assert`

## 8. Logging (Serilog)

*   **Production and QA Environments:** Set minimum level to `Warning`.
*   **Development and Test Environments:** Set minimum level to `Information` (or `Debug`).

## 9. Data Access Layer

*   **Repository Pattern:** Use the Repository pattern for data access.
*   **Generic Repository:** Implement `IGenericRepository<T>` / `GenericRepository<T>` for common CRUD operations, plus specialized repositories where needed.
*   **Database Queries:** Avoid overly complex LINQ/SQL logic inside application services; encapsulate complex queries cleanly (or use Stored Procedures in SQL Server when queries become complex).

## 10. Configuration Management (Centralized in `appsettings`)

*   **Single Source of Truth:** Centralize all application configurations (connection strings, service/provider switches such as `Enabled`, URLs, limits, timeouts, CORS, JWT, and third-party integration settings) in `appsettings.json` / `appsettings.*.json` (and keep `appsettings.Example.json` / `appsettings.*.Example.json` synchronized).
*   **Strongly-Typed Settings:** Bind every configuration section to a dedicated class under `Models/Settings/` using `IOptions<T>` / `builder.Configuration.GetSection(...)`.
*   **No Scattered Config or Preprocessor Flags:** Never scatter hardcoded configuration values, magic toggles, or `#if` preprocessor directives across business logic or DI setup to enable/disable services or switch providers.
*   **Environment Switching Without Code Changes:** Switching between Development fallbacks and Production providers (e.g. `LocalFileStorageService` vs. `CloudinaryStorageService`) must be controlled solely via `appsettings` (or environment variable / `dotnet user-secrets` overrides) without modifying C# source code.

## 11. Database Schema & Migrations (EF Core + Idempotent SQL Scripts)

*   **Dual Delivery (Migration + SQL Script):** Every change to the database layer (new tables, altered columns, constraints, indexes, or data migrations) **must** generate **both**:
    1. An **EF Core Migration** under `BoxChatter.Infrastructure/Migrations/`.
    2. A corresponding **idempotent SQL script** under `script_databases/` (sequentially numbered, e.g., `05_phase3_posts_comments_tables.sql`) so environments where `dotnet ef` cannot run can still be updated manually via SSMS / `sqlcmd`.
*   **Idempotency & Parity:** All scripts in `script_databases/` must use defensive existence checks (`IF OBJECT_ID(...) IS NULL`, `IF COL_LENGTH(...) IS NULL`, `IF NOT EXISTS (...)`) and match the EF Core migration 100% (column types, nullability, default constraints, foreign keys, `ON DELETE` actions, and indexes).
*   **Local Verification:** Always verify the target environment (e.g., `ASPNETCORE_ENVIRONMENT=Development`) before running `dotnet ef database update`, and confirm the resulting tables/indexes exist in the target database.
