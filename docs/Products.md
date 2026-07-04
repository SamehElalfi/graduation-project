# Products Feature

## Feature Overview

The Products feature is the core of the MediSource marketplace. It handles everything related to creating, listing, searching, and viewing medical products.

- **What problem it solves**: It allows Sellers to list items for sale, and Buyers to find items they want to purchase.
- **Where it appears in the UI**: 
  - **Home Page (`/`)**: Displays all products with advanced filtering and search.
  - **Product Detail (`/products/{id}`)**: Shows the full details, ratings, and attached resources of a specific product.
  - **Seller Dashboard (`/seller/products`)**: A private management screen where sellers can create, edit, and delete their own listings.
- **Which roles can access it**: 
  - Searching and viewing: **Everyone** (Anonymous, Buyers, Sellers, Admins).
  - Creating, Updating, Deleting: **Sellers** (only their own products) and **Admins** (any product).

---

## Business Flow

**Buyer Searching for a Product:**
1. User opens the Home page.
2. The UI calls `GET /api/products` and displays a grid of items.
3. User types "Stethoscope" in the search bar and sets "Condition" to "New".
4. The UI calls `GET /api/products?search=Stethoscope&condition=New`.
5. The API filters the database using LINQ and returns only matching products.
6. The UI re-renders the grid.

**Seller Creating a Product:**
1. Logged-in Seller goes to "My Products" (`/seller/products`).
2. Fills out the form (Title, Price, Stock, Category).
3. Chooses to **Upload an Image**.
4. The browser selects a file.
5. On submit, the UI first calls `POST /api/products/upload-image` with the file.
6. The API sends the file to **Appwrite Cloud Storage** and returns a URL.
7. The UI then calls `POST /api/products` with the product details and the new Appwrite URL.
8. The database saves the product, and it becomes instantly visible to buyers.

---

## End-to-End Technical Flow (Image Upload + Create)

```mermaid
sequenceDiagram
    participant Seller
    participant MyProducts.razor
    participant ProductRepository
    participant ProductsController
    participant AppwriteStorage
    participant DbContext
    participant Database

    Seller->>MyProducts.razor: Fill form & select image, click Save
    MyProducts.razor->>ProductRepository: UploadImageAsync(file)
    ProductRepository->>ProductsController: POST /api/products/upload-image (MultipartForm)
    ProductsController->>AppwriteStorage: UploadFileAsync(file)
    AppwriteStorage-->>ProductsController: File ID
    ProductsController->>AppwriteStorage: GetViewUrl(fileId)
    AppwriteStorage-->>ProductsController: https://cloud.appwrite.io/...
    ProductsController-->>ProductRepository: URL String
    ProductRepository-->>MyProducts.razor: URL String
    
    MyProducts.razor->>ProductRepository: CreateProductAsync(DTO with URL)
    ProductRepository->>ProductsController: POST /api/products (JSON)
    ProductsController->>ProductsController: Extract UserId from JWT
    ProductsController->>DbContext: Products.Add(new Product)
    DbContext->>Database: INSERT INTO Products
    Database-->>DbContext: Success
    ProductsController-->>ProductRepository: 201 Created
    ProductRepository-->>MyProducts.razor: Success
    MyProducts.razor-->>Seller: Table Re-renders
```

---

## Database

### Tables Involved
- `Products`: The main table.
- `Categories`: Joined to fetch the category name.
- `AspNetUsers`: Joined to fetch the Seller's name (`SellerId` foreign key).
- `Ratings`: Joined to calculate average star ratings dynamically.

### Indexes and Relationships
- **Foreign Keys**: `CategoryId` and `SellerId` are required.
- **Cascade Deletes**: If a `Product` is deleted, its related `Ratings` are automatically deleted (`OnDelete(DeleteBehavior.Cascade)` defined in `AppDbContext.cs`).

---

## Backend

### 1. Entities
**`Models/Product.cs`**
- Includes standard properties (`Title`, `Price`, `Stock`).
- Uses an `enum` for `Condition` (`New`, `Used`).
- Includes Navigation Properties (`Category`, `Seller`, `Resources`, `Ratings`) which EF Core uses to load related data.

