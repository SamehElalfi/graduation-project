# Ratings Feature

## Feature Overview

The Ratings feature provides a trust and reputation system for the marketplace. It allows buyers to review products they have purchased, which in turn builds a reputation score for both the Product and the Seller.

- **What problem it solves**: In a marketplace, buyers need to trust sellers. Ratings provide social proof and hold sellers accountable for the quality of their items.
- **Where it appears in the UI**: 
  - **Product List (`Home.razor`)**: Shows the aggregate star rating for each product.
  - **Product Detail (`ProductDetail.razor`)**: Shows individual reviews, the aggregate score, and the UI form to submit a new review.
- **Which roles can access it**: 
  - Viewing: **Everyone**.
  - Submitting: **Buyers** (with strict conditions).

---

## Business Rules for Rating

To prevent review manipulation (fake reviews), the API enforces strict rules before a rating is accepted:
1. The user must be authenticated with the `Buyer` role.
2. The buyer must have actually purchased the product. The API checks the `OrderItems` table to verify this.
3. The order containing the product must be marked as `Confirmed` by the seller. (You cannot rate an item that is still `Pending` or was `Cancelled`).
4. A buyer can only rate a specific product **once**.

---

## End-to-End Technical Flow (Submitting a Rating)

```mermaid
sequenceDiagram
    participant Buyer
    participant ProductDetail.razor
    participant RatingRepository
    participant RatingsController
    participant DbContext
    participant Database

    Buyer->>ProductDetail.razor: Selects 5 Stars, types "Great!", clicks Submit
    ProductDetail.razor->>RatingRepository: SubmitRatingAsync(productId, 5, "Great!")
    RatingRepository->>RatingsController: POST /api/ratings
    RatingsController->>DbContext: AnyAsync(oi => oi.ProductId == X && oi.Order.BuyerId == Me && oi.Order.Status == Confirmed)
    DbContext-->>RatingsController: true (Purchase verified)
    RatingsController->>DbContext: AnyAsync(r => r.ProductId == X && r.ReviewerId == Me)
    DbContext-->>RatingsController: false (Not rated yet)
    RatingsController->>DbContext: Ratings.Add(new Rating)
    DbContext->>Database: INSERT INTO Ratings
    Database-->>DbContext: Success
    RatingsController-->>RatingRepository: 200 OK
    RatingRepository-->>ProductDetail.razor: Success
    ProductDetail.razor->>RatingRepository: GetProductRatingsAsync(productId)
    RatingRepository-->>ProductDetail.razor: Updated Reviews List
    ProductDetail.razor-->>Buyer: UI updates to show new review
```

---

## Database

### Tables Involved
- `Ratings`: Stores `ProductId`, `ReviewerId` (Buyer), `SellerId` (denormalized for faster querying), `Stars` (1-5), `Comment`, and `CreatedAt`.

### Why denormalize `SellerId` into the `Ratings` table?
A rating is technically tied to a `Product`. To find a seller's overall rating, the query would normally look like: *Join Ratings -> Join Products -> Group by SellerId*. 
By saving the `SellerId` directly on the `Rating` row at the time of creation, the API can fetch `GET /api/ratings/seller/{id}` significantly faster using a simple `GROUP BY`.

---

## Backend

### 1. Entities
**`Models/Rating.cs`**
- Represents the database schema.
- Includes a constraint check (enforced via application logic in the controller) that `Stars` must be between 1 and 5.

### 2. DTOs
**`DTOs/RatingDtos.cs`**
- `SubmitRatingRequest`: Contains `ProductId`, `Stars`, and `Comment`.
- `ProductRatingsResponse`: A complex DTO containing:
  - `AverageStars`: Calculated dynamically on the server.
  - `TotalRatings`: The count.
  - `CanRate`: A boolean indicating if the current user is allowed to show the "Write a Review" form.
  - `HasRated`: A boolean preventing the UI from showing the form twice.
  - `Reviews`: A list of the actual comments.

### 3. API Controller
**`Controllers/RatingsController.cs`**
- **Security Check**: The logic determining `CanRate` is heavily tied to the `OrderItems` table. It ensures that UI and API logic are synchronized.
- **Aggregation**: The average calculations (`ratings.Average(r => r.Stars)`) happen in C# memory (`LINQ to Objects`) after fetching the reviews for a product, because the list of reviews is already needed for the HTTP response. However, for Seller ratings (`GetSellerRatings`), the average is calculated in SQL using `LINQ to Entities` because the individual reviews aren't needed, only the math.

---

## Frontend

### 1. Pages
**`Pages/Products/ProductDetail.razor`**
- **Flow**:
  1. On load, it fetches `GetProductRatingsAsync()`.
  2. It displays the `AverageStars` at the top of the page.
  3. It iterates through the `Reviews` list at the bottom.
  4. If `response.CanRate == true && response.HasRated == false`, it renders the `<textarea>` and Star selection dropdown.
  5. On submit, it posts the review and immediately re-fetches the ratings to update the page.

### 2. API Client (Repository)
**`Repositories/RatingRepository.cs`**
- Wraps the HTTP calls for `RatingsController`.

---

## Detailed Class Reference

| Class | Purpose | Dependencies | Used By |
|-------|---------|--------------|---------|
| `RatingsController` | HTTP endpoints for reviews | `AppDbContext` | Blazor Client |
| `Rating` | Database schema for reviews | `Product`, `AppUser` | `AppDbContext` |
| `RatingRepository` | Blazor API Client | `HttpClient` | `ProductDetail.razor` |

---

## Cross-References

- **[Orders.md](Orders.md)**: The rating system is completely dependent on the Order system. You cannot rate without a Confirmed Order.
- **[Products.md](Products.md)**: The average rating is calculated and included inside the `ProductResponse` DTO so that the Home page can display stars on the product cards without making separate API calls.
