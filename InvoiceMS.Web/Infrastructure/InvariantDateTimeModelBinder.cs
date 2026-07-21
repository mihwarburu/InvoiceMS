using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace InvoiceMS.Web.Infrastructure;

public class InvariantDateTimeModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context.Metadata.ModelType == typeof(DateTime) ||
            context.Metadata.ModelType == typeof(DateTime?))
        {
            return new InvariantDateTimeModelBinder(context.Metadata.ModelType);
        }
        return null;
    }
}

public class InvariantDateTimeModelBinder : IModelBinder
{
    private readonly Type _type;

    public InvariantDateTimeModelBinder(Type type) => _type = type;

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueResult == ValueProviderResult.None)
            return Task.CompletedTask;

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);

        var value = valueResult.FirstValue;
        if (string.IsNullOrWhiteSpace(value))
        {
            if (_type == typeof(DateTime?))
                bindingContext.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        // Try ISO 8601 "yyyy-MM-dd" first (HTML date inputs always send this format)
        if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var result) ||
            DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces, out result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                $"The value '{value}' is not a valid date.");
        }

        return Task.CompletedTask;
    }
}
