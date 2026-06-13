using Library.Models;

namespace Library.ViewModels;

public class BookDetailsViewModel
{
    public Book Book { get; set; } = null!;

    public int TotalCopies { get; set; }

    public int AvailableCopies { get; set; }

    public int IssuedCopies { get; set; }
}