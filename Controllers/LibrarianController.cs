using Library.Data;
using Library.Models;
using Library.Services;
using Library.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Library.Controllers;

[Authorize(Roles = "Librarian,Admin")]
public class LibrarianController : Controller
{
    private readonly LibraryDbContext _context;
    private readonly OperationLogService _logService;

    public LibrarianController(
        LibraryDbContext context,
        OperationLogService logService)
    {
        _context = context;
        _logService = logService;
    }

    public async Task<IActionResult> Reservations()
    {
        var reservations = await _context.Reservations
            .Include(r => r.User)
            .Include(r => r.Book)
            .ThenInclude(b => b.Author)
            .OrderByDescending(r => r.ReservedAt)
            .ToListAsync();

        return View(reservations);
    }

    [HttpPost]
    public async Task<IActionResult> ApproveReservation(int id)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Book)
            .FirstOrDefaultAsync(r =>
                r.ReservationId == id);

        if (reservation == null)
        {
            return NotFound();
        }

        if (reservation.Status != "Active")
        {
            return RedirectToAction(nameof(Reservations));
        }

        reservation.Status = "Approved";

        var librarianId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!
                .Value);

        reservation.ProcessedByUserId = librarianId;

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            librarianId,
            "Approve",
            "Reservation",
            reservation.ReservationId.ToString(),
            $"Одобрена заявка на книгу \"{reservation.Book.Title}\"");

        TempData["Success"] =
            "Заявка успешно одобрена.";

        return RedirectToAction(nameof(Reservations));
    }

    [HttpGet]
    public async Task<IActionResult> IssueBook(int id)
    {
        var reservation = await _context.Reservations
            .Include(r => r.User)
            .Include(r => r.Book)
            .FirstOrDefaultAsync(r =>
                r.ReservationId == id);

        if (reservation == null)
        {
            return NotFound();
        }

        var model = new IssueBookViewModel
        {
            ReservationId = reservation.ReservationId,
            BookTitle = reservation.Book.Title,
            ReaderName =
                $"{reservation.User.LastName} {reservation.User.FirstName}",
            DueDate = DateTime.Today.AddDays(14)
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> IssueBook(
        IssueBookViewModel model)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Book)
            .FirstOrDefaultAsync(r =>
                r.ReservationId == model.ReservationId);

        if (reservation == null)
        {
            return NotFound();
        }

        if (reservation.Status != "Approved")
        {
            return RedirectToAction(nameof(Reservations));
        }

        var bookCopy = await _context.BookCopies
            .FirstOrDefaultAsync(c =>
                c.BookId == reservation.BookId &&
                c.Status == "Available");

        if (bookCopy == null)
        {
            TempData["Success"] =
                "Нет доступных экземпляров книги.";

            return RedirectToAction(nameof(Reservations));
        }

        var librarianId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!
                .Value);

        var loan = new Loan
        {
            BookCopyId = bookCopy.BookCopyId,
            UserId = reservation.UserId,
            IssuedByUserId = librarianId,
            IssuedAt = DateTime.Now,
            DueDate = model.DueDate,
            Status = "Active"
        };

        _context.Loans.Add(loan);

        bookCopy.Status = "Issued";

        reservation.Status = "Fulfilled";

        reservation.FulfilledAt = DateTime.Now;

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            librarianId,
            "Issue",
            "Loan",
            loan.LoanId.ToString(),
            $"Выдана книга \"{reservation.Book.Title}\" пользователю #{reservation.UserId}");

        TempData["Success"] =
            "Книга успешно выдана.";

        return RedirectToAction(nameof(Reservations));
    }

    public async Task<IActionResult> Returns()
    {
        var loans = await _context.Loans
            .Include(l => l.User)
            .Include(l => l.BookCopy)
            .ThenInclude(c => c.Book)
            .OrderByDescending(l => l.IssuedAt)
            .Where(l => l.Status == "Active")
            .ToListAsync();

        return View(loans);
    }

    [HttpPost]
    public async Task<IActionResult> ReturnBook(int id)
    {
        var loan = await _context.Loans
            .Include(l => l.BookCopy)
            .ThenInclude(c => c.Book)
            .FirstOrDefaultAsync(l => l.LoanId == id);

        if (loan == null)
        {
            return NotFound();
        }

        var librarianId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!
                .Value);

        loan.Status = "Returned";
        loan.ReturnedAt = DateTime.Now;

        loan.BookCopy.Status = "Available";

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            librarianId,
            "Return",
            "Loan",
            loan.LoanId.ToString(),
            $"Возвращена книга \"{loan.BookCopy.Book.Title}\"");

        TempData["Success"] =
            "Книга успешно возвращена.";

        return RedirectToAction(nameof(Returns));
    }
}