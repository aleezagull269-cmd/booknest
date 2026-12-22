# BookNest — Semester Project Report

## 1. Introduction & Business Idea
**BookNest** is an original Pakistani online bookstore and stationery e-commerce platform built with **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core**, and **Microsoft SQL Server**. All prices are in **PKR** and payments use **Cash on Delivery (COD)** without collecting or storing any card details.

## 2. System Architecture
BookNest follows a clean **MVC + Service Layer** architecture:
- **Models (`src/BookNest.Web/Models`):** Domain entities (`ApplicationUser`, `CustomerProfile`, `Address`, `Category`, `Product`, `Cart`, `CartItem`, `Order`, `OrderItem`, `Payment`, `Review`).
- **Data (`src/BookNest.Web/Data`):** `ApplicationDbContext` (Fluent API constraints, unique indexes, `decimal(18,2)` precision, check constraints) and `DbInitializer` (roles, Admin seeding from config, Development/Docker catalog seeding).
- **Services (`src/BookNest.Web/Services`):** Business logic separated from controllers (`CartService`, `OrderService`, `ReviewService`, `ReportService`, `LocalFileStorageService`).
- **ViewModels (`src/BookNest.Web/ViewModels`):** Strongly typed models for form validation and view rendering.
- **Controllers & Views:** Thin controllers delegating to services, paired with responsive Bootstrap 5 Razor views.

## 3. Database & Inventory Integrity
- `OrderItem` snapshots `UnitPrice` and `ProductNameSnapshot` at the time of purchase so future price edits do not alter historical orders.
- `Order` snapshots the customer's shipping address.
- `OrderService.PlaceOrderAsync` and `UpdateOrderStatusAsync` execute inside `Database.CreateExecutionStrategy().ExecuteAsync(...)` with explicit database transactions so stock deduction and one-time cancellation restoration (`StockRestored` flag) remain atomic and compatible with `EnableRetryOnFailure`.

## 4. Security & Configuration
- Passwords hashed by ASP.NET Core Identity.
- Global `AutoValidateAntiforgeryTokenAttribute` protects all POST actions against CSRF.
- Role-based authorization (`[Authorize]`, `[Authorize(Roles = "Admin")]`) and strict ownership checks on orders and addresses.
- Secrets managed via `dotnet user-secrets` locally and environment variables in Docker/Azure.

## 5. Containerization & CI/CD
- **Dockerfile:** Multi-stage build using `.NET 10 SDK` and `ASP.NET 10` runtime, running as a non-root user (`appuser`) on port `8080` with persistent volumes for `Uploads__Path` and `Keys__Path`.
- **Docker Compose:** Orchestrates `web` and `db` (SQL Server 2022) with health checks and named volumes.
- **GitHub Actions (`.github/workflows/ci-cd.yml`):** Restores, builds, runs xUnit tests, uploads `.trx` results, builds the Docker image, pushes to `ghcr.io` on `main`, and deploys to Azure App Service (`production` environment).

## 6. Conclusion & Future Enhancements
`[Summarize your learning experience and optional future features such as wishlist, discount coupons, or email notifications.]`
