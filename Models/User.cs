using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Index("Email", Name = "UQ_Users_Email", IsUnique = true)]
[Index("Login", Name = "UQ_Users_Login", IsUnique = true)]
public partial class User
{
    [Key]
    public int UserId { get; set; }

    [StringLength(100)]
    public string Login { get; set; } = null!;

    [StringLength(500)]
    public string PasswordHash { get; set; } = null!;

    [StringLength(256)]
    public string Email { get; set; } = null!;

    [StringLength(100)]
    public string FirstName { get; set; } = null!;

    [StringLength(100)]
    public string LastName { get; set; } = null!;

    [StringLength(100)]
    public string? MiddleName { get; set; }

    public int RoleId { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = null!;

    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    [Precision(0)]
    public DateTime? LastLoginAt { get; set; }

    [InverseProperty("IssuedByUser")]
    public virtual ICollection<Loan> LoanIssuedByUsers { get; set; } = new List<Loan>();

    [InverseProperty("ReturnedByUser")]
    public virtual ICollection<Loan> LoanReturnedByUsers { get; set; } = new List<Loan>();

    [InverseProperty("User")]
    public virtual ICollection<Loan> LoanUsers { get; set; } = new List<Loan>();

    [InverseProperty("User")]
    public virtual ICollection<OperationLog> OperationLogs { get; set; } = new List<OperationLog>();

    [InverseProperty("ProcessedByUser")]
    public virtual ICollection<Reservation> ReservationProcessedByUsers { get; set; } = new List<Reservation>();

    [InverseProperty("User")]
    public virtual ICollection<Reservation> ReservationUsers { get; set; } = new List<Reservation>();

    [ForeignKey("RoleId")]
    [InverseProperty("Users")]
    public virtual Role Role { get; set; } = null!;
}
