namespace DTO.Dtos
{
    public class EmailSendResult
    {
        public bool IsSuccess { get; init; }
        public string Provider { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;

        public static EmailSendResult Success(string provider, string message) =>
            new() { IsSuccess = true, Provider = provider, Message = message };

        public static EmailSendResult Failure(string provider, string message) =>
            new() { IsSuccess = false, Provider = provider, Message = message };
    }
}
