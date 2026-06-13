using System.Security.Claims;
using Library.Data;
using Library.Models;
using Library.Services;
using Library.ViewModels;
using Library.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Controllers;

public class AccountController : Controller
{
    private readonly LibraryDbContext _context;
    private readonly PasswordService _passwordService;
    private readonly OperationLogService _logService;

    public AccountController(
        LibraryDbContext context,
        PasswordService passwordService,
        OperationLogService logService)
    {
        _context = context;
        _passwordService = passwordService;
        _logService = logService;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Login == model.Login);

        if (user == null)
        {
            ModelState.AddModelError("", "Неверный логин или пароль.");
            return View(model);
        }

        var passwordValid = _passwordService.VerifyPassword(
            user,
            model.Password,
            user.PasswordHash);

        if (!passwordValid)
        {
            ModelState.AddModelError("", "Неверный логин или пароль.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.UserId.ToString()),

            new Claim(
                ClaimTypes.Name,
                user.Login),

            new Claim(
                ClaimTypes.Role,
                user.Role.Name),

            new Claim(
                "FullName",
                $"{user.LastName} {user.FirstName}")
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal);

        user.LastLoginAt = DateTime.Now;

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            user.UserId,
            "Login",
            "User",
            user.UserId.ToString(),
            $"Пользователь \"{user.Login}\" вошёл в систему");

        return RedirectToAction(
            "Index",
            "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var loginExists = await _context.Users
            .AnyAsync(u => u.Login == model.Login);

        if (loginExists)
        {
            ModelState.AddModelError(
                "",
                "Пользователь с таким логином уже существует.");

            return View(model);
        }

        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == model.Email);

        if (emailExists)
        {
            ModelState.AddModelError(
                "",
                "Пользователь с таким Email уже существует.");

            return View(model);
        }

        var readerRole = await _context.Roles
            .FirstOrDefaultAsync(r => r.Name == "Reader");

        if (readerRole == null)
        {
            ModelState.AddModelError(
                "",
                "Роль Reader не найдена.");

            return View(model);
        }

        var user = new User
        {
            Login = model.Login,
            Email = model.Email,
            FirstName = model.FirstName,
            LastName = model.LastName,
            MiddleName = model.MiddleName,
            RoleId = readerRole.RoleId,
            Status = "Active",
            CreatedAt = DateTime.Now
        };

        user.PasswordHash = _passwordService.HashPassword(
            user,
            model.Password);

        _context.Users.Add(user);

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            user.UserId,
            "Register",
            "User",
            user.UserId.ToString(),
            $"Зарегистрирован пользователь \"{user.Login}\"");

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.UserId.ToString()),

            new Claim(
                ClaimTypes.Name,
                user.Login),

            new Claim(
                ClaimTypes.Role,
                readerRole.Name)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return RedirectToAction(
            "Index",
            "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        var userIdClaim = User.FindFirst(
            ClaimTypes.NameIdentifier);

        var userLogin = User.Identity?.Name;

        if (userIdClaim != null)
        {
            await _logService.LogAsync(
                int.Parse(userIdClaim.Value),
                "Logout",
                "User",
                userIdClaim.Value,
                $"Пользователь \"{userLogin}\" вышел из системы");
        }

        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction(
            "Index",
            "Home");
    }
}