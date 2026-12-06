namespace _2.BusinessLayer.Interface
{
    public interface IEmailService
    {
        Task SendPasswordResetEmailAsync(string toEmail, string displayName, string resetLink);
    }
}
