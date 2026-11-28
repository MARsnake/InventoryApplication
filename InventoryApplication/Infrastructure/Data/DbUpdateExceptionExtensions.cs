using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventoryApplication.Infrastructure.Data;

/// <summary>
/// تشخیص خطاهای محدودیت دیتابیس PostgreSQL
/// (برای حالتی که دو درخواست هم‌زمان از چک‌های سرویس عبور کنند).
/// </summary>
public static class DbUpdateExceptionExtensions
{
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    public static bool IsForeignKeyViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };
}
