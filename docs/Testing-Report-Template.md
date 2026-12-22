# BookNest — Testing Report Template

> **Instructions for Student:** Run the automated tests (`dotnet test`) and perform manual browser testing locally (Docker) and on Azure. Fill in the **[Pending]** cells with your actual observed results and attach your screenshots.

## 1. Automated Unit & Integration Tests (`xUnit`)
- **Command:** `dotnet test`
- **Total Tests:** `[Fill after running dotnet test]`
- **Passed:** `[Fill]` | **Failed:** `[Fill]` | **Skipped:** `[Fill]`

## 2. Functional Testing
| Test Case | Steps | Expected Result | Actual Result | Status |
| :--- | :--- | :--- | :--- | :--- |
| Customer Registration & Login | Register via `/Account/Register`, then login | Account created in `Customer` role, redirected to Home | `[Pending]` | `[ ] Pass` |
| Profile & Multiple Addresses | Edit profile, add 2 addresses, set default | Profile updated, default address highlighted | `[Pending]` | `[ ] Pass` |
| Admin Product Creation + Image | Login as Admin, add Book with `.jpg` <= 2 MB | Product saved with random filename in `Uploads__Path` | `[Pending]` | `[ ] Pass` |
| Category Delete Guard | Try deleting a category that has products | Deletion blocked with error message | `[Pending]` | `[ ] Pass` |
| Search, Filter, Sort, Pagination | Search by author, filter by category, sort by price | Matching items displayed with pagination | `[Pending]` | `[ ] Pass` |
| Cart Stock Check | Try adding quantity > available stock | Rejected with stock limit message | `[Pending]` | `[ ] Pass` |
| Checkout (COD) & Stock Deduction | Place order from Cart | Order created, stock reduced, cart cleared | `[Pending]` | `[ ] Pass` |
| Order Cancellation | Cancel a `Pending` order | Status becomes `Cancelled`, stock restored once | `[Pending]` | `[ ] Pass` |
| Verified Buyer Review | Deliver order, submit 1-5 rating & comment | Review visible on product page; second review blocked | `[Pending]` | `[ ] Pass` |

## 3. Validation & Security Testing
| Test Case | Expected Result | Actual Result | Status |
| :--- | :--- | :--- | :--- |
| Empty form submission | Server & client validation errors shown | `[Pending]` | `[ ] Pass` |
| Negative price / invalid quantity | Rejected by model validation & DB check constraint | `[Pending]` | `[ ] Pass` |
| Customer accesses `/Admin` | Redirected to `/Account/AccessDenied` (403) | `[Pending]` | `[ ] Pass` |
| Customer views another user's order | Returns `404 Not Found` | `[Pending]` | `[ ] Pass` |
| Secrets management | No passwords/connection strings in Git | `[Pending]` | `[ ] Pass` |

## 4. Deployment & DevOps Verification (Attach Screenshots)
- **Docker Compose Running (`docker compose ps`):** `[Insert Screenshot]`
- **GitHub Actions CI/CD Run:** `[Insert Screenshot]`
- **Live Azure App URL:** `[Paste URL]`
- **Live Azure App Screenshot:** `[Insert Screenshot]`
