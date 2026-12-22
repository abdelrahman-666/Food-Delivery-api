# Food Ordering & Delivery Platform (Talabat) — Final Project Report

**Backend Repo (API):** https://github.com/abdelrahman-666/Food-Delivery-api  
**Frontend Repo (Web):** https://github.com/abdelrahman-666/Food-Delivery-web  

---

## 1. Team Members & What Each Person Built

Each team member built both the **Backend (API)** and the **Frontend (React pages)** for their part of the app. We worked using Git branches and Pull Requests, and we reviewed each other's code before merging into `main`.

| Member | Name | GitHub | What They Built |
| --- | --- | --- | --- |
| **Member 1** | Abdelrahman Mohsen Sarhan Ali | `@abdelrahman-666` | **Team Lead — Setup, Auth & Users:** Created the GitHub repos and managed PR reviews. Built the 6 database tables, EF Core setup, initial migration, and sample data seeder. Set up `Program.cs` (error handling, CORS, security headers, Swagger) and shared helpers. Built Register, Login, Profile, and Admin Owner APIs (`AuthController`, `UsersController`). On the frontend, built the Axios client, `AuthContext`, `ProtectedRoute`, Login, Register, Profile, and Forbidden pages, plus the ERD, API README, and Final Report. |
| **Member 2** | Wesal Emad | `@wesal-emad` | **Restaurants & Menu:** Built the Restaurant and Menu Item APIs (`RestaurantsController`, `MenuItemsController`) with search, cuisine filter, max delivery fee filter, min rating filter, pagination, and public guest caching. On the frontend, built the Restaurant Catalog page, Restaurant Details & Menu page, Manage Restaurants page (with Add Owner modal), and Manage Menu Items page. |
| **Member 3** | Basmala Mohamed | `@BasmalaMohamed222` | **Customer Ordering:** Built the Customer Order APIs (`OrdersController`) for placing orders with server-side price calculation, viewing order history, viewing order details, and cancelling `Pending` orders. On the frontend, built `CartContext` (with `localStorage` saving and one-restaurant-per-cart rule), Checkout page, My Orders page, and the live Order Tracking page (auto-refreshes every 10 seconds). |
| **Member 4** | Sara Adel | `@saraadel07` | **Web Setup, Admin/Owner Orders, Revenue & Reviews:** Set up the initial React + Vite + Bootstrap project, Navbar, and shared UI components (`Spinner`, `Pagination`, `ConfirmModal`, `EmptyState`, `StatusBadge`, `Toast.js`). Built the Admin/Owner Incoming Orders, Order Status Update, Revenue Stats, and Reviews APIs (`AdminOrdersController`, `StatsController`, `ReviewsController`). On the frontend, built the Admin & Owner Dashboards, Incoming Orders page, Order Details modal, and Revenue Summary page. |

---

## 2. How the Project Works

Our Talabat app is split into two separate projects in two GitHub repositories:

- **Backend (`Food-Delivery-api`):** Built with **ASP.NET Core (.NET 10)**, **Entity Framework Core**, and **PostgreSQL**. It has 25 REST API endpoints under `/api` and a Swagger page for testing.
- **Frontend (`Food-Delivery-web`):** Built with **React 19**, **Vite 8**, **Bootstrap 5**, **React Router 7**, **Axios**, and **React Toastify**. All styling is in CSS files (no inline styles).
- **How they talk:** The React app sends JSON requests over HTTPS to `https://localhost:7000/api`. When a user logs in, the backend sends back a JWT token, and React attaches that token to every protected request.

```mermaid
flowchart LR
    Browser["User Browser (React App · localhost:5173)"]
    Axios["Axios Client (Adds Login Token)"]
    API["ASP.NET Core API (HTTPS · localhost:7000)"]
    Controllers["8 Controllers (25 Endpoints)"]
    Services["Services (Rules & Checks)"]
    EFCore["EF Core (Database Queries)"]
    DB[("PostgreSQL (6 Tables)")]

    Browser --> Axios
    Axios -- "JSON + JWT Token" --> API
    API --> Controllers
    Controllers --> Services
    Services --> EFCore
    EFCore --> DB
```

---

## 3. Database Design & ERD

