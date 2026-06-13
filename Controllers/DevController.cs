using Library.Models;
using Library.Services;
using Microsoft.AspNetCore.Mvc;

namespace Library.Controllers;

public class DevController : Controller
{
    private readonly PasswordService _passwordService;

    public DevController(PasswordService passwordService)
    {
        _passwordService = passwordService;
    }

    public IActionResult Hash()
    {
        var user = new User();

        var result = new
        {
            Admin = _passwordService.HashPassword(user, "Admin123!"),
            Librarian = _passwordService.HashPassword(user, "Librarian123!"),
            Reader = _passwordService.HashPassword(user, "Reader123!")
        };

        return Json(result);
    }
}