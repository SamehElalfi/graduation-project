# Resources Feature

## Feature Overview

The Resources feature allows Sellers to enrich their product listings by attaching supplementary materials, such as user manuals, warranty documents, or links to manufacturer websites.

- **What problem it solves**: Products often require extensive documentation (PDFs) or external context (Links). Instead of cramming this into the product description, sellers can attach structured resources.
- **Where it appears in the UI**: 
  - **Seller View**: A collapsible `<ResourcePanel>` nested inside the "My Products" table (`/seller/products`).
  - **Buyer View**: Rendered as download links or clickable buttons on the `ProductDetail.razor` page.
- **Which roles can access it**: 
  - Viewing: **Everyone**.
  - Creating/Deleting: **Sellers** (only for their own products) and **Admins**.

---

## Business Flow

**Seller Uploading a PDF Manual:**
1. Logged-in Seller goes to "My Products".
2. Clicks "Attachments" on one of their existing listings.
3. The row expands, revealing the `<ResourcePanel>`.
4. Seller selects "Upload PDF", chooses a file from their computer, and clicks "Add".
5. The UI sends the file via a multipart form to the backend.
6. The backend uploads the file to **Appwrite Cloud Storage**.
7. The backend receives the public URL from Appwrite, saves it to the SQL database as a `Resource`, and returns it.
8. The UI updates to show the new attachment.

---

## End-to-End Technical Flow (File Upload)

```mermaid
sequenceDiagram
    participant Seller
    participant ResourcePanel.razor
    participant ResourceRepository
    participant ResourcesController
    participant AppwriteStorage
    participant DbContext
    participant Database

    Seller->>ResourcePanel.razor: Selects PDF and clicks "Add"
    ResourcePanel.razor->>ResourceRepository: UploadResourceAsync(productId, file)
    ResourceRepository->>ResourcesController: POST /api/resources/upload (Multipart)
    ResourcesController->>DbContext: Check if Seller owns Product
    DbContext-->>ResourcesController: Ownership verified
    ResourcesController->>AppwriteStorage: UploadFileAsync(file)
    AppwriteStorage-->>ResourcesController: File ID
    ResourcesController->>AppwriteStorage: GetViewUrl(fileId)
    AppwriteStorage-->>ResourcesController: https://cloud.appwrite.io/...
    ResourcesController->>DbContext: Resources.Add(new Resource { Url })
    DbContext->>Database: INSERT INTO Resources
    Database-->>DbContext: Success
    ResourcesController-->>ResourceRepository: ResourceResponse DTO
    ResourceRepository-->>ResourcePanel.razor: Update list
    ResourcePanel.razor-->>Seller: Shows new attachment
```

---

## Database

### Tables Involved
- `Resources`: Contains `Id`, `Type` (Enum: Pdf, Link), `Url`, and `ProductId`.

### Constraints
- **Foreign Key**: `ProductId` maps to the `Products` table.
- **Cascade Delete**: Defined in EF Core, if a Product is deleted, all its associated Resources in the SQL database are automatically deleted. *(Note: The actual file in Appwrite is NOT deleted if the Product is deleted—only if the Resource is deleted individually via the API. This is a known architectural trade-off).*

---

## Backend

### 1. Entities
**`Models/Resource.cs`**
- Uses an `enum` for `ResourceType` (`Pdf`, `Link`).

### 2. DTOs
**`DTOs/ResourceDtos.cs`**
- `ResourceResponse`: Contains `Id, Type, Url, ProductId`.
- `CreateResourceRequest`: Used for attaching external links (does not contain a file).

### 3. API Controller
**`Controllers/ResourcesController.cs`**
- **Security Check**: Every mutation checks `if (product.SellerId != userId.Value && userRole != "Admin") return Forbid();` to ensure sellers can't attach files to competitors' products.
- **Storage Cleanup**: When `DELETE /api/resources/{id}` is called, the controller parses the URL. If it looks like an Appwrite URL (`/storage/buckets/`), it extracts the File ID and actively calls `_appwriteStorage.DeleteFileAsync(idPart)` to keep cloud storage clean.

### 4. Cloud Storage Integration
**`Services/AppwriteStorageService.cs`**
- Just like the Products feature, Appwrite is used so PDFs aren't stored in the relational database.

---

## Frontend

### 1. Components
**`Components/ResourcePanel.razor`**
- **Purpose**: A reusable component designed to be embedded inside other pages.
- **Parameters**: Accepts a `ProductId`.
- **Flow**: On load, it fetches existing resources for that product. It provides a toggle switch between adding a "Link" and uploading a "PDF".

### 2. API Client (Repository)
**`Repositories/ResourceRepository.cs`**
- Contains two distinct creation methods:
  - `CreateResourceAsync`: Sends JSON for standard links.
  - `UploadResourceAsync`: Sends `MultipartFormDataContent` for PDFs.

---

## Detailed Class Reference

| Class | Purpose | Dependencies | Used By |
|-------|---------|--------------|---------|
| `ResourcesController` | HTTP endpoints for attachments | `AppDbContext`, `IAppwriteStorageService` | Blazor Client |
| `Resource` | Database entity | None | `AppDbContext`, `Product` |
| `ResourcePanel` | Reusable UI component | `IResourceRepository` | `MyProducts.razor` |

---

## Cross-References

- **[Products.md](Products.md)**: Resources are heavily tied to products. A Resource cannot exist without a parent Product.

---

## Glossary of Concepts

- **Multipart Form Data**: Unlike JSON, which is text-based, multipart is a standard way to send binary data (like a PDF file) alongside text data in a single HTTP request.