We designed 6 tables in C# (`Models/`) and generated the PostgreSQL database using EF Core Code-First Migrations (`20261128053615_InitialCreate.cs`).

![Talabat Entity-Relationship Diagram](erd.png)

### What Each Table Stores

| Table | Primary Key | Links to Other Tables | Important Rules |
| --- | --- | --- | --- |
| **Users** | `UserId` | — | `Email` must be unique. Passwords are stored as BCrypt hashes (never plain text). `Role` is saved as text (`Customer`, `RestaurantOwner`, `Admin`). |
| **Restaurants** | `RestaurantId` | `OwnerId → Users` | Stores name, cuisine, delivery fee (`numeric(18,2)`), delivery time, and whether the restaurant is active. |
| **MenuItems** | `MenuItemId` | `RestaurantId → Restaurants` | Stores item title, description, price (`numeric(18,2)`), optional image URL, and whether it is available. |
| **Orders** | `OrderId` | `CustomerId → Users`, `RestaurantId → Restaurants` | Stores delivery address, total price (`numeric(18,2)`), order status (`Pending`, `Preparing`, `OutForDelivery`, `Delivered`, `Cancelled`), and date. |
| **OrderItems** | `OrderItemId` | `OrderId → Orders`, `MenuItemId → MenuItems` | Stores each item in an order, quantity, and `UnitPrice` (saves the item price at the time of the order, so later menu price changes do not change old orders). |
| **Reviews** | `ReviewId` | `OrderId → Orders`, `CustomerId → Users`, `RestaurantId → Restaurants` | `OrderId` is unique (only 1 review per order). `Rating` has a database check so it must be between `1` and `5`. |

**Important Database Rules:**
- **No accidental deletes (`ON DELETE RESTRICT`):** Every foreign key stops deleting a record if orders or reviews still point to it.
- **Indexes for speed:** We added indexes on all foreign keys and on `Orders.CreatedAt` so filtering and sorting stay fast.
- **Sample Data (`DbSeeder`):** When running in Development on an empty database, the app automatically adds 4 demo users (Admin, 2 Owners, Customer), 2 restaurants (`Cairo Grill`, `Pasta Corner`), 6 menu items, 7 sample orders, and 2 reviews. If data already exists, it does nothing so nothing gets duplicated.

---

## 4. Backend API & Order Flow

### How Every Request Runs (`Program.cs`)
Every API request goes through these steps in order:
1. **Error Handler (`ExceptionHandlingMiddleware`):** Catches errors from any service and returns a clean JSON error (`400`, `401`, `403`, `404`, or `500`) without breaking CORS.
2. **Default No-Cache Header:** Sets `Cache-Control: no-store` so private data is not saved by the browser.
3. **Swagger (Development only):** Shows all endpoints at `https://localhost:7000/swagger` with a JWT **Authorize** button.
4. **HTTPS, Routing & CORS:** Only allows requests from the React app (`http://localhost:5173`).
5. **Authentication & Authorization:** Checks the JWT token and checks if the user's role is allowed to call that endpoint.

### Order Status Flow (`OrderStatusTransitions`)
Orders follow strict rules so nobody can skip steps or move backwards:
- Only a **Customer** can cancel their own order, and only while it is still `Pending`.
- Only the **Restaurant Owner** (of that restaurant) or an **Admin** can move an order forward step by step (`Pending → Preparing → OutForDelivery → Delivered`). They cannot set an order to `Cancelled`.
- Once an order reaches `Delivered`, the customer can leave a review.

```mermaid
stateDiagram-v2
    [*] --> Pending : Customer places order
    Pending --> Cancelled : Customer cancels (POST /cancel)
    Pending --> Preparing : Owner or Admin updates status
    Preparing --> OutForDelivery : Owner or Admin updates status
    OutForDelivery --> Delivered : Owner or Admin updates status (Customer can now review)
    Delivered --> [*]
    Cancelled --> [*]
```

### All 25 API Endpoints (8 Controllers)

