using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Index("InventoryNumber", Name = "UQ_BookCopies_InventoryNumber", IsUnique = true)]
public partial class BookCopy
{
    [Key]
    public int BookCopyId { get; set; }

    public int BookId { get; set; }

    [StringLength(50)]
    public string InventoryNumber { get; set; } = null!;

    [StringLength(20)]
    public string Status { get; set; } = null!;

    public DateOnly? AcquisitionDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("BookId")]
    [InverseProperty("BookCopies")]
    public virtual Book Book { get; set; } = null!;

    [InverseProperty("BookCopy")]
    public virtual Loan? Loan { get; set; }
}
