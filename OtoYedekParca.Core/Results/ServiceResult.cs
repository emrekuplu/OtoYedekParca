namespace OtoYedekParca.Core.Results;

public class ServiceResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;

    public static ServiceResult Success(string message = "") => new() { IsSuccess = true, Message = message };
    public static ServiceResult Error(string message) => new() { IsSuccess = false, Message = message };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; set; }

    public static ServiceResult<T> Success(T data, string message = "") => new() { IsSuccess = true, Data = data, Message = message };
    public new static ServiceResult<T> Error(string message) => new() { IsSuccess = false, Message = message };
}
