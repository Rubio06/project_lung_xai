namespace _4.Common.Wrappers
{
    public class ApiResponse<T>
    {
        public int Success { get; set; }
        public string Message { get; set; }
        public T? Data { get; set; }

        public ApiResponse(int success, string message, T? data = default)
        {
            Success = success;
            Message = message;
            Data = data;
        }
    }
}
