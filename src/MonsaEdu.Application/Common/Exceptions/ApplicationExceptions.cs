namespace MonsaEdu.Application.Common.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string entityName, object key)
        : base($"لم يتم العثور على {entityName} بالمعرف ({key}).") { }
}

public class ValidationException : Exception
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException() : base("حدث خطأ أو أكثر أثناء التحقق من الصحة.")
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationException(IEnumerable<FluentValidation.Results.ValidationFailure> failures) : this()
    {
        Errors = failures
            .GroupBy(e => e.PropertyName, e => e.ErrorMessage)
            .ToDictionary(f => f.Key, f => f.ToArray());
    }
}

public class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException() : base("لا تملك صلاحية تنفيذ هذا الإجراء.") { }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
