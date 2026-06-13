using Library.Data;
using Library.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Library.Controllers;

[Authorize(Roles = "Reader")]
public class ReservationsController : Controller
{
    private readonly LibraryDbContext _context;
    private readonly OperationLogService _logService;

    public ReservationsController(
        LibraryDbContext context,
        OperationLogService logService)
    {
        _context = context;
        _logService = logService;
    }

    public async Task<IActionResult> My()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!
                .Value);

        var reservations = await _context.Reservations
            .Include(r => r.Book)
            .ThenInclude(b => b.Author)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.ReservedAt)
            .ToListAsync();

        return View(reservations);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!
                .Value);

        var reservation = await _context.Reservations
            .Include(r => r.Book)
            .FirstOrDefaultAsync(r =>
                r.ReservationId == id &&
                r.UserId == userId);

        if (reservation == null)
        {
            return NotFound();
        }

        reservation.Status = "Cancelled";
        reservation.CancelledAt = DateTime.Now;

        await _context.SaveChangesAsync();

        await _logService.LogAsync(
            userId,
            "Cancel",
            "Reservation",
            reservation.ReservationId.ToString(),
            $"Отменено бронирование книги \"{reservation.Book.Title}\"");

        return RedirectToAction(nameof(My));
    }
}