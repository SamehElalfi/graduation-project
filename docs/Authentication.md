# Authentication Feature

## Feature Overview

Authentication ensures that users are who they claim to be. In MediSource, this feature allows users to:
- Register a new account as a Buyer or Seller.
- Confirm their email address.
- Log in securely using an email and password.
- Reset their password if forgotten.

**Where it appears in the UI:** 
- The Login page (`/login`)
- The Registration page (`/register`)
- The Forgot Password / Reset Password pages.

**Who can access it:** 
- Unauthenticated (anonymous) users can access all auth pages. Once logged in, the `App.razor` router grants them access to restricted areas based on their role.

---

## Business Flow

From the user's perspective, logging in feels like this:

1. User opens the **Login page**.
2. Types their **email** and **password**.
3. Clicks **Log in**.
4. The frontend sends these credentials to the backend.
5. The backend checks the database to verify the password.
6. The backend generates a **secure digital badge** (a JWT token) and sends it back.
7. The browser saves this badge in Local Storage.
8. The UI updates (the sidebar changes, the user's name appears at the top).
9. The user is redirected to the Dashboard/Home page.

---

## Technical Concepts Explained

Before diving into the code, you need to understand these core concepts used in MediSource.

### 1. JSON Web Token (JWT)
A JWT is a secure, encoded string. Think of it like a digital hotel keycard. 
- **Why do we use it?** HTTP is stateless. The server forgets who you are the moment a request finishes. By issuing a JWT, the server gives the client a "keycard". The client sends this keycard with every future request. The server uses cryptography to verify the keycard wasn't forged, without needing to query the database every time.

### 2. Claims
A "Claim" is a piece of information inside the JWT. For example, "Role: Admin" or "Email: admin@medisource.com". The server trusts these claims because the JWT is cryptographically signed.

### 3. ASP.NET Core Identity
Identity is a built-in framework provided by Microsoft. 
- **Why do we use it?** Writing secure password hashing, email confirmation token generation, and account locking from scratch is dangerous. Identity handles all of this securely out-of-the-box.

---

## End-to-End Technical Flow

```mermaid
sequenceDiagram
    participant User
    participant Login.razor
    participant AuthRepository
    participant HttpClient
    participant AuthController
    participant UserManager (Identity)
    participant DbContext
    participant JWT Generator
    participant AuthStateProvider

    User->>Login.razor: Clicks Login
    Login.razor->>AuthRepository: LoginAsync(email, password)
    AuthRepository->>HttpClient: POST /api/auth/login
    HttpClient->>AuthController: JSON Payload
    AuthController->>UserManager: FindByEmailAsync()
    UserManager->>DbContext: Query Database
    DbContext-->>UserManager: AppUser Entity
    UserManager-->>AuthController: User found
    AuthController->>UserManager: CheckPasswordAsync()
    UserManager-->>AuthController: Password valid
    AuthController->>JWT Generator: Generate Token
    JWT Generator-->>AuthController: JWT String
    AuthController-->>HttpClient: 200 OK + JWT
    HttpClient-->>AuthRepository: AuthResponse DTO
    AuthRepository->>LocalStorage: Save JWT
    AuthRepository->>AuthStateProvider: NotifyUserAuthentication()
    AuthStateProvider-->>Login.razor: State Changed
    Login.razor-->>User: Redirect to Home
```

---

## Database

### Tables Involved
- `AspNetUsers`: Stores user accounts, hashed passwords, emails, and confirmation status.

**Why is it named `AspNetUsers` instead of `Users`?**
Because we are using ASP.NET Core Identity. When you inherit your `AppDbContext` from `IdentityDbContext`, Entity Framework automatically generates tables prefixed with `AspNet` specifically designed for security.

---

## Backend

### 1. Entities
**`Models/AppUser.cs`**
Inherits from `IdentityUser<Guid>`.
- **Purpose**: Represents a user in the database.
- **Why inherit?** By inheriting from `IdentityUser`, we get properties like `Email`, `PasswordHash`, and `EmailConfirmed` for free. We only added `FullName` and `Role`.

### 2. DbContext
**`Data/AppDbContext.cs`**
- Inherits from `IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>`.
- **Purpose**: Configures Entity Framework to handle Identity tables using `Guid` for primary keys instead of the default `string`.

### 3. DTOs
**`DTOs/AuthDtos.cs`**
- `LoginRequest`: Contains only what is needed to log in (`Email`, `Password`).
- `RegisterRequest`: Contains what is needed to sign up.
- **Why use DTOs?** We never expose the `AppUser` entity directly to the web. DTOs ensure we only accept and return exactly the data we intend, preventing over-posting attacks.

### 4. API Controller
**`Controllers/AuthController.cs`**
- **Purpose**: Exposes HTTP endpoints for authentication.
- **Key Endpoints**:
  - `POST /api/auth/register`: Creates a new user via `UserManager` and sends a confirmation email via `IEmailService`.
  - `POST /api/auth/login`: Validates credentials and returns a JWT.
  - `GET /api/auth/confirm-email`: Validates the token sent in the email.
  - `POST /api/auth/forgot-password` & `POST /api/auth/reset-password`: Handles password recovery.

### 5. Service Registration (Program.cs)
```csharp
builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(...)
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
```
- **Where**: `MediSource.Api/Program.cs`
- **Why**: Registers the Identity framework as a Scoped service, telling it to use our `AppDbContext` for storage.

```csharp
builder.Services.AddAuthentication(...)
    .AddJwtBearer(...)
```
- **Why**: Registers the JWT validation logic into the DI container so the middleware can use it to block unauthorized requests.

---

## Frontend

### 1. Pages & Components
**`Pages/Login/Login.razor`**
- **Purpose**: The UI for logging in.
- **Flow**: Binds user input to a local model. On submit, calls `AuthRepository.LoginAsync()`. If successful, calls `NavigationManager.NavigateTo("/")`.

**`Pages/Register/Register.razor`**
- **Purpose**: The UI for signing up. Validates input using DataAnnotations (e.g., `[Required]`, `[MinLength]`).

### 2. State Management
**`Providers/JwtAuthenticationStateProvider.cs`**
- **Purpose**: Tells Blazor whether the user is currently logged in.
- **How it works**: It overrides `GetAuthenticationStateAsync()`. It reads the JWT from Local Storage, decodes the Claims, and builds a `ClaimsPrincipal`.
- **Why it exists**: Blazor needs a centralized way to know the user's state so components like `<AuthorizeView>` can show/hide content.

### 3. API Client (Repository)
**`Repositories/AuthRepository.cs`**
- **Purpose**: Wraps `HttpClient` calls to the `AuthController`.
- **Why**: Keeps HTTP-specific logic (URLs, JSON serialization) out of the Razor components.
- **Post-Login Action**: Once it receives the JWT from the API, it saves it using `ILocalStorageService` and triggers `JwtAuthenticationStateProvider.NotifyUserAuthentication()`.

### 4. HTTP Interceptor
**`Http/JwtAuthorizationMessageHandler.cs`**
- **Purpose**: An HTTP interceptor (DelegatingHandler).
- **How it works**: Every time the frontend makes an API call, this class intercepts the request, grabs the JWT from local storage, and injects it into the `Authorization: Bearer <token>` header.
- **Why**: So developers don't have to manually attach the token to every single API request.

---

## Dependency Graph

```text
Login.razor
      │ (Injects)
      ▼
IAuthRepository (Client)
      │ (Injects)
      ▼
HttpClient
      │ (HTTP POST)
      ▼
AuthController (API)
      │ (Injects)
      ▼
UserManager<AppUser>
      │ (Injects)
      ▼
AppDbContext
      │ 
      ▼
PostgreSQL Database
```

---

## File Reference

### Backend
- `Controllers/AuthController.cs`: Handles HTTP requests for login/register.
- `Models/AppUser.cs`: The database entity representing a user.
- `DTOs/AuthDtos.cs`: Data shapes for requests and responses.
- `Program.cs`: Where Identity and JWT authentication are registered in Dependency Injection.

### Frontend
- `Pages/Login/Login.razor`: The UI page for logging in.
- `Pages/Register/Register.razor`: The UI page for creating an account.
- `Repositories/AuthRepository.cs`: The client-side service making HTTP calls to the backend.
- `Providers/JwtAuthenticationStateProvider.cs`: Manages Blazor's knowledge of the user's session.
- `Http/JwtAuthorizationMessageHandler.cs`: Automatically attaches the JWT to outgoing HTTP requests.

---

## Detailed Class Reference

| Class | Purpose | Dependencies | Used By |
|-------|---------|--------------|---------|
| `AuthController` | Exposes auth endpoints | `UserManager<AppUser>`, `IEmailService`, `IConfiguration` | Called via HTTP |
| `AppUser` | DB Entity for users | None | `AppDbContext`, `UserManager` |
| `AuthRepository` | Frontend API client | `HttpClient`, `ILocalStorageService`, `JwtAuthenticationStateProvider` | `Login.razor`, `Register.razor` |
| `JwtAuthenticationStateProvider` | Blazor Auth State | `ILocalStorageService` | Blazor Framework, `AuthRepository` |
| `JwtAuthorizationMessageHandler` | Attaches JWT to requests | `ILocalStorageService` | `HttpClient` (via DI) |

---

## Cross-References

This feature is the foundation of the application. It directly impacts:
- **[Users.md](Users.md)**: The current user profile relies on the claims inside the JWT generated here.
- **[Products.md](Products.md)**: Sellers cannot create products unless they are authenticated.

---

## Glossary of Concepts

- **Dependency Injection (DI)**: A system where ASP.NET provides classes with the tools they need (e.g., providing `AppDbContext` to a Controller) rather than the class creating them itself.
- **DTO (Data Transfer Object)**: A simple class used purely to carry data over the network, avoiding exposing internal database entities.
- **Identity Framework**: Microsoft's library for managing users, passwords, and roles securely.
- **LocalStorage**: A feature of web browsers that allows web apps to store data (like our JWT) securely on the user's hard drive so they stay logged in after refreshing the page.
