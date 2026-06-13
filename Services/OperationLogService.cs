using Library.Data;
using Library.Models;

namespace Library.Services;

public class OperationLogService
{
    private readonly LibraryDbContext _context;

    public OperationLogService(
        LibraryDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(
        int? userId,
        string operationType,
        string entityName,
        string? entityId,
        string description)
    {
        var log = new OperationLog
        {
            UserId = userId,
            OperationType = operationType,
            EntityName = entityName,
            EntityId = entityId,
            Description = description,
            CreatedAt = DateTime.Now
        };

        _context.OperationLogs.Add(log);

        await _context.SaveChangesAsync();
    }
}