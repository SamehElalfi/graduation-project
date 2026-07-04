namespace MediSource.Client.Constants;

public static class ApiEndpoints
{
    private const string Base = "api";

    public static class Auth
    {
        public const string Login          = $"{Base}/auth/login";
        public const string Register       = $"{Base}/auth/register";
        public const string ConfirmEmail         = $"{Base}/auth/confirm-email";
        public const string ResendConfirmation   = $"{Base}/auth/resend-confirmation";
        public const string ForgotPassword       = $"{Base}/auth/forgot-password";
        public const string ResetPassword        = $"{Base}/auth/reset-password";
    }

    public static class Categories
    {
        public const string BaseUrl = $"{Base}/categories";
    }

    public static class Products
    {
        public const string BaseUrl = $"{Base}/products";
        public const string My      = $"{Base}/products/my";
    }

    public static class Resources
    {
        public const string BaseUrl = $"{Base}/resources";
    }

    public static class Messages
    {
        public const string BaseUrl       = $"{Base}/messages";
        public const string Inbox         = $"{Base}/messages/inbox";
        public const string Sent          = $"{Base}/messages/sent";
        public const string UnreadCount   = $"{Base}/messages/unread-count";
        public const string Conversations = $"{Base}/messages/conversations";
        public static string Thread(Guid contactId) => $"{Base}/messages/thread/{contactId}";
    }

    public static class Orders
    {
        public const string BaseUrl = $"{Base}/orders";
        public const string My      = $"{Base}/orders/me";
        public const string Seller  = $"{Base}/orders/seller";
    }

    public static class Ratings
    {
        public const string BaseUrl = $"{Base}/ratings";
        public static string Product(Guid productId) => $"{Base}/ratings/product/{productId}";
        public static string Seller(Guid sellerId)   => $"{Base}/ratings/seller/{sellerId}";
    }

    public static class Users
    {
        public const string Me = $"{Base}/users/me";
    }
}
