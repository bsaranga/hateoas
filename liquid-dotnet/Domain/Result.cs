namespace Hateoas.Liquid.Domain;

/// <summary>
/// One reason an operation was refused. <paramref name="Field"/> names the input it
/// concerns, when there is one, so the web layer can show the message beside that field.
/// <paramref name="Code"/> is stable and safe to put in a URL or a log; the message is for people.
/// </summary>
public sealed record DomainError(string Code, string Message, string? Field = null);

/// <summary>
/// The outcome of a domain operation that can be refused for business reasons.
/// Expected refusals ("out of stock", "name already used") are values, not exceptions:
/// the caller must look at them, and they cost nothing to produce. Exceptions stay for
/// bugs and broken infrastructure, and end up on the 500 page.
/// </summary>
public class Result
{
    private static readonly Result Success = new([]);

    protected Result(IReadOnlyList<DomainError> errors) => Errors = errors;

    public IReadOnlyList<DomainError> Errors { get; }
    public bool IsSuccess => Errors.Count == 0;

    public static Result Ok() => Success;
    public static Result Fail(params DomainError[] errors) => new(errors);
    public static Result Fail(IReadOnlyList<DomainError> errors) => new(errors);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, IReadOnlyList<DomainError> errors) : base(errors) => _value = value;

    /// <summary>The produced value. Only valid when <see cref="Result.IsSuccess"/> is true.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value. Check IsSuccess first.");

    public static Result<T> Ok(T value) => new(value, []);
    public static new Result<T> Fail(params DomainError[] errors) => new(default, errors);
    public static new Result<T> Fail(IReadOnlyList<DomainError> errors) => new(default, errors);
}
