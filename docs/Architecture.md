# MediSource Architecture Overview

Welcome to the architectural overview of **MediSource**. If you are a new developer joining the team, this document will explain the structural decisions behind the codebase, why things are separated, and how the different pieces communicate.

## 1. High-Level Architecture

MediSource is built using a **Client-Server Architecture**. It is divided into two distinct projects that communicate solely over HTTP (and WebSockets for real-time features). 

There are no shared class libraries in this solution.

- **`MediSource.Api`**: The backend. An ASP.NET Core Web API responsible for the database, business rules, and security.
- **`MediSource.Client`**: The frontend. A Blazor WebAssembly application responsible for the UI, state management, and user interaction.

### Why are they separated?
Separating the frontend from the backend allows them to scale independently, be deployed to different hosting environments (e.g., static file hosting for Blazor WASM, App Service for the API), and ensures that the backend can serve other potential clients (like a mobile app) in the future without modification.

---

## 2. Project Breakdown

### A. The Backend (`MediSource.Api`)

**Purpose**: This is the source of truth for the application. It validates requests, reads/writes to the database, issues authentication tokens, and integrates with external services (like Email and Cloud Storage).

**Core Layers**:
Unlike traditional enterprise applications that heavily use the Repository Pattern and Service Layers on the backend, MediSource uses a simpler, more direct approach:

1. **Controllers (`Controllers/`)**: The entry points for HTTP requests. They handle routing and HTTP responses.
2. **Database Context (`Data/AppDbContext.cs`)**: The bridge to the SQL database using Entity Framework Core. 
3. **Entities (`Models/`)**: C# classes that directly map to database tables (e.g., `Product`, `User`).
4. **DTOs (`DTOs/`)**: Data Transfer Objects used to shape the data entering and leaving the API.

> **Why are there no backend Repositories or Business Services?**
> In MediSource, the API Controllers directly inject `AppDbContext` to query and mutate the database. This pattern is chosen for simplicity and speed of development. Since the business rules are straightforward (mostly CRUD operations), adding abstractions like Repositories on the backend would add unnecessary boilerplate. 
> *External* integrations, however, are abstracted into services (e.g., `IEmailService`, `IAppwriteStorageService`) because they deal with third-party APIs.

### B. The Frontend (`MediSource.Client`)

**Purpose**: This is what the user downloads and runs in their browser. It provides a reactive, Single Page Application (SPA) experience.

**Core Layers**:
Interestingly, while the backend skips the Repository pattern, the frontend **heavily utilizes it**.

1. **Pages (`Pages/`)**: Routable components that represent entire screens (e.g., `Login.razor`, `Home.razor`). This is where **UI Logic** belongs.
2. **Repositories (`Repositories/`)**: Classes that wrap `HttpClient` calls (e.g., `ProductRepository.cs`). 
3. **DTOs (`Repositories/Models/`)**: Client-side definitions of the API contracts.

> **Why use Repositories on the Client?**
> The Blazor components need data. If a component makes `HttpClient` calls directly, it becomes tightly coupled to HTTP verbs, URLs, and JSON serialization. By creating client-side Repositories (like `IProductRepository`), the UI components can simply call `await ProductRepo.GetProductsAsync()`. This keeps the UI code clean and makes it easier to change API routes later.

---

## 3. Data Flow Between Projects

How does a request travel from the user's browser to the database?

```mermaid
sequenceDiagram
    participant User
    participant BlazorPage as Blazor Page (Client)
    participant ClientRepo as Repository (Client)
    participant API as Controller (Backend)
    participant EF as AppDbContext (Backend)
    participant DB as SQL Server
    
    User->>BlazorPage: Clicks "Load Products"
    BlazorPage->>ClientRepo: GetProductsAsync()
    ClientRepo->>API: HTTP GET /api/products
    API->>EF: context.Products.ToListAsync()
    EF->>DB: SELECT * FROM Products
    DB-->>EF: Relational Data
    EF-->>API: Entity Objects
    API-->>ClientRepo: JSON (DTOs)
    ClientRepo-->>BlazorPage: C# Objects (DTOs)
    BlazorPage-->>User: Renders UI
```

### Where does Shared Code live?
**It doesn't.** MediSource intentionally duplicates DTOs (Data Transfer Objects) between the API and the Client. 
- The API has `MediSource.Api/DTOs/`
- The Client has `MediSource.Client/Repositories/Models/`

> **Why not use a Shared Project?**
> A shared class library forces the frontend and backend to deploy and update together. By duplicating the DTOs, the two projects remain completely decoupled. The API can change its internal model, and as long as the JSON contract remains the same, the Client doesn't break. 

---

## 4. Key Architectural Decisions & Patterns

### Entity Framework Core (Code-First)
The database schema is generated from the C# Entity classes in `MediSource.Api/Models`. 
- **Where it lives**: `Data/AppDbContext.cs`.
- **Why**: Allows developers to manage the database schema entirely in C# using Migrations, avoiding the need to write raw SQL.

### Dependency Injection (DI)
Both ASP.NET Core and Blazor rely heavily on Dependency Injection.
- **Backend DI**: Configured in `MediSource.Api/Program.cs`. Used to inject `AppDbContext`, `IEmailService`, etc., into Controllers.
- **Frontend DI**: Configured in `MediSource.Client/Program.cs`. Used to inject Repositories and `HttpClient` into Blazor Pages.
- **Why**: Promotes loose coupling. Components and Controllers ask for an interface (like `IProductRepository`) rather than instantiating the concrete class themselves.

### JSON Web Tokens (JWT) for Authentication
MediSource uses stateless JWT authentication.
- **Flow**: The API issues a token. The Client stores it in LocalStorage and attaches it to every subsequent HTTP request.
- **Why**: Because the API is a RESTful service, it shouldn't hold session state. JWTs allow the API to verify the user mathematically without looking up a session in the database.

### SignalR for Real-Time Communication
The Messages feature uses SignalR (`ChatHub.cs`).
- **Why**: HTTP is request-response. For a chat application, the server needs to push messages to the client. SignalR enables WebSockets to keep a persistent connection open.

---

## 5. Summary

- **UI Logic**: Lives in `MediSource.Client/Pages` and `MediSource.Client/Components`.
- **API Calling Logic**: Lives in `MediSource.Client/Repositories`.
- **Business Logic & Validation**: Lives in `MediSource.Api/Controllers`.
- **Database Access**: Lives in `MediSource.Api/Controllers` via `AppDbContext`.

Now that you understand the big picture, head over to `Getting-Started.md` to learn how to build and run the solution locally.
