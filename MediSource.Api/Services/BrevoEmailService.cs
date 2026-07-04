using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace MediSource.Api.Services;

public class EmailOptions
{
    public const string Section = "Email";
    public string ApiKey      { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName  { get; set; } = string.Empty;
}

public class BrevoEmailService(HttpClient http, IOptions<EmailOptions> opts, IConfiguration config) : IEmailService
{
    private readonly EmailOptions _opts = opts.Value;
    private string ClientBase => config["Client:BaseUrl"]?.TrimEnd('/') ?? "";

    public Task SendEmailConfirmationAsync(string toEmail, string toName, string confirmationLink) =>
        SendAsync(toEmail, toName, "Confirm your MediSource account", BuildConfirmationHtml(toName, confirmationLink));

    public Task SendPasswordResetAsync(string toEmail, string toName, string resetLink) =>
        SendAsync(toEmail, toName, "Reset your MediSource password", BuildResetHtml(toName, resetLink));

    public Task SendOrderPlacedAsync(string toEmail, string toName, Guid orderId, string productTitle, int quantity, decimal unitPrice, decimal totalAmount, DateTime createdAt) =>
        SendAsync(toEmail, toName, $"Order Placed – {productTitle}", BuildOrderPlacedHtml(toName, orderId, productTitle, quantity, unitPrice, totalAmount, createdAt, ClientBase));

    public Task SendOrderConfirmedAsync(string toEmail, string toName, Guid orderId, string productTitle, int quantity, decimal totalAmount) =>
        SendAsync(toEmail, toName, $"Your order has been confirmed – {productTitle}", BuildOrderConfirmedHtml(toName, orderId, productTitle, quantity, totalAmount, ClientBase));

