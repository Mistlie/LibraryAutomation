using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Index("BookCopyId", Name = "IX_Loans_BookCopyId")]
[Index("UserId", Name = "IX_Loans_UserId")]
public partial class Loan
{
    [Key]
    public int LoanId { get; set; }

    public int BookCopyId { get; set; }

    public int UserId { get; set; }

    public int IssuedByUserId { get; set; }

    public int? ReturnedByUserId { get; set; }

    [Precision(0)]
    public DateTime IssuedAt { get; set; }

    [Precision(0)]
    public DateTime DueDate { get; set; }

    [Precision(0)]
    public DateTime? ReturnedAt { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = null!;

    [StringLength(500)]
    public string? Comment { get; set; }

    [ForeignKey("BookCopyId")]
    [InverseProperty("Loan")]
    public virtual BookCopy BookCopy { get; set; } = null!;

    [ForeignKey("IssuedByUserId")]
    [InverseProperty("LoanIssuedByUsers")]
    public virtual User IssuedByUser { get; set; } = null!;

    [ForeignKey("ReturnedByUserId")]
    [InverseProperty("LoanReturnedByUsers")]
    public virtual User? ReturnedByUser { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("LoanUsers")]
    public virtual User User { get; set; } = null!;
}
