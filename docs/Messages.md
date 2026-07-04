# Messages Feature

## Feature Overview

The Messages feature provides a modern, real-time chat interface allowing Buyers and Sellers to communicate directly within the platform.

- **What problem it solves**: Buyers often have questions about products before purchasing, or need support after purchasing. This feature allows direct, private communication without exposing personal phone numbers or email addresses.
- **Where it appears in the UI**: 
  - **The Inbox (`/inbox`)**: A split-pane view resembling iMessage or WhatsApp. The left pane lists active conversations; the right pane displays the chat thread.
  - **Unread Badge**: Displayed in the top navigation bar (`MainLayout.razor`), showing the total number of unread messages.
- **Which roles can access it**: Any authenticated user.

---

## Architecture: REST + SignalR

This feature uses a hybrid approach:
1. **REST API**: Used to fetch historical data (e.g., loading past conversations when the page first opens) and to *send* new messages.
2. **SignalR (WebSockets)**: Used exclusively to *push* new messages to the recipient instantly, avoiding the need for the browser to constantly poll the server.

---

## Business Flow (Sending a Message)

1. User A opens the Inbox and selects User B from their contacts.
2. User A types a message and hits "Send".
3. The Blazor app sends an HTTP `POST /api/messages` to the `MessagesController`.
4. The controller saves the message to the SQL database.
5. The controller grabs the `IHubContext<ChatHub>` and broadcasts the message specifically to User B's SignalR group.
6. The controller returns a `201 Created` response to User A, and the UI updates User A's screen.
7. Meanwhile, User B's browser (if they are online) receives the SignalR event `ReceiveMessage`.
8. User B's browser updates the UI instantly, either appending the message to the open chat thread or incrementing the unread badge.

---

## End-to-End Technical Flow (Real-Time Push)

```mermaid
sequenceDiagram
    participant Sender (Blazor)
    participant MessagesController
    participant DbContext
    participant Database
    participant SignalR Hub
    participant Receiver (Blazor)

    Sender (Blazor)->>MessagesController: POST /api/messages { Body: "Hello" }
    MessagesController->>DbContext: Messages.Add(message)
    DbContext->>Database: INSERT INTO Messages
    Database-->>DbContext: Success
    MessagesController->>SignalR Hub: Clients.Group(ReceiverId).SendAsync("ReceiveMessage")
    SignalR Hub-->>Receiver (Blazor): Event: ReceiveMessage (JSON)
    Receiver (Blazor)->>Receiver (Blazor): Append to thread & Scroll to bottom
    MessagesController-->>Sender (Blazor): 201 Created
```

---

## Database

### Tables Involved
- `Messages`: Stores `SenderId`, `ReceiverId`, `Body`, `IsRead`, and `CreatedAt`.

### Querying Conversations
The database does not have a "Conversations" table. A conversation is dynamically calculated by grouping `Messages` by the other party's ID, and sorting by `CreatedAt` to find the latest message and calculate the unread count.

---

## Backend

### 1. Entities
**`Models/Message.cs`**
- Represents a single chat bubble. Includes navigation properties `Sender` and `Receiver` (both map to `AppUser`).

### 2. SignalR Hub
**`Hubs/ChatHub.cs`**
- **Purpose**: Manages WebSocket connections.
- **Group Management**: When a user connects (`OnConnectedAsync`), the Hub reads their User ID from the JWT token and adds their connection to a Group named after their User ID. This allows the server to send messages specifically to `Clients.Group(userId)` rather than looping through individual connection IDs (since a user might be logged in on both their phone and laptop simultaneously).

### 3. API Controller
**`Controllers/MessagesController.cs`**
- **`GetConversations()`**: Groups messages by contact and calculates unread badges.
- **`GetThread(contactId)`**: Fetches the chronological history between the current user and the contact. **Crucially, it marks received messages as `IsRead = true` upon fetching.**
- **`Send(request)`**: Saves to the database and then uses `IHubContext` to trigger the SignalR push.

---

## Frontend

### 1. Pages
**`Pages/Inbox/Inbox.razor`**
- **UI Architecture**: A classic two-pane layout. The left pane iterates over `conversations`. The right pane iterates over `thread`.
- **SignalR Connection**: In `OnInitializedAsync`, it uses `HubConnectionBuilder` to connect to `wss://localhost:5001/hubs/chat`.
- **JWT Authentication via SignalR**: Because WebSockets don't use standard HTTP Authorization headers, the `HubConnection` is configured with `opts.AccessTokenProvider = () => Task.FromResult(token);`. The backend middleware extracts this from the query string.

### 2. API Client (Repository)
**`Repositories/MessageRepository.cs`**
- Wraps the HTTP calls for history and sending. (It does not manage the SignalR connection; `Inbox.razor` manages that directly to handle UI updates easily).

---

## Detailed Class Reference

| Class | Purpose | Dependencies | Used By |
|-------|---------|--------------|---------|
| `MessagesController` | HTTP endpoints & triggers SignalR | `AppDbContext`, `IHubContext` | Blazor Client |
| `ChatHub` | SignalR connection management | None | Blazor Client (`HubConnectionBuilder`) |
| `Inbox.razor` | Main chat UI | `IMessageRepository`, `HubConnection` | Users |

---

## Cross-References

- **[Authentication.md](Authentication.md)**: SignalR authentication relies heavily on the JWT token generated by the Auth feature. Without it, the WebSocket connection will be rejected.

---

## Glossary of Concepts

- **SignalR**: Microsoft's library for adding real-time web functionality to apps. It abstracts away the complexity of WebSockets, falling back to Server-Sent Events or Long Polling if WebSockets aren't supported by the browser.
- **Group (SignalR)**: A logical collection of connections. In MediSource, groups are used to broadcast messages to all of a specific user's active browser tabs simultaneously.
