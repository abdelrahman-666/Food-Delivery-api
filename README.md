# Food-Delivery-api (Talabat Backend)

This is the backend API for our **Food Ordering & Delivery (Talabat)** web project. It is built with **ASP.NET Core (.NET 10)** and **PostgreSQL** using **Entity Framework Core**.

- **Frontend repo (React):** [abdelrahman-666/Food-Delivery-web](https://github.com/abdelrahman-666/Food-Delivery-web)
- The frontend and backend are completely separate. The React app talks to this API using JSON requests over HTTPS and JWT login tokens.

---

## What We Used

| Part | Tool / Package | Version |
| --- | --- | --- |
| Backend Framework | ASP.NET Core (.NET SDK) | `10.0` (set in `global.json`) |
| Database | PostgreSQL | 15+ or 16+ |
| Database Connector | `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.*` |
| EF Core Migration Tools | `Microsoft.EntityFrameworkCore.Design`, `Microsoft.EntityFrameworkCore.Tools` | `10.*` |
| Login Tokens (JWT) | `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.*` |
| Password Hashing | `BCrypt.Net-Next` | `4.2.0` |
| API Testing Page | `Swashbuckle.AspNetCore` (Swagger), `Microsoft.AspNetCore.OpenApi` | `10.*` / `10.0.15` |

---

## Before You Start

Make sure you have these installed on your machine:

1. **.NET 10 SDK**
2. **PostgreSQL**
3. **EF Core command-line tool (version 10):**
   ```bash
   dotnet tool install --global dotnet-ef --version 10.*
   ```
4. **Trust the local HTTPS certificate** (needed so the browser and React app allow requests to `https://localhost:7000`):
   ```bash
   dotnet dev-certs https --trust
   ```

---

## How to Run the Project

We never upload real database passwords or JWT secret keys to GitHub. `appsettings.json` and `appsettings.example.json` only have placeholder text (`CHANGE_ME`).

1. **Clone the repo and open the API folder:**
   ```bash
   git clone https://github.com/abdelrahman-666/Food-Delivery-api.git
   cd Food-Delivery-api/Talabat.Api
   ```

2. **Add your local database password and JWT key using `dotnet user-secrets`:**
   (The secret key must be at least 32 characters long.)
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=talabat_db;Username=postgres;Password=YOUR_POSTGRES_PASSWORD"
   dotnet user-secrets set "Jwt:Key" "replace-with-a-random-secret-key-at-least-32-chars"
   ```
   *You can also copy `appsettings.example.json` to `appsettings.Development.json` (which Git ignores) and put your local values there.*

3. **Run the API:**
   ```bash
   dotnet run
   ```
   The API starts on `https://localhost:7000` (configured in `Properties/launchSettings.json`).

4. **Database setup happens automatically:**
   When you run in Development mode, `Program.cs` creates the tables from the migrations and adds sample data if the database is empty.
   If you ever want to run migrations by hand (from inside `Talabat.Api/`):
   ```bash
   dotnet ef database update
   ```

5. **Open Swagger to test the API:**
   Go to `https://localhost:7000/swagger`.
   To test protected routes, log in using `POST /api/auth/login`, copy the `token`, click **Authorize** at the top, and paste the token.

---

## Sample Login Accounts

When the app runs for the first time on an empty database, `DbSeeder` adds 4 test accounts, 2 restaurants (`Cairo Grill` and `Pasta Corner`), 6 menu items, 7 sample orders (across all statuses), and 2 reviews.

| Role | Email | Password |
| --- | --- | --- |
| `Admin` | `admin@fooddelivery.test` | `Admin123!` |
| `RestaurantOwner` (Cairo Grill) | `owner1@fooddelivery.test` | `Owner123!` |
| `RestaurantOwner` (Pasta Corner) | `owner2@fooddelivery.test` | `Owner123!` |
| `Customer` | `customer@fooddelivery.test` | `Customer123!` |

---

## Database & ERD

The database has 6 tables created using EF Core Code-First Migrations (`20261128053615_InitialCreate`):

- **Users**, **Restaurants**, **MenuItems**, **Orders**, **OrderItems**, and **Reviews**.
- Roles (`UserRole`) and order statuses (`OrderStatus`) are saved as readable text instead of numbers.
- All dates are saved in UTC time.
- All prices use `numeric(18,2)` so money values stay exact.
- Deleting a user, restaurant, menu item, or order is blocked (`ON DELETE RESTRICT`) if other records point to it, so old orders and reviews are never lost.
- Emails are unique, each order can only have one review, and ratings must be between `1` and `5`.

![Talabat ERD](docs/erd.png)

*(Editable diagram file: [`docs/erd.dbml`](docs/erd.dbml))*

---

## API Endpoints (26 Total)

All endpoints start with `/api`. List endpoints use pagination (`page >= 1`, `pageSize` between `1` and `50`, default `10`). Errors return clear JSON messages (`ProblemDetails`).

### Auth & Users (Member 1)
| Method | Route | Who Can Use It | What It Does |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Anyone | Creates a new Customer account (hashes password with BCrypt) |
| `POST` | `/api/auth/login` | Anyone | Checks email/password and returns a JWT token + user info |
| `GET` | `/api/users/me` | Logged-in user | Gets the logged-in user's profile |
| `PUT` | `/api/users/me` | Logged-in user | Updates full name and phone number (cannot change role or email) |
| `PUT` | `/api/users/me/password` | Logged-in user | Changes the logged-in user's password after checking the current password with BCrypt |
| `GET` | `/api/admin/owners` | `Admin` | Lists all Restaurant Owner accounts (for assigning owners) |
| `POST` | `/api/admin/owners` | `Admin` | Creates a new Restaurant Owner account |

### Restaurants & Menu Items (Member 2)
| Method | Route | Who Can Use It | What It Does |
| --- | --- | --- | --- |
| `GET` | `/api/restaurants` | Anyone | Lists active restaurants with search, cuisine, max delivery fee, min rating, and pagination |
| `GET` | `/api/restaurants/{id:int}` | Anyone (active) / Admin & Owner | Gets one restaurant's details |
| `GET` | `/api/restaurants/manage` | `Admin`, `RestaurantOwner` | Lists restaurants for management (Admin sees all, Owner sees their own) |
| `POST` | `/api/restaurants` | `Admin` | Creates a new restaurant and links it to an owner |
| `PUT` | `/api/restaurants/{id:int}` | `Admin`, Owning Owner | Updates restaurant name, cuisine, delivery fee, and delivery time |
| `PATCH` | `/api/restaurants/{id:int}/status` | `Admin` | Turns a restaurant active or inactive |
| `GET` | `/api/restaurants/{id:int}/menu-items` | Anyone (active) / Admin & Owner | Lists all menu items for a restaurant |
| `POST` | `/api/restaurants/{id:int}/menu-items` | `Admin`, Owning Owner | Adds a new menu item to a restaurant |
| `PUT` | `/api/menu-items/{id:int}` | `Admin`, Owning Owner | Updates a menu item |
| `PATCH` | `/api/menu-items/{id:int}/availability` | `Admin`, Owning Owner | Marks a menu item available or unavailable |

### Customer Orders (Member 3)
| Method | Route | Who Can Use It | What It Does |
| --- | --- | --- | --- |
| `POST` | `/api/orders` | `Customer` | Places a new order and calculates the real total price on the server |
| `GET` | `/api/orders/my` | `Customer` | Shows the customer's own order history (newest first, optional status filter) |
| `GET` | `/api/orders/{id:int}` | Placing Customer, `Admin`, Owning Owner | Gets full details of one order |
| `POST` | `/api/orders/{id:int}/cancel` | `Customer` | Cancels the customer's own order (only allowed while `Pending`) |

### Admin/Owner Orders, Revenue & Reviews (Member 4)
| Method | Route | Who Can Use It | What It Does |
| --- | --- | --- | --- |
| `GET` | `/api/admin/orders` | `Admin`, `RestaurantOwner` | Lists incoming orders (Admin sees all, Owner sees only their restaurant's orders) |
| `PATCH` | `/api/orders/{id:int}/status` | `Admin`, Owning Owner | Moves an order forward (`Pending -> Preparing -> OutForDelivery -> Delivered`) or cancels an active order before delivery |
| `GET` | `/api/admin/stats/revenue` | `Admin`, `RestaurantOwner` | Shows total revenue from `Delivered` orders, order counts by status, and revenue per restaurant |
| `POST` | `/api/reviews` | `Customer` | Adds a 1 to 5 star rating and comment for a `Delivered` order (once per order) |
| `GET` | `/api/restaurants/{id:int}/reviews` | Anyone (active) / Admin & Owner | Lists reviews for a restaurant |

---

## How the Code Is Organized

- **Controllers** only receive requests, check user roles, and return HTTP responses.
- **Services** hold all the business rules and database queries.
- **Middleware (`ExceptionHandlingMiddleware`)** catches errors in one place and returns clean JSON (`400`, `401`, `403`, `404`, `500`) instead of crashing.
- **Caching:** By default, responses use `Cache-Control: no-store` so private data is not saved by the browser. Only public restaurant and menu GET routes allow 60-second caching for guests who are not logged in.

```text
Food-Delivery-api/
├── global.json
├── docs/
│   ├── erd.png
│   ├── erd.dbml
│   └── Final_Project_Report.md
└── Talabat.Api/
    ├── Controllers/        # 8 API controllers
    ├── Data/               # AppDbContext + Seed/DbSeeder.cs
    ├── DTOs/               # Request & response classes
    ├── Extensions/         # Service registrations per feature
    ├── Helpers/            # Custom exceptions, pagination, order status rules, cache helper
    ├── Middleware/         # Global error handling middleware
    ├── Migrations/         # EF Core database migrations
    ├── Models/             # 6 database tables + 2 enums
    ├── Properties/         # launchSettings.json (runs on https://localhost:7000)
    ├── Services/           # Business logic and database queries
    ├── Program.cs
    ├── appsettings.json
    └── appsettings.example.json
```