### 2. DTOs
**`DTOs/ProductDtos.cs`**
- `ProductResponse`: A flattened summary used for grids. Notice it includes `CategoryName`, `SellerFullName`, and `AverageRating`. This flattens the relational database so the Blazor UI doesn't have to navigate deep object graphs.
- `ProductDetailResponse`: Includes everything in `ProductResponse`, plus a list of `ResourceResponse` objects (PDFs and links attached to the product).

### 3. API Controller
**`Controllers/ProductsController.cs`**
- **Querying**: The `GetProducts` method heavily utilizes `IQueryable` to build SQL dynamically. It only applies `.Where()` filters if the query parameters are provided.
- **Why no Repository Layer?** The controller injects `AppDbContext` directly. Because the filtering logic is tightly coupled to HTTP query string parameters, adding an intermediate `IProductService` would just result in passing 5 optional parameters down another layer with no real benefit. 
- **Security Check**: In `UpdateProduct` and `DeleteProduct`, it verifies ownership:
  ```csharp
  if (product.SellerId != userId.Value && userRole != "Admin") return Forbid();
  ```
  This prevents a malicious seller from modifying another seller's product.

### 4. Cloud Storage Integration
**`Services/AppwriteStorageService.cs`**
- Injected into the controller.
- **Why?** Storing images as `byte[]` in a PostgreSQL database drastically inflates the database size and slows down backups. Appwrite provides scalable object storage (like AWS S3).

---

## Frontend

### 1. Pages
**`Pages/Home.razor`**
- **Purpose**: The main search interface.
- **Architecture**: Uses `InputText`, `InputSelect`, and `InputNumber` bound to a search model. A `Timer` handles debouncing (waiting until the user stops typing before calling the API) to avoid spamming the backend.

**`Pages/Seller/MyProducts.razor`**
- **Purpose**: Seller dashboard.
- **Architecture**: Contains an `EditForm` for creation/updating, and an HTML `table` for listing. It uses conditional rendering to swap between "Add Product" and "Edit Product" modes without leaving the page.
- **Child Components**: Uses `<ResourcePanel>` inside the table row when a seller clicks "Attachments".

**`Pages/Products/ProductDetail.razor`**
- **Purpose**: Displays full product data.
- **Architecture**: Fetches `ProductDetailResponse` via ID passed in the route URL (`@page "/product/{id}"`).

### 2. API Client (Repository)
**`Repositories/ProductRepository.cs`**
- **Purpose**: Wraps `HttpClient`.
- **Query String Helper**: Uses `HttpUtility.ParseQueryString()` to dynamically build the `?search=...&condition=...` URL based on which filters the user applied.

---

## Detailed Class Reference

| Class | Purpose | Dependencies | Used By |
|-------|---------|--------------|---------|
| `ProductsController` | Exposes Product endpoints | `AppDbContext`, `IAppwriteStorageService` | Blazor App |
| `Product` | DB Entity | None | `AppDbContext` |
| `AppwriteStorageService` | Uploads images | `HttpClient` | `ProductsController` |
| `ProductRepository` | Blazor API Client | `HttpClient` | `Home.razor`, `MyProducts.razor`, `ProductDetail.razor` |

---

## Cross-References

- **[Categories.md](Categories.md)**: Product creation requires fetching the active list of categories.
- **[Resources.md](Resources.md)**: Sellers can attach external links and PDF manuals to their products via the `ResourcePanel`.
- **[Ratings.md](Ratings.md)**: Product ratings are calculated on-the-fly when fetching `GET /api/products/{id}`.

---

## Glossary of Concepts

- **IQueryable / LINQ to Entities**: A C# feature that allows writing queries in C# syntax that Entity Framework translates into optimized SQL. The SQL isn't executed until `.ToListAsync()` is called.
- **MultipartFormDataContent**: The HTTP standard format for sending files (like images) over the network, as opposed to JSON. Used in `ProductRepository.UploadImageAsync`.
- **Debouncing**: A frontend technique used on the Home page search bar to delay the API call by a few hundred milliseconds, ensuring we don't query the database for every single keystroke.
