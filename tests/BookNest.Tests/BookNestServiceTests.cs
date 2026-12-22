using System.ComponentModel.DataAnnotations;
using BookNest.Web.Controllers;
using BookNest.Web.Data;
using BookNest.Web.Models;
using BookNest.Web.Services;
using BookNest.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Tests;

public class BookNestServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _db;

    public BookNestServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new ApplicationDbContext(options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task<(ApplicationUser user, Address address, Category category, Product product)> SeedBasicScenarioAsync(
        decimal price = 1500m,
        int stock = 10)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "customer@booknest.pk",
            Email = "customer@booknest.pk"
        };
        _db.Users.Add(user);

        var address = new Address
        {
            UserId = user.Id,
            Label = "Home",
            RecipientName = "Ayesha Khan",
            Phone = "0300-1234567",
            StreetAddress = "House 12, Gulberg III",
            City = "Lahore",
            IsDefault = true
        };
        _db.Addresses.Add(address);

        var category = new Category { Name = "Urdu Literature" };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        var product = new Product
        {
            CategoryId = category.Id,
            Name = "Peer-e-Kamil",
            ProductType = ProductType.Book,
            Author = "Umera Ahmad",
            Price = price,
            StockQuantity = stock,
            IsActive = true
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return (user, address, category, product);
    }

    [Fact]
    public async Task PlaceOrder_ReducesStock_CalculatesTotals_AndClearsCart()
    {
        var (user, address, _, product) = await SeedBasicScenarioAsync(price: 1200m, stock: 10);
        var cartService = new CartService(_db);
        var orderService = new OrderService(_db, cartService);

        var addResult = await cartService.AddToCartAsync(user.Id, product.Id, 2);
        Assert.True(addResult.Success);

        var (success, order, _) = await orderService.PlaceOrderAsync(user.Id, address.Id);

        Assert.True(success);
        Assert.NotNull(order);
        Assert.Equal(2400m, order!.Subtotal);
        Assert.Equal(200m, order.DeliveryCharge); // Under 3000 PKR -> 200 PKR delivery
        Assert.Equal(2600m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);

        var updatedProduct = await _db.Products.FindAsync(product.Id);
        Assert.Equal(8, updatedProduct!.StockQuantity);

        var cartCount = await cartService.GetCartItemCountAsync(user.Id);
        Assert.Equal(0, cartCount);
    }

    [Fact]
    public async Task PlaceOrder_FreeDelivery_WhenSubtotalAtOrAbove3000()
    {
        var (user, address, _, product) = await SeedBasicScenarioAsync(price: 1500m, stock: 5);
        var cartService = new CartService(_db);
        var orderService = new OrderService(_db, cartService);

        await cartService.AddToCartAsync(user.Id, product.Id, 2); // 3000 PKR
        var (success, order, _) = await orderService.PlaceOrderAsync(user.Id, address.Id);

        Assert.True(success);
        Assert.Equal(3000m, order!.Subtotal);
        Assert.Equal(0m, order.DeliveryCharge);
        Assert.Equal(3000m, order.TotalAmount);
    }

    [Fact]
    public async Task AddToCart_And_PlaceOrder_PreventNegativeStock()
    {
        var (user, address, _, product) = await SeedBasicScenarioAsync(price: 500m, stock: 3);
        var cartService = new CartService(_db);
        var orderService = new OrderService(_db, cartService);

        var overAdd = await cartService.AddToCartAsync(user.Id, product.Id, 5);
        Assert.False(overAdd.Success);

        await cartService.AddToCartAsync(user.Id, product.Id, 3);
        // Simulate stock dropping concurrently before checkout
        product.StockQuantity = 1;
        await _db.SaveChangesAsync();

        var (success, _, message) = await orderService.PlaceOrderAsync(user.Id, address.Id);
        Assert.False(success);
        Assert.Contains("Insufficient stock", message);
        Assert.Equal(1, (await _db.Products.FindAsync(product.Id))!.StockQuantity);
    }

    [Fact]
    public async Task CancelOrder_RestoresStockOnce_AndBlocksInvalidTransitions()
    {
        var (user, address, _, product) = await SeedBasicScenarioAsync(price: 1000m, stock: 10);
        var cartService = new CartService(_db);
        var orderService = new OrderService(_db, cartService);

        await cartService.AddToCartAsync(user.Id, product.Id, 4);
        var (_, order, _) = await orderService.PlaceOrderAsync(user.Id, address.Id);
        Assert.Equal(6, (await _db.Products.FindAsync(product.Id))!.StockQuantity);

        var cancel1 = await orderService.UpdateOrderStatusAsync(order!.Id, OrderStatus.Cancelled);
        Assert.True(cancel1.Success);
        Assert.Equal(10, (await _db.Products.FindAsync(product.Id))!.StockQuantity);

        // Second cancellation attempt must fail and NOT double-restore stock
        var cancel2 = await orderService.UpdateOrderStatusAsync(order.Id, OrderStatus.Cancelled);
        Assert.False(cancel2.Success);
        Assert.Equal(10, (await _db.Products.FindAsync(product.Id))!.StockQuantity);

        // Cannot jump from Cancelled to Delivered
        var invalid = await orderService.UpdateOrderStatusAsync(order.Id, OrderStatus.Delivered);
        Assert.False(invalid.Success);
    }

    [Fact]
    public void AuthorizationAttributes_AreConfiguredOnProtectedControllers()
    {
        var adminAuth = typeof(AdminController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(adminAuth);
        Assert.Equal(DbInitializer.AdminRole, adminAuth!.Roles);

        Assert.NotEmpty(typeof(CartController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.NotEmpty(typeof(OrdersController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.NotEmpty(typeof(ProfileController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
    }

    [Fact]
    public void Validation_RejectsNegativePrice_InvalidEmail_AndOutOfRangeRating()
    {
        var invalidProduct = new ProductFormViewModel
        {
            CategoryId = 1,
            Name = "Test Book",
            Price = -50m,
            StockQuantity = 5
        };
        var prodResults = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(invalidProduct, new ValidationContext(invalidProduct), prodResults, true));

        var invalidRegister = new RegisterViewModel
        {
            FullName = "Ali",
            Email = "not-an-email",
            Password = "Password1",
            ConfirmPassword = "Password1"
        };
        var regResults = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(invalidRegister, new ValidationContext(invalidRegister), regResults, true));

        var invalidReview = new ReviewCreateViewModel
        {
            ProductId = 1,
            Rating = 6,
            Comment = "Great"
        };
        var revResults = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(invalidReview, new ValidationContext(invalidReview), revResults, true));
    }

    [Fact]
    public async Task ReviewService_AllowsOnlyDeliveredBuyerOnce_AndSupportsAdminModeration()
    {
        var (user, address, _, product) = await SeedBasicScenarioAsync(price: 1000m, stock: 5);
        var cartService = new CartService(_db);
        var orderService = new OrderService(_db, cartService);
        var reviewService = new ReviewService(_db);

        // Before purchasing, customer cannot review
        Assert.False(await reviewService.CanCustomerReviewAsync(user.Id, product.Id));

        await cartService.AddToCartAsync(user.Id, product.Id, 1);
        var (_, order, _) = await orderService.PlaceOrderAsync(user.Id, address.Id);

        // While Pending, customer still cannot review
        Assert.False(await reviewService.CanCustomerReviewAsync(user.Id, product.Id));

        // Deliver the order
        await orderService.UpdateOrderStatusAsync(order!.Id, OrderStatus.Confirmed);
        await orderService.UpdateOrderStatusAsync(order.Id, OrderStatus.Processing);
        await orderService.UpdateOrderStatusAsync(order.Id, OrderStatus.Shipped);
        await orderService.UpdateOrderStatusAsync(order.Id, OrderStatus.Delivered);

        Assert.True(await reviewService.CanCustomerReviewAsync(user.Id, product.Id));

        var first = await reviewService.AddReviewAsync(user.Id, product.Id, 5, "Excellent quality!");
        Assert.True(first.Success);

        // Duplicate review for same product must be blocked
        var second = await reviewService.AddReviewAsync(user.Id, product.Id, 4, "Second try");
        Assert.False(second.Success);

        // Admin hides the review
        var review = await _db.Reviews.FirstAsync();
        var toggle = await reviewService.ToggleVisibilityAsync(review.Id);
        Assert.True(toggle.Success);
        Assert.True((await _db.Reviews.FindAsync(review.Id))!.IsHidden);
    }
}
