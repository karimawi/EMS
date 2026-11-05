using FluentValidation;
using FluentValidation.Results;

namespace Ems.Web.Services;

public static class FormValidation
{
    /// <summary>
    /// Lets a MudForm run a FluentValidation validator field by field, so the form and the use case enforce the
    /// very same rules.
    /// </summary>
    public static Func<object, string, Task<IEnumerable<string>>> ForMudForm<T>(this IValidator<T> validator)
    {
        ArgumentNullException.ThrowIfNull(validator);
        return async (model, propertyName) =>
        {
            var context = ValidationContext<T>.CreateWithOptions((T)model, options => options.IncludeProperties(propertyName));
            var result = await validator.ValidateAsync(context);
            return result.Errors.Select(error => error.ErrorMessage);
        };
    }

    /// <summary>Messages keyed by property path, such as <c>Availability[2].End</c>, for forms with repeating rows.</summary>
    public static ILookup<string, string> ByProperty(this ValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Errors.ToLookup(error => error.PropertyName, error => error.ErrorMessage);
    }
}
