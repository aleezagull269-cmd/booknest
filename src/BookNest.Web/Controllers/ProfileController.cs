using BookNest.Web.Data;
using BookNest.Web.Models;
using BookNest.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public ProfileController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);

        return View(new ProfileViewModel
        {
            FullName = profile?.FullName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Phone = profile?.Phone ?? user.PhoneNumber
        });
    }

    [HttpPost]
    public async Task<IActionResult> Index(ProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        model.Email = user.Email ?? string.Empty;
        if (!ModelState.IsValid)
            return View(model);

        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        if (profile is null)
        {
            profile = new CustomerProfile { UserId = user.Id };
            _db.CustomerProfiles.Add(profile);
        }

        profile.FullName = model.FullName.Trim();
        profile.Phone = model.Phone?.Trim();
        user.PhoneNumber = model.Phone?.Trim();

        await _userManager.UpdateAsync(user);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Password changed successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Addresses()
    {
        var userId = _userManager.GetUserId(User)!;
        var addresses = await _db.Addresses
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Id)
            .ToListAsync();

        return View(addresses);
    }

    [HttpGet]
    public IActionResult AddAddress()
    {
        return View(new AddressViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> AddAddress(AddressViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User)!;

        if (model.IsDefault)
        {
            await ClearDefaultAddressesAsync(userId);
        }

        var hasAny = await _db.Addresses.AnyAsync(a => a.UserId == userId);

        _db.Addresses.Add(new Address
        {
            UserId = userId,
            Label = model.Label.Trim(),
            RecipientName = model.RecipientName.Trim(),
            Phone = model.Phone.Trim(),
            StreetAddress = model.StreetAddress.Trim(),
            City = model.City.Trim(),
            PostalCode = model.PostalCode?.Trim(),
            IsDefault = model.IsDefault || !hasAny
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Delivery address added.";
        return RedirectToAction(nameof(Addresses));
    }

    [HttpGet]
    public async Task<IActionResult> EditAddress(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (address is null) return NotFound();

        return View(new AddressViewModel
        {
            Id = address.Id,
            Label = address.Label,
            RecipientName = address.RecipientName,
            Phone = address.Phone,
            StreetAddress = address.StreetAddress,
            City = address.City,
            PostalCode = address.PostalCode,
            IsDefault = address.IsDefault
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditAddress(AddressViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User)!;
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == model.Id && a.UserId == userId);
        if (address is null) return NotFound();

        if (model.IsDefault)
        {
            await ClearDefaultAddressesAsync(userId);
        }

        address.Label = model.Label.Trim();
        address.RecipientName = model.RecipientName.Trim();
        address.Phone = model.Phone.Trim();
        address.StreetAddress = model.StreetAddress.Trim();
        address.City = model.City.Trim();
        address.PostalCode = model.PostalCode?.Trim();
        address.IsDefault = model.IsDefault;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Delivery address updated.";
        return RedirectToAction(nameof(Addresses));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (address is null) return NotFound();

        _db.Addresses.Remove(address);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Delivery address deleted.";
        return RedirectToAction(nameof(Addresses));
    }

    [HttpPost]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (address is null) return NotFound();

        await ClearDefaultAddressesAsync(userId);
        address.IsDefault = true;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"'{address.Label}' set as default address.";
        return RedirectToAction(nameof(Addresses));
    }

    private async Task ClearDefaultAddressesAsync(string userId)
    {
        var existing = await _db.Addresses.Where(a => a.UserId == userId && a.IsDefault).ToListAsync();
        foreach (var addr in existing)
        {
            addr.IsDefault = false;
        }
    }
}
