# Getting Started with MediSource

Welcome to the team! This guide will walk you through setting up your local development environment so you can run the MediSource application.

## Prerequisites

Before cloning the repository, ensure you have the following installed on your machine:

1. **.NET SDK 10.0**: Both the API and Blazor client target `net10.0`.
2. **PostgreSQL**: The API uses PostgreSQL for data storage. You can install it natively or run it via Docker:
   ```bash
   docker run --name medisource-db -e POSTGRES_PASSWORD=postgres -p 5432:5432 -d postgres
   ```
3. **IDE**: Visual Studio 2022, Rider, or VS Code with the C# Dev Kit extension.

---

## 1. Configuration & Secrets

Before running the API, you need to configure it. ASP.NET Core loads settings from `appsettings.json` and `appsettings.Development.json`. 

Navigate to `MediSource.Api/appsettings.json`. You will see placeholders for configurations. 

### Database Connection String
Ensure the `Default` connection string in `appsettings.json` points to your local PostgreSQL instance:
```json
"ConnectionStrings": {
  "Default": "Host=localhost;Database=medisource;Username=postgres;Password=postgres"
}
```

### Required Secrets
The application requires several secrets to function fully. In a real environment, you should use the [.NET Secret Manager](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets) to avoid committing keys to source control.

Run these commands inside the `MediSource.Api` folder:

```bash
dotnet user-secrets init

# 1. JWT Key (Must be at least 32 characters long)
dotnet user-secrets set "Jwt:Key" "YourSuperSecretLongKeyGeneratedRandomly123!"

# 2. Email Service (Brevo API Key for transactional emails)
dotnet user-secrets set "Email:ApiKey" "xkeysib-your-brevo-key-here"

# 3. AI Service (OpenRouter Key for AI chat)
dotnet user-secrets set "Ai:ApiKey" "sk-or-v1-your-openrouter-key"
```

> **What happens if I don't have API keys?**
> The application will still start and the database will seed, but features like User Registration (which sends a confirmation email) and the AI Chat widget will throw runtime exceptions when triggered.

---

## 2. Database Migrations

MediSource uses **Entity Framework Core (EF Core)** with the Code-First approach. 

The good news? **You don't need to run migrations manually on your first run.**

Look at `MediSource.Api/Program.cs`:
```csharp
using (var scope = app.Services.CreateScope())
{
    var dbContext = services.GetRequiredService<AppDbContext>();
    await DbInitializer.SeedAsync(dbContext, userManager);
}
```

If you look inside `DbInitializer.cs`, the very first line is:
```csharp
await context.Database.MigrateAsync();
```

This means that the moment the API starts, it will automatically create the PostgreSQL database, apply all migrations, and seed the demo accounts and products!

### Re-seeding the Database
If you mess up your local data and want to start fresh, simply drop the database using the EF CLI tools inside the `MediSource.Api` folder:
```bash
dotnet ef database drop --force
```
Then start the API again, and it will recreate and re-seed the database automatically.

---

## 3. Running the Solution

You need to run **both** the API and the Client simultaneously. 

### Running the Backend API
Open a terminal in the `MediSource.Api` directory and run:
```bash
dotnet run
```
By default, the API will run on `http://localhost:5000` and `https://localhost:7000`.

To view the interactive API documentation, navigate to:
- **http://localhost:5000/scalar/v1**

### Running the Blazor Frontend
Open a new terminal in the `MediSource.Client` directory and run:
```bash
dotnet run
```
By default, the Client will run on `http://localhost:5001` and `https://localhost:7001`.

Open `https://localhost:7001` in your browser. You should see the MediSource storefront.

---

## 4. Default Seeded Accounts

To test the application immediately, `DbInitializer.cs` creates three accounts. They share the same password format (`Role123!`).

| Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | admin@medisource.com | Admin123! |
| **Seller** | seller@medisource.com | Seller123! |
| **Buyer** | buyer@medisource.com | Buyer123! |

These accounts are pre-confirmed, meaning you can log in immediately without needing to verify your email.

---

## 5. Common Issues and Fixes

### Problem: "Failed to authenticate" or "Connection Refused"
- **Cause**: The Blazor Client cannot reach the API.
- **Fix**: Verify the API is actually running. Check `MediSource.Client/Program.cs` to ensure the `ApiBaseUrl` matches the port your API is listening on (default is `http://localhost:5000`).

### Problem: "Unable to connect to the database"
- **Cause**: PostgreSQL is not running, or the connection string is wrong.
- **Fix**: Check Docker or your local Postgres service. Ensure the password matches `appsettings.json`.

### Problem: Browser blocks login due to CORS
- **Cause**: Cross-Origin Resource Sharing is blocking the Client from talking to the API.
- **Fix**: Ensure the API is running on the exact port specified in the CORS policy inside `MediSource.Api/Program.cs` (`policy.WithOrigins("https://localhost:7001", "http://localhost:5001", ...)`). If you changed the Client's port, you must update the CORS policy.

---

## Next Steps

Now that you have the application running, it's time to understand how the features are built.

A great place to start is **Authentication.md**, which explains how users log in and how security is enforced across both projects.
