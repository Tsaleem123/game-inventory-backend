namespace GameInventory.Services
{
    public interface IEmailService
    {
        /// <param name="body">Plain-text version, always included.</param>
        /// <param name="htmlBody">Optional styled version, shown by email apps that support HTML.</param>
        Task SendEmailAsync(string to, string subject, string body, string? htmlBody = null);
    }
}
