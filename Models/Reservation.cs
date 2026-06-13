using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Index("BookId", Name = "IX_Reservations_BookId")]
[Index("UserId", Name = "IX_Reservations_UserId")]
public partial class Reservation
{
    [Key]
    public int ReservationId { get; set; }

    public int BookId { get; set; }

    public int UserId { get; set; }

    [Precision(0)]
    public DateTime ReservedAt { get; set; }

    [Precision(0)]
    public DateTime? ExpiresAt { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = null!;

    [Precision(0)]
    public DateTime? FulfilledAt { get; set; }

    [Precision(0)]
    public DateTime? CancelledAt { get; set; }

    public int? ProcessedByUserId { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }

    [ForeignKey("BookId")]
    [InverseProperty("Reservations")]
    public virtual Book Book { get; set; } = null!;

    [ForeignKey("ProcessedByUserId")]
    [InverseProperty("ReservationProcessedByUsers")]
    public virtual User? ProcessedByUser { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("ReservationUsers")]
    public virtual User User { get; set; } = null!;
}
