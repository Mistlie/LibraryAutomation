using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Keyless]
public partial class VwActiveLoan
{
    public int LoanId { get; set; }

    public int BookCopyId { get; set; }

    [StringLength(50)]
    public string InventoryNumber { get; set; } = null!;

    public int BookId { get; set; }

    [StringLength(300)]
    public string Title { get; set; } = null!;

    public int UserId { get; set; }

    [StringLength(302)]
    public string ReaderName { get; set; } = null!;

    [Precision(0)]
    public DateTime IssuedAt { get; set; }

    [Precision(0)]
    public DateTime DueDate { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = null!;
}
