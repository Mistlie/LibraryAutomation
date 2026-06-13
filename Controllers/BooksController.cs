using Library.Data;
using Library.Models;
using Library.Services;
using Library.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Controllers;

public class BooksController : Controller
{
    private readonly LibraryDbContext _context;
    private readonly OperationLogService _logService;

    public BooksController(
        LibraryDbContext context,
        OperationLogService logService)
    {
        _context = context;
        _logService = logService;
    }

    public async Task<IActionResult> Index(
        string? search,
        int? genreId,
        bool onlyAvailable = false)
    {
        ViewBag.Genres = await _context.Genres
            .OrderBy(g => g.Name)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.GenreId = genreId;
        ViewBag.OnlyAvailable = onlyAvailable;

        var query = _context.Books
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.BookCopies)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(b =>
                b.Title.Contains(search) ||
                b.Author.FullName.Contains(search) ||
                (b.Isbn != null &&
                b.Isbn.Contains(search)));
        }

        if (genreId.HasValue)
        {
            query = query.Where(b =>
                b.GenreId == genreId.Value);
        }

        if (onlyAvailable)
        {
            query = query.Where(b =>
                b.BookCopies.Any(c =>
                    c.Status == "Available"));
        }

        var books = await query
            .OrderBy(b => b.Title)
            .ToListAsync();

        return View(books);
    }

    public async Task<IActionResult> Details(int id)
    {
        var book = await _context.Books
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.BookCopies)
            .FirstOrDefaultAsync(b => b.BookId == id);

        if (book == null)
        {
            return NotFound();
        }

        var model = new BookDetailsViewModel
        {
            Book = book,

            TotalCopies = book.BookCopies.Count,

            AvailableCopies = book.BookCopies.Count(c =>
                c.Status == "Available"),

            IssuedCopies = book.BookCopies.Count(c =>
                c.Status == "Issued")
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Reserve(int id)
    {
        if (!User.Identity!.IsAuthenticated)
        {
            return RedirectToAction(
                "Login",
                "Account");
        }

        var book = await _context.Books
            .Include(b => b.BookCopies)
            .FirstOrDefaultAsync(b => b.BookId == id);

        if (book == null)
        {
            return NotFound();
        }

        var availableCopies = book.BookCopies.Count(c =>
            c.Status == "Available");

        if (availableCopies > 0)
        {
            TempData["Error"] =
                "Книга есть в наличии и не требует резервирования.";

            return RedirectToAction(
                "Details",
                new { id });
        }

        var userId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        var alreadyReserved = await _context.Reservations
            .AnyAsync(r =>
                r.BookId == id &&
                r.UserId == userId &&
                r.Status == "Active");

        if (alreadyReserved)
        {
            TempData["Error"] =
                "Вы уже забронировали эту книгу.";

            return RedirectToAction(
                "Details",
                new { id });
        }

        var reservation = new Reservation
        {
            BookId = id,
            UserId = userId,
            ReservedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddDays(3),
            Status = "Active",
            Comment = "Резервирование"
        };

        _context.Reservations.Add(reservation);

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            userId,
            "Create",
            "Reservation",
            reservation.ReservationId.ToString(),
            $"Забронирована книга \"{book.Title}\"");

        TempData["Success"] =
            "Книга успешно забронирована.";

        return RedirectToAction(
            "Details",
            new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RequestBook(int id)
    {
        if (!User.Identity!.IsAuthenticated)
        {
            return RedirectToAction(
                "Login",
                "Account");
        }

        var book = await _context.Books
            .FirstOrDefaultAsync(b => b.BookId == id);

        if (book == null)
        {
            return NotFound();
        }

        var userId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        var alreadyExists = await _context.Reservations
            .AnyAsync(r =>
                r.BookId == id &&
                r.UserId == userId &&
                r.Status == "Active");

        if (alreadyExists)
        {
            TempData["Error"] =
                "У вас уже есть активная заявка на эту книгу.";

            return RedirectToAction(
                "Details",
                new { id });
        }

        var reservation = new Reservation
        {
            BookId = id,
            UserId = userId,
            ReservedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddDays(3),
            Status = "Active",
            Comment = "Заявка на получение"
        };

        _context.Reservations.Add(reservation);

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            userId,
            "Create",
            "Reservation",
            reservation.ReservationId.ToString(),
            $"Создана заявка на получение книги \"{book.Title}\"");

        TempData["Success"] =
            "Заявка на получение успешно отправлена.";

        return RedirectToAction(
            "Details",
            new { id });
    }
}