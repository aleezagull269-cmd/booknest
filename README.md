# BookNest — Online Bookstore & Stationery Shop (Pakistan)

An ASP.NET Core MVC (.NET 10) e-commerce web application for buying books and stationery in Pakistan (currency: **PKR**, payment: **Cash on Delivery**).

## Tech Stack
- **Backend:** ASP.NET Core MVC on .NET 10, C#, Entity Framework Core (Code-First + Migrations), ASP.NET Core Identity
- **Database:** Microsoft SQL Server
- **Frontend:** HTML5, CSS3, JavaScript, Bootstrap 5
- **Testing:** xUnit
- **DevOps & Cloud:** Docker, Docker Compose, GitHub Actions CI/CD, GitHub Container Registry (`ghcr.io`), Azure App Service (Linux Container), Azure SQL Database

## Project Structure
- `src/BookNest.Web` — MVC application (Models, Data, Services, ViewModels, Controllers, Views)
- `tests/BookNest.Tests` — xUnit automated tests
- `docs/` — ER Diagram, Testing Report Template, and Project Report
- `.github/workflows/ci-cd.yml` — Automated build, test, Docker publish, and Azure deployment

## Local Development Setup (User Secrets)
Never commit passwords or connection strings. Configure secrets locally with `dotnet user-secrets`:

```bash
cd src/BookNest.Web
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=BookNestDb;User Id=sa;Password=YOUR_SQL_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true"
dotnet user-secrets set "Admin:Email" "admin@booknest.pk"
dotnet user-secrets set "Admin:Password" "YOUR_ADMIN_PASSWORD"
```

Run the application:
```bash
dotnet run --project src/BookNest.Web
```

## Running with Docker Compose
1. Copy `.env.example` to `.env` and fill in your values (never commit `.env`).
2. Start SQL Server and the BookNest web container:
```bash
docker compose up --build
```
3. Open `http://localhost:8080` in your browser.

## Running Automated Tests
```bash
dotnet test
```
