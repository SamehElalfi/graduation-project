# MediSource Project Documentation

Welcome to the **MediSource** documentation hub! 

MediSource is a modern, real-time marketplace built for the pharmaceutical and medical equipment industry. It connects Buyers and Sellers, allowing for the secure listing, purchasing, and reviewing of medical goods, complete with real-time chat and AI-powered product guidance.

---

## High-Level Architecture Diagram

```mermaid
graph TD
    subgraph Client [MediSource.Client]
        UI[Blazor WebAssembly UI]
        Repos[Client Repositories]
        State[Auth State Provider]
    end

    subgraph Backend [MediSource.Api]
        API[ASP.NET Core Controllers]
        Hub[SignalR Chat Hub]
        EF[Entity Framework Core]
    end

    subgraph External Services
        DB[(PostgreSQL)]
        Appwrite[Appwrite Cloud Storage]
        Brevo[Brevo Email Service]
        LLM[OpenRouter AI Gateway]
    end

    UI --> |Injects| Repos
    UI --> |Reads JWT| State
    Repos --> |HTTP REST| API
    UI --> |WebSockets| Hub
    API --> |CRUD| EF
    EF --> |SQL| DB
    API --> |Uploads| Appwrite
    API --> |Sends Mail| Brevo
    API --> |Generates Guidance| LLM
```

---

## Solution Structure

The repository is divided into two decoupled projects:

1. **`MediSource.Api`**: The backend. It owns the database schema, business rules, authentication logic, and external integrations. It exposes a REST API and a SignalR Hub.
2. **`MediSource.Client`**: The frontend. A Single Page Application (SPA) built with Blazor WebAssembly that runs entirely in the user's browser. It communicates with the backend via HTTP.

> **Note:** There are no shared class libraries. Data Transfer Objects (DTOs) are explicitly duplicated between the backend and frontend to ensure total decoupling.

---

## Documentation Learning Path

If you are a new developer joining the team, please read the documentation in the following order. It is designed to take you from a high-level understanding of the system down into the intricate details of individual features.

### Step 1: The Foundation
Before writing any code, you need to understand how the application is built and how to run it on your machine.
1. **[Architecture Overview](Architecture.md)**: Explains the Client-Server split and why decisions were made.
2. **[Startup Flow](Startup-Flow.md)**: Traces the exact path of execution when the application boots up.
3. **[Getting Started](Getting-Started.md)**: A guide to setting up your local environment, secrets, and database migrations.

### Step 2: Core Features
These features form the backbone of the application. You must understand them before touching the business logic.
4. **[Authentication](Authentication.md)**: How users log in, JWTs, Claims, and Identity.
5. **[Users](Users.md)**: How the user profile works.

### Step 3: E-Commerce Features
This is where the money is made. These modules handle the actual marketplace functionality.
6. **[Categories](Categories.md)**: How Admins manage the taxonomy.
7. **[Products](Products.md)**: How Sellers list items, and how images are uploaded to Appwrite.
8. **[Resources](Resources.md)**: How PDFs and Links are attached to products.
9. **[Orders](Orders.md)**: The transactional flow of buying items and managing stock.

### Step 4: Social & Engagement Features
These features keep users on the platform and build trust.
10. **[Ratings](Ratings.md)**: The strict review system requiring verified purchases.
11. **[Messages](Messages.md)**: The hybrid REST + SignalR real-time chat system.
12. **[AI Guidance](AI.md)**: How OpenRouter is used to generate product safety guides while protecting against prompt injection.

---

## Contributing

When adding new features:
1. Always create DTOs for the API boundaries. Never expose Entity Framework models directly to the web.
2. Ensure you add your client-side `HttpClient` logic inside a new Repository (e.g., `NewFeatureRepository.cs`) rather than calling HTTP directly from Blazor components.
3. Create a new markdown file in this `docs` folder explaining your feature's technical flow, and add a link to it in this README.
