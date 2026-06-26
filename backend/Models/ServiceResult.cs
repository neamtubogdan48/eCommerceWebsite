namespace ECommerceWebsite.Models;

// Wraps service results with optional data and error details
public sealed class ServiceResult<T>
{
    private ServiceResult(bool success, T? data, string? error)
    {
        Success = success;
        Data = data;
        Error = error;
    }

    public bool Success { get; }
    public T? Data { get; }
    public string? Error { get; }

    // Creates a successful result
    public static ServiceResult<T> Ok(T data) => new(true, data, null);

    // Creates a failed result with an error message
    public static ServiceResult<T> Fail(string error) => new(false, default, error);
}