    private async Task SendAsync(string toEmail, string toName, string subject, string html)
    {
        var payload = new
        {
            sender      = new { name = _opts.SenderName, email = _opts.SenderEmail },
            to          = new[] { new { email = toEmail, name = toName } },
            subject,
            htmlContent = html
        };

        var body = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        var response = await http.PostAsync("smtp/email", body);

        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"Brevo API returned {(int)response.StatusCode}: {detail}");
        }
    }

    private static string BuildConfirmationHtml(string name, string link) => $"""
        <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;padding:24px">
          <h2 style="color:#2563eb">Confirm your MediSource account</h2>
          <p>Hi {name},</p>
          <p>Thank you for registering. Click the button below to confirm your email address and activate your account.</p>
          <a href="{link}"
             style="display:inline-block;padding:12px 28px;background:#2563eb;color:#fff;text-decoration:none;border-radius:6px;font-weight:600;margin:16px 0">
            Confirm Email
          </a>
          <p style="color:#6b7280;font-size:13px">
            This link expires in 24 hours.<br>
            If you did not create an account, you can safely ignore this email.
          </p>
        </div>
        """;

    private static string BuildResetHtml(string name, string link) => $"""
        <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;padding:24px">
          <h2 style="color:#2563eb">Reset your MediSource password</h2>
          <p>Hi {name},</p>
          <p>We received a request to reset your password. Click the button below to choose a new one.</p>
          <a href="{link}"
             style="display:inline-block;padding:12px 28px;background:#2563eb;color:#fff;text-decoration:none;border-radius:6px;font-weight:600;margin:16px 0">
            Reset Password
          </a>
          <p style="color:#6b7280;font-size:13px">
            This link expires in 1 hour.<br>
            If you did not request a password reset, you can safely ignore this email.
          </p>
        </div>
        """;

    private static string BuildOrderPlacedHtml(string name, Guid orderId, string productTitle, int quantity, decimal unitPrice, decimal totalAmount, DateTime createdAt, string clientBase) => $"""
        <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;background:#f9fafb;padding:0">
          <!-- Header -->
          <div style="background:#2563eb;padding:32px 24px;text-align:center;border-radius:8px 8px 0 0">
            <h1 style="color:#fff;margin:0;font-size:24px;font-weight:700">MediSource</h1>
            <p style="color:#bfdbfe;margin:6px 0 0;font-size:14px">Medical Supplies Marketplace</p>
          </div>
          <!-- Body -->
          <div style="background:#fff;padding:32px 24px">
            <div style="text-align:center;margin-bottom:24px">
              <div style="display:inline-block;background:#dcfce7;border-radius:50%;width:56px;height:56px;line-height:56px;font-size:28px">✓</div>
              <h2 style="color:#16a34a;margin:12px 0 4px;font-size:20px">Order Placed Successfully!</h2>
              <p style="color:#6b7280;margin:0;font-size:14px">We've received your order and notified the seller.</p>
            </div>
            <p style="color:#374151;margin:0 0 20px">Hi <strong>{name}</strong>,</p>
            <p style="color:#374151;margin:0 0 24px">Thank you for your purchase. Here's a summary of your order:</p>
            <!-- Order details box -->
            <div style="background:#f3f4f6;border-radius:8px;padding:20px;margin-bottom:24px">
              <table style="width:100%;border-collapse:collapse;font-size:14px">
                <tr>
                  <td style="color:#6b7280;padding:6px 0">Order ID</td>
                  <td style="color:#111827;font-weight:600;text-align:right">{orderId.ToString()[..8].ToUpper()}</td>
                </tr>
                <tr>
                  <td style="color:#6b7280;padding:6px 0;border-top:1px solid #e5e7eb">Product</td>
                  <td style="color:#111827;font-weight:600;text-align:right;border-top:1px solid #e5e7eb">{productTitle}</td>
                </tr>
                <tr>
                  <td style="color:#6b7280;padding:6px 0;border-top:1px solid #e5e7eb">Quantity</td>
                  <td style="color:#111827;text-align:right;border-top:1px solid #e5e7eb">{quantity}</td>
                </tr>
                <tr>
                  <td style="color:#6b7280;padding:6px 0;border-top:1px solid #e5e7eb">Unit Price</td>
                  <td style="color:#111827;text-align:right;border-top:1px solid #e5e7eb">{unitPrice:N2} EGP</td>
                </tr>
                <tr>
                  <td style="color:#6b7280;padding:6px 0;border-top:1px solid #e5e7eb">Date</td>
                  <td style="color:#111827;text-align:right;border-top:1px solid #e5e7eb">{createdAt:MMM dd, yyyy}</td>
                </tr>
                <tr>
                  <td style="color:#111827;font-weight:700;padding:10px 0 6px;border-top:2px solid #d1d5db;font-size:15px">Total</td>
                  <td style="color:#2563eb;font-weight:700;text-align:right;border-top:2px solid #d1d5db;font-size:15px">{totalAmount:N2} EGP</td>
                </tr>
              </table>
            </div>
            <div style="background:#eff6ff;border-left:4px solid #2563eb;border-radius:4px;padding:12px 16px;margin-bottom:24px;font-size:13px;color:#1e40af">
              The seller will review your order shortly. You'll receive another email once it's confirmed.
            </div>
            <div style="text-align:center">
              <a href="{clientBase}/buyer/orders"
                 style="display:inline-block;padding:12px 32px;background:#2563eb;color:#fff;text-decoration:none;border-radius:6px;font-weight:600;font-size:14px">
                View My Orders
              </a>
            </div>
          </div>
          <!-- Footer -->
          <div style="padding:20px 24px;text-align:center;font-size:12px;color:#9ca3af">
            © {DateTime.UtcNow.Year} MediSource. All rights reserved.
          </div>
        </div>
        """;

    private static string BuildOrderConfirmedHtml(string name, Guid orderId, string productTitle, int quantity, decimal totalAmount, string clientBase) => $"""
        <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;background:#f9fafb;padding:0">
          <!-- Header -->
          <div style="background:#2563eb;padding:32px 24px;text-align:center;border-radius:8px 8px 0 0">
            <h1 style="color:#fff;margin:0;font-size:24px;font-weight:700">MediSource</h1>
            <p style="color:#bfdbfe;margin:6px 0 0;font-size:14px">Medical Supplies Marketplace</p>
          </div>
          <!-- Body -->
          <div style="background:#fff;padding:32px 24px">
            <div style="text-align:center;margin-bottom:24px">
              <div style="display:inline-block;background:#dbeafe;border-radius:50%;width:56px;height:56px;line-height:56px;font-size:28px">🎉</div>
              <h2 style="color:#1d4ed8;margin:12px 0 4px;font-size:20px">Order Confirmed!</h2>
              <p style="color:#6b7280;margin:0;font-size:14px">The seller has confirmed your order.</p>
            </div>
            <p style="color:#374151;margin:0 0 20px">Hi <strong>{name}</strong>,</p>
            <p style="color:#374151;margin:0 0 24px">Great news — the seller has confirmed your order. Here's a summary:</p>
            <!-- Order details box -->
            <div style="background:#f3f4f6;border-radius:8px;padding:20px;margin-bottom:24px">
              <table style="width:100%;border-collapse:collapse;font-size:14px">
                <tr>
                  <td style="color:#6b7280;padding:6px 0">Order ID</td>
                  <td style="color:#111827;font-weight:600;text-align:right">{orderId.ToString()[..8].ToUpper()}</td>
                </tr>
                <tr>
                  <td style="color:#6b7280;padding:6px 0;border-top:1px solid #e5e7eb">Product</td>
                  <td style="color:#111827;font-weight:600;text-align:right;border-top:1px solid #e5e7eb">{productTitle}</td>
                </tr>
                <tr>
                  <td style="color:#6b7280;padding:6px 0;border-top:1px solid #e5e7eb">Quantity</td>
                  <td style="color:#111827;text-align:right;border-top:1px solid #e5e7eb">{quantity}</td>
                </tr>
                <tr>
                  <td style="color:#111827;font-weight:700;padding:10px 0 6px;border-top:2px solid #d1d5db;font-size:15px">Total</td>
                  <td style="color:#2563eb;font-weight:700;text-align:right;border-top:2px solid #d1d5db;font-size:15px">{totalAmount:N2} EGP</td>
                </tr>
                <tr>
                  <td style="color:#6b7280;padding:6px 0;border-top:1px solid #e5e7eb">Status</td>
                  <td style="text-align:right;border-top:1px solid #e5e7eb">
                    <span style="background:#dcfce7;color:#16a34a;padding:2px 10px;border-radius:999px;font-size:12px;font-weight:600">Confirmed</span>
                  </td>
                </tr>
              </table>
            </div>
            <div style="text-align:center">
              <a href="{clientBase}/buyer/orders"
                 style="display:inline-block;padding:12px 32px;background:#2563eb;color:#fff;text-decoration:none;border-radius:6px;font-weight:600;font-size:14px">
                View My Orders
              </a>
            </div>
          </div>
          <!-- Footer -->
          <div style="padding:20px 24px;text-align:center;font-size:12px;color:#9ca3af">
            © {DateTime.UtcNow.Year} MediSource. All rights reserved.
          </div>
        </div>
        """;
}
