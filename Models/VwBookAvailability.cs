using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Keyless]
public partial class VwBookAvailability
{
    public int BookId { get; set; }

    [StringLength(300)]
    public string Title { get; set; } = null!;

    [StringLength(200)]
    public string Author { get; set; } = null!;

    [StringLength(100)]
    public string Genre { get; set; } = null!;

    public short? YearPublished { get; set; }

    public int? TotalCopies { get; set; }

    public int? AvailableCopies { get; set; }

    public int? IssuedCopies { get; set; }

    public int? ReservedCopies { get; set; }
}
