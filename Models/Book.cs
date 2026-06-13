using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Index("Title", "AuthorId", Name = "UQ_Books_Title_Author", IsUnique = true)]
public partial class Book
{
    [Key]
    public int BookId { get; set; }

    [StringLength(300)]
    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public short? YearPublished { get; set; }

    public int AuthorId { get; set; }

    public int GenreId { get; set; }

    [Column("ISBN")]
    [StringLength(20)]
    public string? Isbn { get; set; }

    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("AuthorId")]
    [InverseProperty("Books")]
    public virtual Author Author { get; set; } = null!;

    [InverseProperty("Book")]
    public virtual ICollection<BookCopy> BookCopies { get; set; } = new List<BookCopy>();

    [ForeignKey("GenreId")]
    [InverseProperty("Books")]
    public virtual Genre Genre { get; set; } = null!;

    [InverseProperty("Book")]
    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