| Part | Endpoints | Who Can Use Them | Caching |
| --- | --- | --- | --- |
| **Auth** | `POST /api/auth/register`, `POST /api/auth/login` | Anyone | `no-store` |
| **User Profile** | `GET /api/users/me`, `PUT /api/users/me` | Logged-in user | `no-store` |
| **Manage Owners** | `GET /api/admin/owners`, `POST /api/admin/owners` | `Admin` | `no-store` |
| **Public Restaurants** | `GET /api/restaurants`, `GET /api/restaurants/{id:int}` | Anyone (active) / Admin & Owner (inactive) | 60s public cache for Guests; `no-store` when logged in |
| **Manage Restaurants** | `GET /api/restaurants/manage` | `Admin`, `RestaurantOwner` | `no-store` |
| **Admin Restaurants** | `POST /api/restaurants`, `PATCH /api/restaurants/{id:int}/status` | `Admin` | `no-store` |
| **Edit Restaurant** | `PUT /api/restaurants/{id:int}` | `Admin`, Owning Owner | `no-store` |
| **Menu Items (View)** | `GET /api/restaurants/{id:int}/menu-items` | Anyone (active) / Admin & Owner (inactive) | 60s public cache for Guests; `no-store` when logged in |
| **Menu Items (Manage)** | `POST /api/restaurants/{id:int}/menu-items`, `PUT /api/menu-items/{id:int}`, `PATCH /api/menu-items/{id:int}/availability` | `Admin`, Owning Owner | `no-store` |
| **Customer Orders** | `POST /api/orders`, `GET /api/orders/my`, `POST /api/orders/{id:int}/cancel` | `Customer` | `no-store` |
| **Order Details** | `GET /api/orders/{id:int}` | Placing Customer, `Admin`, Owning Owner | `no-store` |
| **Incoming Orders** | `GET /api/admin/orders`, `PATCH /api/orders/{id:int}/status` | `Admin`, `RestaurantOwner` (own restaurant only) | `no-store` |
| **Revenue Stats** | `GET /api/admin/stats/revenue` | `Admin`, `RestaurantOwner` (own restaurant only) | `no-store` |
| **Reviews** | `POST /api/reviews` (`Customer`), `GET /api/restaurants/{id:int}/reviews` (Public for active) | Customer / Anyone | `no-store` |

---

## 5. Security & Performance

### How We Keep the App Safe
- **Safe Passwords:** Passwords are hashed using **BCrypt** before saving to the database. Even if someone sees the database, they cannot read the passwords.
- **Hidden Secrets:** Database passwords and the JWT secret key (32+ characters) are stored in `dotnet user-secrets` locally and are never uploaded to GitHub.
- **Role & Ownership Checks:** Every protected route checks the user's JWT token and role (`[Authorize]`). On top of that, `IOwnershipService` checks that a Restaurant Owner can only edit their own restaurant, menu items, and orders (otherwise it returns `403 Forbidden`).
- **Server-Side Prices:** When a customer places an order, the backend ignores any price sent by the browser and reads the real item prices and delivery fee directly from PostgreSQL inside a database transaction.
- **Safe Profile Edits:** Users can only edit their own name and phone number. They cannot change their role or email.

### How We Keep the App Fast
- **Server-Side Filtering & Search:** Restaurant search (`ILike`), cuisine filter, max delivery fee, and min rating all run directly in PostgreSQL instead of loading everything into memory.
- **Pagination:** List endpoints return small pages (`page >= 1`, `pageSize` from `1` to `50`, default `10`) using `PagedResult<T>`.
- **Database Indexes:** Indexes on all foreign keys and `Orders.CreatedAt` speed up queries.
- **Smart Caching:** Logged-in requests always use `Cache-Control: no-store`. Public restaurant and menu lists allow 60-second caching (`public, max-age=60` with `Vary: Authorization`) only for guests who are not logged in.

---

## 6. Frontend Structure (`Food-Delivery-web`)

- **App Wrapping (`src/main.jsx`):** `BrowserRouter → AuthProvider → CartProvider → App`.
- **Shared State (React Contexts):**
  - `AuthContext` keeps track of the logged-in user and JWT token in `localStorage`, and clears cart data on logout.
  - `CartContext` uses `useReducer` to manage cart items, saves each user's cart separately in `localStorage`, and makes sure all items in the cart come from one restaurant at a time.
