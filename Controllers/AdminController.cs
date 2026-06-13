using Library.Data;
using Library.Models;
using Library.ViewModels;
using Library.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace Library.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly LibraryDbContext _context;
    private readonly OperationLogService _logService;

    public AdminController(
        LibraryDbContext context,
        OperationLogService logService)
    {
        _context = context;
        _logService = logService;
    }

    public async Task<IActionResult> Books()
    {
        var books = await _context.Books
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.BookCopies)
            .OrderBy(b => b.Title)
            .ToListAsync();

        return View(books);
    }

    [HttpGet]
    public async Task<IActionResult> CreateBook()
    {
        ViewBag.Authors = new SelectList(
            await _context.Authors.ToListAsync(),
            "AuthorId",
            "FullName");

        ViewBag.Genres = new SelectList(
            await _context.Genres.ToListAsync(),
            "GenreId",
            "Name");

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateBook(
        CreateBookViewModel model)
    {
        var normalizedTitle =
            model.Title.Trim().ToLower();

        var bookExists = await _context.Books
            .AnyAsync(b =>
                b.Title.ToLower() == normalizedTitle &&
                b.AuthorId == model.AuthorId);

        if (bookExists)
        {
            ModelState.AddModelError(
                nameof(model.Title),
                "Книга с таким названием и автором уже зарегистрирована в системе.");
        }

        if (!string.IsNullOrWhiteSpace(model.Isbn))
        {
            var isbnExists = await _context.Books
                .AnyAsync(b => b.Isbn == model.Isbn);

            if (isbnExists)
            {
                ModelState.AddModelError(
                    nameof(model.Isbn),
                    "Книга с таким ISBN уже зарегистрирована в системе.");
            }
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Authors = new SelectList(
                await _context.Authors.ToListAsync(),
                "AuthorId",
                "FullName");

            ViewBag.Genres = new SelectList(
                await _context.Genres.ToListAsync(),
                "GenreId",
                "Name");

            return View(model);
        }

        var book = new Book
        {
            Title = model.Title,
            Description = model.Description,
            YearPublished = model.YearPublished,
            Isbn = model.Isbn,
            AuthorId = model.AuthorId,
            GenreId = model.GenreId,
            CreatedAt = DateTime.Now
        };

        _context.Books.Add(book);

        await _context.SaveChangesAsync();

        for (int i = 1; i <= model.CopiesCount; i++)
        {
            var copy = new BookCopy
            {
                BookId = book.BookId,
                InventoryNumber =
                    $"INV-{DateTime.Now:yyyyMMddHHmmss}-{i}",
                Status = "Available",
                CreatedAt = DateTime.Now
            };

            _context.BookCopies.Add(copy);
        }

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Create",
            "Book",
            book.BookId.ToString(),
            $"Создана книга \"{book.Title}\"");

        TempData["Success"] =
            $"Книга успешно добавлена. Создано экземпляров: {model.CopiesCount}.";

        return RedirectToAction(nameof(Books));
    }

    public async Task<IActionResult> BookCopies(int id)
    {
        var book = await _context.Books
            .Include(b => b.Author)
            .Include(b => b.BookCopies)
            .FirstOrDefaultAsync(b => b.BookId == id);

        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    [HttpPost]
    public async Task<IActionResult> AddCopy(int id)
    {
        var book = await _context.Books
            .FirstOrDefaultAsync(b => b.BookId == id);

        if (book == null)
        {
            return NotFound();
        }

        var copy = new BookCopy
        {
            BookId = book.BookId,
            InventoryNumber =
                $"INV-{DateTime.Now:yyyyMMddHHmmssfff}",
            Status = "Available",
            CreatedAt = DateTime.Now
        };

        _context.BookCopies.Add(copy);

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Create",
            "BookCopy",
            copy.BookCopyId.ToString(),
            $"Добавлен экземпляр книги \"{book.Title}\"");

        TempData["Success"] =
            "Экземпляр успешно добавлен.";

        return RedirectToAction(nameof(BookCopies),
            new { id = book.BookId });
    }

    public async Task<IActionResult> Authors()
    {
        var authors = await _context.Authors
            .Include(a => a.Books)
            .OrderBy(a => a.FullName)
            .ToListAsync();

        return View(authors);
    }

    [HttpGet]
    public IActionResult CreateAuthor()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateAuthor(
        CreateAuthorViewModel model)
    {
        var normalizedName =
            model.FullName.Trim().ToLower();

        var authorExists = await _context.Authors
            .AnyAsync(a =>
                a.FullName.ToLower() == normalizedName);

        if (authorExists)
        {
            ModelState.AddModelError(
                nameof(model.FullName),
                "Автор уже существует в системе.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var author = new Author
        {
            FullName = model.FullName.Trim()
        };

        _context.Authors.Add(author);

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Create",
            "Author",
            author.AuthorId.ToString(),
            $"Создан автор \"{author.FullName}\"");

        TempData["Success"] =
            "Автор успешно добавлен.";

        return RedirectToAction(nameof(Authors));
    }

    [HttpGet]
    public async Task<IActionResult> EditAuthor(int id)
    {
        var author = await _context.Authors
            .FirstOrDefaultAsync(a =>
                a.AuthorId == id);

        if (author == null)
        {
            return NotFound();
        }

        var model = new EditAuthorViewModel
        {
            AuthorId = author.AuthorId,
            FullName = author.FullName
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> EditAuthor(
        EditAuthorViewModel model)
    {
        var exists = await _context.Authors
            .AnyAsync(a =>
                a.AuthorId != model.AuthorId &&
                a.FullName.ToLower() ==
                model.FullName.Trim().ToLower());

        if (exists)
        {
            ModelState.AddModelError(
                nameof(model.FullName),
                "Автор уже существует.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var author = await _context.Authors
            .FirstOrDefaultAsync(a =>
                a.AuthorId == model.AuthorId);

        if (author == null)
        {
            return NotFound();
        }

        author.FullName = model.FullName.Trim();

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Update",
            "Author",
            author.AuthorId.ToString(),
            $"Изменён автор \"{author.FullName}\"");

        TempData["Success"] =
            "Автор успешно обновлён.";

        return RedirectToAction(nameof(Authors));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAuthor(int id)
    {
        var author = await _context.Authors
            .Include(a => a.Books)
            .FirstOrDefaultAsync(a =>
                a.AuthorId == id);

        if (author == null)
        {
            return NotFound();
        }

        if (author.Books.Any())
        {
            TempData["Error"] =
                "Нельзя удалить автора, так как с ним связаны книги.";

            return RedirectToAction(nameof(Authors));
        }

        var authorName = author.FullName;

        _context.Authors.Remove(author);

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Delete",
            "Author",
            id.ToString(),
            $"Удалён автор \"{authorName}\"");

        TempData["Success"] =
            "Автор успешно удалён.";

        return RedirectToAction(nameof(Authors));
    }

    public async Task<IActionResult> Genres()
    {
        var genres = await _context.Genres
            .Include(g => g.Books)
            .OrderBy(g => g.Name)
            .ToListAsync();

        return View(genres);
    }

    [HttpGet]
    public IActionResult CreateGenre()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateGenre(
        CreateGenreViewModel model)
    {
        var normalizedName =
            model.Name.Trim().ToLower();

        var genreExists = await _context.Genres
            .AnyAsync(g =>
                g.Name.ToLower() == normalizedName);

        if (genreExists)
        {
            ModelState.AddModelError(
                nameof(model.Name),
                "Жанр уже существует в системе.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var genre = new Genre
        {
            Name = model.Name.Trim()
        };

        _context.Genres.Add(genre);

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Create",
            "Genre",
            genre.GenreId.ToString(),
            $"Создан жанр \"{genre.Name}\"");

        TempData["Success"] =
            "Жанр успешно добавлен.";

        return RedirectToAction(nameof(Genres));
    }

    [HttpGet]
    public async Task<IActionResult> EditGenre(int id)
    {
        var genre = await _context.Genres
            .FirstOrDefaultAsync(g =>
                g.GenreId == id);

        if (genre == null)
        {
            return NotFound();
        }

        var model = new EditGenreViewModel
        {
            GenreId = genre.GenreId,
            Name = genre.Name
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> EditGenre(
        EditGenreViewModel model)
    {
        var exists = await _context.Genres
            .AnyAsync(g =>
                g.GenreId != model.GenreId &&
                g.Name.ToLower() ==
                model.Name.Trim().ToLower());

        if (exists)
        {
            ModelState.AddModelError(
                nameof(model.Name),
                "Жанр уже существует.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var genre = await _context.Genres
            .FirstOrDefaultAsync(g =>
                g.GenreId == model.GenreId);

        if (genre == null)
        {
            return NotFound();
        }

        genre.Name = model.Name.Trim();

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Update",
            "Genre",
            genre.GenreId.ToString(),
            $"Изменён жанр \"{genre.Name}\"");

        TempData["Success"] =
            "Жанр успешно обновлён.";

        return RedirectToAction(nameof(Genres));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteGenre(int id)
    {
        var genre = await _context.Genres
            .Include(g => g.Books)
            .FirstOrDefaultAsync(g =>
                g.GenreId == id);

        if (genre == null)
        {
            return NotFound();
        }

        if (genre.Books.Any())
        {
            TempData["Error"] =
                "Нельзя удалить жанр, так как он используется книгами.";

            return RedirectToAction(nameof(Genres));
        }

        var genreName = genre.Name;

        _context.Genres.Remove(genre);

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Delete",
            "Genre",
            id.ToString(),
            $"Удалён жанр \"{genreName}\"");

        TempData["Success"] =
            "Жанр успешно удалён.";

        return RedirectToAction(nameof(Genres));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCopy(int id)
    {
        var copy = await _context.BookCopies
            .FirstOrDefaultAsync(c =>
                c.BookCopyId == id);

        if (copy == null)
        {
            return NotFound();
        }

        if (copy.Status != "Available")
        {
            TempData["Error"] =
                "Можно удалить только доступный экземпляр.";

            return RedirectToAction(
                nameof(BookCopies),
                new { id = copy.BookId });
        }

        var hasLoans = await _context.Loans
            .AnyAsync(l =>
                l.BookCopyId == copy.BookCopyId);

        if (hasLoans)
        {
            TempData["Error"] =
                "Нельзя удалить экземпляр, участвовавший в выдачах.";

            return RedirectToAction(
                nameof(BookCopies),
                new { id = copy.BookId });
        }

        var book = await _context.Books
            .FirstAsync(b => b.BookId == copy.BookId);

        _context.BookCopies.Remove(copy);

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Delete",
            "BookCopy",
            id.ToString(),
            $"Удалён экземпляр книги \"{book.Title}\"");

        TempData["Success"] =
            "Экземпляр успешно удалён.";

        return RedirectToAction(
            nameof(BookCopies),
            new { id = copy.BookId });
    }

    [HttpGet]
    public async Task<IActionResult> EditBook(int id)
    {
        var book = await _context.Books
            .FirstOrDefaultAsync(b => b.BookId == id);

        if (book == null)
        {
            return NotFound();
        }

        ViewBag.Authors = new SelectList(
            await _context.Authors.ToListAsync(),
            "AuthorId",
            "FullName");

        ViewBag.Genres = new SelectList(
            await _context.Genres.ToListAsync(),
            "GenreId",
            "Name");

        var model = new EditBookViewModel
        {
            BookId = book.BookId,
            Title = book.Title,
            Description = book.Description,
            YearPublished = book.YearPublished,
            Isbn = book.Isbn,
            AuthorId = book.AuthorId,
            GenreId = book.GenreId
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> EditBook(
        EditBookViewModel model)
    {
        var duplicateBook = await _context.Books
            .AnyAsync(b =>
                b.BookId != model.BookId &&
                b.Title.ToLower() == model.Title.Trim().ToLower() &&
                b.AuthorId == model.AuthorId);

        if (duplicateBook)
        {
            ModelState.AddModelError(
                nameof(model.Title),
                "Книга с таким названием и автором уже существует.");
        }

        if (!string.IsNullOrWhiteSpace(model.Isbn))
        {
            var duplicateIsbn = await _context.Books
                .AnyAsync(b =>
                    b.BookId != model.BookId &&
                    b.Isbn == model.Isbn);

            if (duplicateIsbn)
            {
                ModelState.AddModelError(
                    nameof(model.Isbn),
                    "Книга с таким ISBN уже существует.");
            }
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Authors = new SelectList(
                await _context.Authors.ToListAsync(),
                "AuthorId",
                "FullName");

            ViewBag.Genres = new SelectList(
                await _context.Genres.ToListAsync(),
                "GenreId",
                "Name");

            return View(model);
        }

        var book = await _context.Books
            .FirstOrDefaultAsync(b =>
                b.BookId == model.BookId);

        if (book == null)
        {
            return NotFound();
        }

        book.Title = model.Title.Trim();
        book.Description = model.Description;
        book.YearPublished = model.YearPublished;
        book.Isbn = model.Isbn;
        book.AuthorId = model.AuthorId;
        book.GenreId = model.GenreId;
        book.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Update",
            "Book",
            book.BookId.ToString(),
            $"Изменена книга \"{book.Title}\"");

        TempData["Success"] =
            "Книга успешно обновлена.";

        return RedirectToAction(nameof(Books));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSelectedCopies(
        int bookId,
        List<int> selectedCopies)
    {
        if (selectedCopies == null || !selectedCopies.Any())
        {
            TempData["Error"] =
                "Не выбрано ни одного экземпляра.";

            return RedirectToAction(
                nameof(BookCopies),
                new { id = bookId });
        }

        int deletedCount = 0;
        int skippedCount = 0;

        foreach (var copyId in selectedCopies)
        {
            var copy = await _context.BookCopies
                .FirstOrDefaultAsync(c =>
                    c.BookCopyId == copyId);

            if (copy == null)
            {
                skippedCount++;
                continue;
            }

            if (copy.Status != "Available")
            {
                skippedCount++;
                continue;
            }

            var hasLoans = await _context.Loans
                .AnyAsync(l =>
                    l.BookCopyId == copy.BookCopyId);

            if (hasLoans)
            {
                skippedCount++;
                continue;
            }

            _context.BookCopies.Remove(copy);
            deletedCount++;
        }

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Delete",
            "BookCopy",
            null,
            $"Массовое удаление экземпляров. Удалено: {deletedCount}");

        TempData["Success"] =
            $"Удалено экземпляров: {deletedCount}. Не удалось удалить: {skippedCount}.";

        return RedirectToAction(
            nameof(BookCopies),
            new { id = bookId });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteBook(int id)
    {
        var book = await _context.Books
            .Include(b => b.BookCopies)
            .FirstOrDefaultAsync(b => b.BookId == id);

        if (book == null)
        {
            return NotFound();
        }

        if (book.BookCopies.Any())
        {
            TempData["Error"] =
                "Нельзя удалить книгу, пока существуют её экземпляры.";

            return RedirectToAction(nameof(Books));
        }

        var hasReservations = await _context.Reservations
            .AnyAsync(r => r.BookId == id);

        if (hasReservations)
        {
            TempData["Error"] =
                "Нельзя удалить книгу, так как существует история бронирований.";

            return RedirectToAction(nameof(Books));
        }

        var hasLoans = await _context.Loans
            .Include(l => l.BookCopy)
            .AnyAsync(l => l.BookCopy.BookId == id);

        if (hasLoans)
        {
            TempData["Error"] =
                "Нельзя удалить книгу, так как существует история выдач.";

            return RedirectToAction(nameof(Books));
        }

        var bookTitle = book.Title;

        _context.Books.Remove(book);

        await _context.SaveChangesAsync();

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        await _logService.LogAsync(
            currentUserId,
            "Delete",
            "Book",
            id.ToString(),
            $"Удалена книга \"{bookTitle}\"");

        TempData["Success"] =
            "Книга успешно удалена.";

        return RedirectToAction(nameof(Books));
    }

    public async Task<IActionResult> Users()
    {
        var users = await _context.Users
            .Include(u => u.Role)
            .OrderBy(u => u.Login)
            .ToListAsync();

        return View(users);
    }

    [HttpGet]
    public async Task<IActionResult> EditUser(int id)
    {
        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u =>
                u.UserId == id);

        if (user == null)
        {
            return NotFound();
        }

        ViewBag.Roles = new SelectList(
            await _context.Roles.ToListAsync(),
            "RoleId",
            "Name");

        var model = new EditUserViewModel
        {
            UserId = user.UserId,
            Login = user.Login,
            Email = user.Email,
            FullName =
                $"{user.LastName} {user.FirstName} {user.MiddleName}",
            RoleId = user.RoleId,
            Status = user.Status
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> EditUser(
        EditUserViewModel model)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.UserId == model.UserId);

        if (user == null)
        {
            return NotFound();
        }

        var currentUserId = int.Parse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)!
                .Value);

        if (user.UserId == currentUserId)
        {
            if (model.Status == "Blocked")
            {
                ModelState.AddModelError(
                    "",
                    "Нельзя заблокировать собственную учетную запись.");
            }

            var adminRole = await _context.Roles
                .FirstAsync(r => r.Name == "Admin");

            if (model.RoleId != adminRole.RoleId)
            {
                ModelState.AddModelError(
                    "",
                    "Нельзя снять с себя роль администратора.");
            }
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Roles = new SelectList(
                await _context.Roles.ToListAsync(),
                "RoleId",
                "Name");

            return View(model);
        }

        user.RoleId = model.RoleId;
        user.Status = model.Status;
        user.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        var role = await _context.Roles
            .FirstAsync(r => r.RoleId == user.RoleId);

        await _logService.LogAsync(
            currentUserId,
            "Update",
            "User",
            user.UserId.ToString(),
            $"Изменён пользователь \"{user.Login}\". Роль: {role.Name}. Статус: {user.Status}");

        TempData["Success"] =
            "Пользователь успешно обновлён.";

        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> OperationLogs()
    {
        var logs = await _context.OperationLogs
            .Include(l => l.User)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();

        return View(logs);
    }
}