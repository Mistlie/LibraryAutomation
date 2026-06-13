using System.Security.Claims;
using Library.Data;
using Library.Services;
using Library.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly LibraryDbContext _context;
    private readonly PasswordService _passwordService;
    private readonly OperationLogService _logService;

    public ProfileController(
        LibraryDbContext context,
        PasswordService passwordService,
        OperationLogService logService)
    {
        _context = context;
        _passwordService = passwordService;
        _logService = logService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!
                .Value);

        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u =>
                u.UserId == userId);

        if (user == null)
        {
            return NotFound();
        }

        var model = new ProfileViewModel
        {
            Login = user.Login,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            MiddleName = user.MiddleName,
            Role = user.Role.Name,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,

            ActiveReservations =
                await _context.Reservations.CountAsync(r =>
                    r.UserId == userId &&
                    (r.Status == "Active" ||
                     r.Status == "Approved")),

            ActiveLoans =
                await _context.Loans.CountAsync(l =>
                    l.UserId == userId &&
                    l.Status == "Active")
        };

        if (user.Role.Name == "Reader")
        {
            model.ActiveLoansList = await _context.Loans
                .Include(l => l.BookCopy)
                .ThenInclude(c => c.Book)
                .Where(l =>
                    l.UserId == userId &&
                    l.Status == "Active")
                .OrderBy(l => l.DueDate)
                .ToListAsync();

            model.LoanHistory = await _context.Loans
                .Include(l => l.BookCopy)
                .ThenInclude(c => c.Book)
                .Where(l =>
                    l.UserId == userId)
                .OrderByDescending(l => l.IssuedAt)
                .ToListAsync();
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!
                .Value);

        var user = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.UserId == userId);

        if (user == null)
        {
            return NotFound();
        }

        if (!_passwordService.VerifyPassword(
            user,
            model.CurrentPassword,
            user.PasswordHash))
        {
            ModelState.AddModelError(
                "",
                "Неверный текущий пароль.");

            return View(model);
        }

        user.PasswordHash =
            _passwordService.HashPassword(
                user,
                model.NewPassword);

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            userId,
            "ChangePassword",
            "User",
            userId.ToString(),
            "Пользователь изменил пароль");

        TempData["Success"] =
            "Пароль успешно изменён.";

        return RedirectToAction(nameof(Index));
    }
}