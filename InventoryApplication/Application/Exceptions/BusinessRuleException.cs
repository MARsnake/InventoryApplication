namespace InventoryApplication.Application.Exceptions;

/// <summary>
/// زمانی پرتاب می‌شود که یک قانون کسب‌وکار نقض شود
/// (مثلاً نام تکراری یا حذف دسته‌بندی‌ای که زیرمجموعه دارد).
/// </summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message)
        : base(message)
    {
    }
}
