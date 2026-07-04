# Orders Feature

## Feature Overview

The Orders feature manages the lifecycle of a purchase, from a Buyer placing an order to a Seller confirming or fulfilling it.

- **What problem it solves**: It facilitates e-commerce transactions, ensuring that buyers can purchase goods, sellers are notified, and inventory (stock) is accurately decremented.
- **Where it appears in the UI**: 
  - **Buyer**: "Buy Now" button on the `ProductDetail.razor` page.
  - **Buyer Dashboard**: `MyOrders.razor` (`/buyer/orders`) and `OrderDetail.razor` (`/buyer/orders/{id}`).
  - **Seller Dashboard**: `SellerOrders.razor` (`/seller/orders`).
- **Which roles can access it**: 
  - **Buyers**: Can place orders, view their own order history, and cancel *Pending* orders.
  - **Sellers**: Can view orders containing their products and confirm *Pending* orders.
  - **Admins**: Can view and manage all orders.

---

## Business Flow

**Buyer Placing an Order:**
1. A Buyer navigates to a product page (`/products/{id}`).
2. The Buyer selects a quantity and clicks "Order Now".
3. The UI sends a request to `POST /api/orders`.
4. The API checks if there is enough stock available.
5. The API deducts the requested quantity from the product's stock.
6. The API creates an `Order` with `Status = Pending` and creates an `OrderItem` capturing the price at that exact moment.
7. The UI redirects the Buyer to their Order History.

**Seller Fulfilling the Order:**
1. A Seller logs in and navigates to "Manage Orders".
2. They see the pending order from the Buyer.
3. The Seller prepares the item for shipping and clicks "Confirm".
4. The UI sends a request to `PUT /api/orders/{id}/confirm`.
5. The API changes the status to `Confirmed`.

---

## End-to-End Technical Flow (Order Cancellation)

```mermaid
sequenceDiagram
    participant Buyer
    participant OrderDetail.razor
    participant OrderRepository
    participant OrdersController
    participant DbContext
    participant Database

    Buyer->>OrderDetail.razor: Clicks "Cancel Order"
    OrderDetail.razor->>OrderRepository: CancelOrderAsync(orderId)
    OrderRepository->>OrdersController: PUT /api/orders/{id}/cancel
    OrdersController->>DbContext: Check if Buyer owns Order
    DbContext-->>OrdersController: Verified
    OrdersController->>OrdersController: Ensure Status == Pending
    OrdersController->>OrdersController: Change Status to Cancelled
    loop For each OrderItem
        OrdersController->>OrdersController: Product.Stock += Item.Quantity
    end
    OrdersController->>DbContext: SaveChangesAsync()
    DbContext->>Database: UPDATE Orders, UPDATE Products
    Database-->>DbContext: Success
    OrdersController-->>OrderRepository: 204 No Content
    OrderRepository-->>OrderDetail.razor: true
    OrderDetail.razor-->>Buyer: UI updates to show Cancelled
```

---

## Database

### Tables Involved
- `Orders`: Stores the `BuyerId`, `TotalAmount`, `Status`, and `CreatedAt`.
- `OrderItems`: A junction table that links an `Order` to one or more `Products`. It stores `Quantity` and `UnitPrice`.

### Why store `UnitPrice` in `OrderItems`?
Prices change over time. If a seller changes the price of a Stethoscope from $100 to $120 tomorrow, we do not want past orders to suddenly display $120. By copying the product's current price into the `OrderItem` at the exact moment of purchase, we create an immutable historical record.

---

## Backend

### 1. Entities
**`Models/Order.cs`**
- `Status`: Uses an `OrderStatus` enum (`Pending`, `Confirmed`, `Cancelled`, `Delivered`).
- `Items`: A collection of `OrderItem`.

### 2. DTOs
**`DTOs/OrderDtos.cs`**
- `PlaceOrderRequest`: Contains `ProductId` and `Quantity`.
- `OrderResponse`: A summary of the order for list views.
- `OrderDetailResponse`: Includes the full list of `OrderItemResponse`.
- `SellerOrderResponse`: A specialized DTO returned only to sellers. It filters the items so the seller *only sees their own products*. (If a buyer bought a stethoscope from Seller A and gloves from Seller B in the same order, Seller A's DTO will omit the gloves).

### 3. API Controller
**`Controllers/OrdersController.cs`**
- **Transactions & Concurrency**: Currently, the stock deduction (`product.Stock -= request.Quantity;`) relies on standard EF Core tracking. *Note for developers: In a high-traffic environment, this might require explicit optimistic concurrency tokens to prevent race conditions when two buyers purchase the last item simultaneously.*
- **Security Check**: The controller heavily restricts access. 
  - `GET /api/orders/me` only returns orders where `BuyerId == currentUser.Id`.
  - `GET /api/orders/{id}` explicitly blocks access if the user is not the buyer or an admin.

---

## Frontend

### 1. Pages
**`Pages/Buyer/MyOrders.razor`**
- **Purpose**: Displays a table of the buyer's order history.

**`Pages/Buyer/OrderDetail.razor`**
- **Purpose**: Displays the line items of a specific order. Includes the logic and button to Cancel the order if it is still `Pending`.

**`Pages/Seller/SellerOrders.razor`**
- **Purpose**: A dashboard for sellers to manage incoming orders. Includes the logic to Confirm orders.

### 2. API Client (Repository)
**`Repositories/OrderRepository.cs`**
- Wraps the `HttpClient` to communicate with the `OrdersController`.

---

## Detailed Class Reference

| Class | Purpose | Dependencies | Used By |
|-------|---------|--------------|---------|
| `OrdersController` | Handles HTTP requests for purchasing | `AppDbContext` | Blazor Client |
| `Order` | Database schema for the receipt | `AppUser`, `OrderItem` | `AppDbContext` |
| `OrderItem` | Database schema for the line items | `Product`, `Order` | `AppDbContext` |
| `OrderRepository` | Blazor API Client | `HttpClient` | Buyer and Seller Pages |

---

## Cross-References

- **[Products.md](Products.md)**: Orders heavily depend on Product stock. Placing an order decreases stock, cancelling restores it.
- **[Authentication.md](Authentication.md)**: Only `Buyer` roles can place orders. Only `Seller` roles can confirm them.

---

## Glossary of Concepts

- **Junction Table**: A database table used to map a many-to-many relationship. While `OrderItems` acts like a junction between `Orders` and `Products`, it also holds payload data (`Quantity`, `UnitPrice`).
- **Data Snapshotting**: The practice of copying relational data (like Price) into a transactional record so that future changes to the master record do not alter history.
