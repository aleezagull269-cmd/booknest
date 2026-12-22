# BookNest Database Design & ER Diagram

## Entity-Relationship Diagram

```mermaid
erDiagram
    ApplicationUser ||--o| CustomerProfile : "has"
    ApplicationUser ||--o{ Address : "saves"
    ApplicationUser ||--o| Cart : "owns"
    ApplicationUser ||--o{ Order : "places"
    ApplicationUser ||--o{ Review : "writes"
    ApplicationUser }o--o{ IdentityRole : "assigned"

    Category ||--o{ Product : "contains"
    Product ||--o{ CartItem : "in"
    Product ||--o{ OrderItem : "ordered as"
    Product ||--o{ Review : "receives"

    Cart ||--o{ CartItem : "has"
    Order ||--o{ OrderItem : "contains"
    Order ||--|| Payment : "paid via"

    ApplicationUser {
        string Id PK
        string Email UK
        string PasswordHash
        string PhoneNumber
    }

    IdentityRole {
        string Id PK
        string Name UK "Admin, Customer"
    }

    CustomerProfile {
        int Id PK
        string UserId FK, UK
        string FullName
        string Phone
        datetime CreatedAt
    }

    Address {
        int Id PK
        string UserId FK
        string Label
        string RecipientName
        string Phone
        string StreetAddress
        string City
        string PostalCode
        bool IsDefault
    }

    Category {
        int Id PK
        string Name UK
        string Description
    }

    Product {
        int Id PK
        int CategoryId FK
        string Name
        int ProductType "1=Book, 2=Stationery"
        string Description
        decimal Price "decimal(18,2) >= 0"
        int StockQuantity "int >= 0"
        bool IsActive
        string ImageFileName
        string Author
        string ISBN
        string Publisher
        string Brand
    }

    Cart {
        int Id PK
        string UserId FK, UK
        datetime UpdatedAt
    }

    CartItem {
        int Id PK
        int CartId FK
        int ProductId FK
        int Quantity "int > 0"
    }

    Order {
        int Id PK
        string OrderNumber UK
        string UserId FK
        int Status "Pending..Delivered/Cancelled"
        decimal Subtotal "decimal(18,2)"
        decimal DeliveryCharge "decimal(18,2)"
        decimal TotalAmount "decimal(18,2)"
        string ShippingRecipientName
        string ShippingPhone
        string ShippingStreetAddress
        string ShippingCity
        string ShippingPostalCode
        bool StockRestored
        datetime CreatedAt
    }

    OrderItem {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductNameSnapshot
        decimal UnitPrice "decimal(18,2)"
        int Quantity "int > 0"
    }

    Payment {
        int Id PK
        int OrderId FK, UK
        int Method "CashOnDelivery"
        int Status "Pending, Paid, Failed"
        decimal Amount "decimal(18,2)"
        datetime PaidAt
    }

    Review {
        int Id PK
        int ProductId FK
        string UserId FK
        int Rating "1 to 5"
        string Comment
        bool IsHidden
        datetime CreatedAt
    }
```

## Key Integrity Constraints
- **Unique Indexes:** `Category.Name`, `CustomerProfile.UserId`, `Cart.UserId`, `CartItem(CartId, ProductId)`, `Order.OrderNumber`, `Payment.OrderId`, `Review(ProductId, UserId)`.
- **Check Constraints:** Non-negative prices, totals, and stock quantities; positive cart/order quantities; review rating between `1` and `5`.
- **Delete Behaviors:** `Category -> Product` and `Product -> OrderItem` use `Restrict` so categories with products and ordered products cannot be deleted accidentally.
