using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Library.Models;

[Index("CreatedAt", Name = "IX_OperationLogs_CreatedAt")]
[Index("UserId", Name = "IX_OperationLogs_UserId")]
public partial class OperationLog
{
    [Key]
    public long OperationLogId { get; set; }

    public int? UserId { get; set; }

    [StringLength(50)]
    public string OperationType { get; set; } = null!;

    [StringLength(50)]
    public string EntityName { get; set; } = null!;

    [StringLength(50)]
    public string? EntityId { get; set; }

    [StringLength(1000)]
    public string Description { get; set; } = null!;

    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("OperationLogs")]
    public virtual User? User { get; set; }
}
