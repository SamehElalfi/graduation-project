# Categories Feature

## Feature Overview

The Categories feature is a foundational administrative module that allows the platform to organize products.

- **What problem it solves**: It provides a fixed, managed list of categories (e.g., "Equipment", "Diagnostics") that Sellers must choose from when listing a product.
- **Where it appears in the UI**: 
  - Admin: `ManageCategories.razor` (located at `/admin/categories`).
  - Buyers/Sellers: Categories are displayed as filters on the Home page and as dropdowns on the Product Creation page.
- **Which roles can access it**: 
  - **Admin**: Full CRUD (Create, Read, Update, Delete) access.
  - **Buyer / Seller**: Read-only access (they can fetch the list, but cannot modify it).

---

## Business Flow

**Admin Creating a Category:**
1. The Admin navigates to `/admin/categories`.
2. The UI calls the API to load all existing categories.
3. The Admin types a new category name (e.g., "Orthopedics") into the text box and clicks "Add".
4. The Blazor page calls the API with the new name.
5. The API verifies the name isn't a duplicate.
6. The API saves it to the database.
7. The UI refreshes the list to show the newly added category.

---

## End-to-End Technical Flow

```mermaid
sequenceDiagram
    participant Admin
    participant ManageCategories.razor
    participant CategoryRepository
    participant CategoriesController
    participant DbContext
    participant Database

    Admin->>ManageCategories.razor: Clicks "Add Category"
    ManageCategories.razor->>CategoryRepository: CreateCategoryAsync("Orthopedics")
    CategoryRepository->>CategoriesController: POST /api/categories
    CategoriesController->>DbContext: AnyAsync(c => c.Name == request.Name)
    DbContext-->>CategoriesController: false (No duplicate)
    CategoriesController->>DbContext: Categories.Add(new Category)
    DbContext->>Database: INSERT INTO Categories
    Database-->>DbContext: Success
    CategoriesController-->>CategoryRepository: 201 Created
    CategoryRepository-->>ManageCategories.razor: true
    ManageCategories.razor->>CategoryRepository: GetCategoriesAsync()
    CategoryRepository-->>ManageCategories.razor: Updated List
    ManageCategories.razor-->>Admin: Table Re-renders
```

---

## Database

### Tables Involved
- `Categories`: Contains `Id` (Guid) and `Name` (String).

### Constraints & Indexes
- **Unique Index**: The database enforces a unique constraint on the `Name` column. `DbInitializer.cs` and `AppDbContext.cs` configure this using `builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();`.
- **Foreign Key Prevention**: A Category cannot be deleted if there are `Products` linked to it. The controller explicitly checks this.

---

## Backend

### 1. Entities
**`Models/Category.cs`**
- **Purpose**: The C# representation of the SQL table.

### 2. DTOs
**`DTOs/CategoryDtos.cs`**
- `CategoryResponse(Guid Id, string Name)`
- `CreateCategoryRequest(string Name)`
- `UpdateCategoryRequest(string Name)`
- **Why?**: Again, we don't expose the EF Core Entity directly. The DTOs define the strict JSON contract.

### 3. API Controller
**`Controllers/CategoriesController.cs`**
- **Purpose**: The HTTP interface for the feature.
- **Endpoints**:
  - `GET /api/categories`: Unrestricted.
  - `POST /api/categories`: Protected by `[Authorize(Roles = "Admin")]`.
  - `PUT /api/categories/{id}`: Protected by Admin role. Checks for duplicates before renaming.
  - `DELETE /api/categories/{id}`: Protected by Admin role.
- **Why isn't Delete Behavior Cascade?** If an admin deletes the "Equipment" category, we do not want to automatically delete 500 equipment products! The API explicitly checks `if (await _context.Products.AnyAsync(p => p.CategoryId == id))` and returns a Conflict (409) if products exist.

---

## Frontend

### 1. Pages
**`Pages/Admin/Categories/ManageCategories.razor`**
- **Purpose**: The Admin dashboard for managing categories.
- **Features**: Includes a list view, an "Add" form, and inline "Edit" / "Delete" buttons for each row.
- **Why is it in the Admin folder?** To keep role-restricted pages organized. The page itself likely has an `@attribute [Authorize(Roles = "Admin")]` directive at the top, preventing non-admins from even loading the component.

### 2. API Client (Repository)
**`Repositories/CategoryRepository.cs`**
- **Purpose**: Wraps the `HttpClient` to abstract the API calls.
- **Dependency Injection**: Registered as `Scoped` in `Program.cs`.

### UI Data Flow
1. **Page Load**: `OnInitializedAsync()` calls `CategoryRepository.GetCategoriesAsync()`.
2. **State**: Stores the result in a private `List<CategoryResponse> _categories`.
3. **Render**: A `<foreach>` loop iterates over `_categories` to render HTML table rows.

---

## Dependency Graph

```text
ManageCategories.razor
      │ (Injects)
      ▼
ICategoryRepository
      │ (Injects)
      ▼
HttpClient
      │ (HTTP REST)
      ▼
CategoriesController
      │ (Injects)
      ▼
AppDbContext
      │ 
      ▼
SQL Server (Categories Table)
```

---

## File Reference

### Backend
- `Controllers/CategoriesController.cs`: The endpoints.
- `Models/Category.cs`: The Entity.
- `DTOs/CategoryDtos.cs`: The DTOs.

### Frontend
- `Pages/Admin/Categories/ManageCategories.razor`: The Admin UI.
- `Pages/Admin/Categories/ManageCategories.razor.cs`: The C# code-behind for the UI.
- `Repositories/CategoryRepository.cs`: The HTTP client wrapper.

---

## Detailed Class Reference

| Class | Purpose | Dependencies | Used By |
|-------|---------|--------------|---------|
| `CategoriesController` | Handles HTTP requests for Categories | `AppDbContext` | Admin Pages, Product Forms |
| `Category` | Database schema for Categories | None | `AppDbContext`, `Product` Entity |
| `CategoryRepository` | Blazor API Client | `HttpClient` | `ManageCategories.razor`, Product Creation Pages |

---

## Cross-References

- **[Products.md](Products.md)**: Every product must belong to a Category. The Product creation form heavily relies on `GET /api/categories`.
