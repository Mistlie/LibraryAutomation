using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Index("FullName", Name = "UQ_Authors_FullName", IsUnique = true)]
public partial class Author
{
    [Key]
    public int AuthorId { get; set; }

    [StringLength(200)]
    public string FullName { get; set; } = null!;

    [InverseProperty("Author")]
    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
}
