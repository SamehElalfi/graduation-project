namespace MediSource.Api.Services;

public interface IEmailService
{
    Task SendEmailConfirmationAsync(string toEmail, string toName, string confirmationLink);
    Task SendPasswordResetAsync(string toEmail, string toName, string resetLink);
    Task SendOrderPlacedAsync(string toEmail, string toName, Guid orderId, string productTitle, int quantity, decimal unitPrice, decimal totalAmount, DateTime createdAt);
    Task SendOrderConfirmedAsync(string toEmail, string toName, Guid orderId, string productTitle, int quantity, decimal totalAmount);
}
