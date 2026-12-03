namespace Response;

public enum ErrorType { Validation, Conflict, NotFound,Unauthorized };

public record Error(string Code, string Message, ErrorType type);

public class Result<T>
{
    public bool IsSucces { get; }
    public T? Value { get; }
    public Error? Error { get; }

    private Result(T value) { IsSucces = true; Value = value; }
    private Result(Error error) { IsSucces = false; Error = error; }

    public static Result<T> Succes(T value) => new(value);

    public static Result<T> Failiure(Error error) => new(error);
}
