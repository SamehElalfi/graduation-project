# Startup Flow Explained

When you run MediSource, what exactly happens under the hood? How does the application bootstrap itself before it can serve its first request?

This document explains the startup execution path for both the **Backend API** and the **Blazor Frontend**.

---

## 1. Backend Startup Flow (`MediSource.Api`)

The backend is a traditional ASP.NET Core web application. The entry point of the entire application is `MediSource.Api/Program.cs`.

Here is the exact sequence of events when the API starts:

### Execution Trace

```mermaid
sequenceDiagram
    participant OS as Operating System
    participant Program as Program.cs
    participant DI as Dependency Injection
    participant EF as Entity Framework
    participant WebHost as Web Host
    
    OS->>Program: Run Application
    Program->>Program: Create WebApplicationBuilder
    Program->>DI: Register DbContext (EF Core)
    Program->>DI: Register Identity
    Program->>DI: Register JWT Auth
    Program->>DI: Register Custom Services (Email, AI)
    Program->>Program: Build App
    Program->>Program: Configure Middleware Pipeline
    Program->>EF: Seed Database (DbInitializer)
    EF-->>Program: Database Ready
    Program->>WebHost: app.Run()
    WebHost-->>OS: Listening on localhost:5000
```

### Step-by-Step Explanation

#### 1. Configuration Loaded
```csharp
var builder = WebApplication.CreateBuilder(args);
```
ASP.NET Core automatically loads configuration settings from `appsettings.json`, `appsettings.Development.json`, and environment variables. This contains database connection strings, JWT secret keys, and third-party API keys.

#### 2. Dependency Injection Registration
The `builder.Services` collection is where we register classes so that ASP.NET Core can inject them into our controllers later.

- **Database**: `builder.Services.AddDbContext<AppDbContext>(...)` tells the app how to connect to PostgreSQL.
- **Identity**: `builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>()` registers the user management system.
- **Authentication**: `builder.Services.AddAuthentication().AddJwtBearer(...)` configures the app to validate JWT tokens sent by the client.
- **Custom Services**:
  ```csharp
  builder.Services.AddHttpClient<IEmailService, BrevoEmailService>(...)
  ```
  This registers the email service. **Why `AddHttpClient`?** Because `BrevoEmailService` needs to make HTTP requests to the Brevo API. ASP.NET Core will automatically inject an `HttpClient` into the `BrevoEmailService` constructor.

#### 3. Building the App
```csharp
var app = builder.Build();
```
The registration phase is locked. The `ServiceProvider` is created, and we can no longer register new services.

#### 4. The Middleware Pipeline
Middleware are components that process every incoming HTTP request sequentially. The order is critical!

```csharp
app.UseHttpsRedirection();
app.UseCors("BlazorClient");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
```
- First, the request is forced to HTTPS.
- Then, CORS headers are applied (allowing our Blazor app to talk to the API).
- Then, `UseAuthentication()` extracts the JWT from the header and figures out *who* the user is.
- Then, `UseAuthorization()` checks if that user is *allowed* to access the requested resource.
- Finally, `MapControllers()` routes the request to the correct Controller endpoint (e.g., `ProductsController`).

#### 5. Database Seeding
```csharp
using (var scope = app.Services.CreateScope())
{
    var dbContext = services.GetRequiredService<AppDbContext>();
    await DbInitializer.SeedAsync(dbContext, userManager);
}
```
Before the app starts listening for traffic, it creates a temporary "Scope" to request the `AppDbContext`. It runs the database migrations (`MigrateAsync()`) and populates dummy data (Users, Products, Orders) if the database is empty.

#### 6. API Ready
```csharp
app.Run();
```
The API is now listening for HTTP requests on the configured ports.

---

## 2. Frontend Startup Flow (`MediSource.Client`)

The Blazor WebAssembly frontend runs entirely in the user's browser. Its entry point is `MediSource.Client/Program.cs`.

### Execution Trace

```mermaid
sequenceDiagram
    participant Browser
    participant Program as Program.cs
    participant DI as Dependency Injection
    participant Blazor as Blazor Framework
    participant Router as App.razor (Router)
    
    Browser->>Program: Download WASM & Run
    Program->>Program: Create WebAssemblyHostBuilder
    Program->>DI: Register LocalStorage
    Program->>DI: Register AuthStateProvider
    Program->>DI: Register HttpClient & Interceptor
    Program->>DI: Register Repositories
    Program->>Program: Build Host
    Program->>Blazor: host.RunAsync()
    Blazor->>Router: Render <App>
    Router->>Router: Match URL to Page
    Router-->>Browser: Render Requested Page
```

### Step-by-Step Explanation

#### 1. Browser Downloads the App
When the user navigates to `localhost:7001`, the browser downloads `index.html`, the Blazor WebAssembly runtime, and the application DLLs. Execution begins in `Program.cs`.

#### 2. Root Components
```csharp
builder.RootComponents.Add<App>("#app");
```
This tells Blazor: "Find the HTML element with the ID `app` and render the `App.razor` component inside it."

#### 3. Dependency Injection Registration
Just like the backend, Blazor has a DI container. 

- **Local Storage**: `builder.Services.AddBlazoredLocalStorage();` is registered to allow the app to save the JWT token in the browser.
- **Authentication State**: 
  ```csharp
  builder.Services.AddScoped<JwtAuthenticationStateProvider>();
  ```
  This custom provider reads the JWT from local storage and tells Blazor whether the user is logged in.
- **API Client**:
  ```csharp
  builder.Services.AddHttpClient("MediSource.Api", ...)
      .AddHttpMessageHandler<JwtAuthorizationMessageHandler>();
  ```
  This configures a named `HttpClient` pointing to the backend URL. The `JwtAuthorizationMessageHandler` acts as a middleware, intercepting every outgoing request to attach the JWT token.
- **Repositories**:
  ```csharp
  builder.Services.AddScoped<IProductRepository, ProductRepository>();
  ```
  Registers the classes responsible for talking to the API. **Why Scoped?** In Blazor WASM, "Scoped" and "Singleton" are effectively the same (they live for the duration of the browser tab).

#### 4. Host Initialization
```csharp
var host = builder.Build();
```

#### 5. Culture/Localization Setup
Before running the UI, the app executes some JavaScript interop:
```csharp
var cultureName = await js.InvokeAsync<string>("mediSourceCulture.get");
```
This checks if the user has selected a specific language preference (stored in the browser) and applies it to the thread context.

#### 6. Rendering the UI
```csharp
await host.RunAsync();
```
Blazor starts the rendering process. It looks at `App.razor`:

```html
<Router AppAssembly="@typeof(App).Assembly">
    <Found Context="routeData">
        <AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof(Layout.MainLayout)">
```
- The **Router** looks at the browser's URL (e.g., `/login`).
- It finds the Page component that matches that URL (e.g., `Login.razor`).
- It wraps the Page inside the `MainLayout.razor` (which contains the sidebar and top navigation).
- The HTML is generated and painted to the user's screen.

---

### Glossary of Concepts

- **Dependency Injection (DI)**: A design pattern where an object receives its dependencies from an external source (the DI container) rather than creating them itself.
- **Middleware**: Software that's assembled into an application pipeline to handle requests and responses.
- **Scope/Scoped**: A DI lifetime. In ASP.NET Core, a scoped service is created once per HTTP request. In Blazor WASM, it's created once per user session.
- **WASM (WebAssembly)**: A binary instruction format that allows code written in languages like C# to run directly in web browsers at near-native speed.