- **Reusable Components (`src/components/`):** `Navbar` (shows links based on user role), `ProtectedRoute` (blocks unauthorized users), `Spinner`, `Pagination`, `ConfirmModal`, `EmptyState`, `StatusBadge`, `RestaurantCard`, `MenuItemCard`, `OrderDetailsModal`, and `Toast.js` (shows clean success and error popups).
- **Clean Route Files (`src/routes/`):** Routes are split by feature (`AuthRoutes`, `RestaurantRoutes`, `OrderRoutes`, `AdminRoutes`, `AdminOperationsRoutes`) and joined in `AppRoutes`.

---

## 7. App Pages & Screenshots

> **Before exporting to PDF:** Replace each placeholder line below with your own screenshot from the running app.

### 7.1 Guest Pages (Not Logged In)
1. **Register Page (`/register`):** Creating a new Customer account (and showing validation/error message if email already exists).
   - *[Insert Screenshot: Register Page]*
2. **Login Page (`/login`):** Logging in with email and password (and showing an error popup on wrong password).
   - *[Insert Screenshot: Login Page]*
3. **Restaurants Catalog (`/restaurants`):** Browsing active restaurants with search, cuisine filter, max delivery fee, min rating, and pagination.
   - *[Insert Screenshot: Restaurants Catalog Page]*
4. **Restaurant Details & Menu (`/restaurants/:id`):** Viewing restaurant info, rating, and menu items (no Add to Cart buttons for Guests).
   - *[Insert Screenshot: Restaurant Details Page (Guest View)]*

### 7.2 Customer Pages (`customer@fooddelivery.test`)
5. **User Profile (`/profile`):** Viewing email/role and editing full name and phone number.
   - *[Insert Screenshot: User Profile Page]*
6. **Cart & Checkout (`/cart`):** Cart items, +/- quantity buttons, subtotal + delivery fee + total, delivery address input, and Place Order button.
   - *[Insert Screenshot: Cart & Checkout Page]*
7. **My Orders (`/my-orders`):** Customer order history table with status badges, Track button, and Cancel popup for `Pending` orders.
   - *[Insert Screenshot: My Orders Page + Cancel Popup]*
8. **Order Tracking (`/orders/:id`):** 4-step order progress bar (`Pending → Preparing → OutForDelivery → Delivered`) that refreshes every 10 seconds, plus items and address.
   - *[Insert Screenshot: Order Tracking Page]*
9. **Rating & Reviews:** Adding a 1–5 star rating and comment on a `Delivered` order, and seeing it on the restaurant page.
   - *[Insert Screenshot: Review Form & Restaurant Reviews]*

### 7.3 Restaurant Owner Pages (`owner1@fooddelivery.test` / `owner2@fooddelivery.test`)
10. **Owner Dashboard (`/owner/dashboard`):** Owner's own revenue, total orders, delivered orders, recent orders, and owned restaurants.
    - *[Insert Screenshot: Owner Dashboard]*
11. **Manage Menu Items (`/manage-menu-items`):** Viewing menu items, adding/editing an item with image preview, and turning availability on/off.
    - *[Insert Screenshot: Manage Menu Items & Form Page]*
12. **Incoming Orders (`/owner/orders`):** Orders for the owner's restaurant only, status tabs, Order Details popup, and buttons to move status forward (`Start preparing → Send out → Mark delivered`).
    - *[Insert Screenshot: Owner Incoming Orders + Order Details Popup]*

### 7.4 Admin Pages (`admin@fooddelivery.test`)
13. **Admin Dashboard (`/admin/dashboard`):** Total platform revenue, orders across all restaurants, order status summary, and restaurants list.
    - *[Insert Screenshot: Admin Dashboard]*
14. **Manage Restaurants & Add Restaurant (`/manage-restaurants`, `/manage-restaurants/new`):** Choosing an owner from the dropdown, creating a new owner with the `+ Add Owner` popup, and activating/deactivating restaurants.
    - *[Insert Screenshot: Manage Restaurants & Add Restaurant / Add Owner Popup]*
15. **Revenue Summary (`/admin/revenue`):** Total revenue from `Delivered` orders, order counts by status, and revenue table per restaurant.
    - *[Insert Screenshot: Revenue Summary Page]*
16. **Swagger API Page (`https://localhost:7000/swagger`):** Interactive API docs showing all 25 endpoints and JWT token login.
    - *[Insert Screenshot: Swagger UI]*
