using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.Constants;

[AttributeUsage(AttributeTargets.Property)]
public sealed class NotFutureDateAttribute : ValidationAttribute
{
    public NotFutureDateAttribute() 
        : base("Date cannot be in the future.") { }

    public override bool IsValid(object? value)
    {
        if (value is not DateTime date) return true;
        return date.Date <= DateTime.Today;
    }
}
