using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.Constants;

[AttributeUsage(AttributeTargets.Property)]
public sealed class NotFutureDateAttribute : ValidationAttribute
{
    public NotFutureDateAttribute()
        : base("Invalid date.") { }

    public override bool IsValid(object? value)
    {
        if (value is not DateTime date) return true;
        if (date.Year < 2000) return false;
        return date.Date <= DateTime.Today;
    }

    public override string FormatErrorMessage(string name)
        => "التاريخ غير صحيح — يجب أن يكون بين 2000 وتاريخ اليوم / Date must be between 2000 and today.";
}
