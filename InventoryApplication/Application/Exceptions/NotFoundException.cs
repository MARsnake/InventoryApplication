namespace InventoryApplication.Application.Exceptions;

/// <summary>
/// زمانی پرتاب می‌شود که موجودیت درخواستی در دیتابیس پیدا نشود.
/// </summary>
public class NotFoundException : Exception
{
    public string EntityName { get; }
    public object Key { get; }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} با شناسه «{key}» یافت نشد")
    {
        EntityName = entityName;
        Key = key;
    }
}
