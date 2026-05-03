namespace AuthAPI.Models.Settings
{
    public class GoogleOAuthSettings
    {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string TokenEndpoint { get; set; } = "https://oauth2.googleapis.com/token";
    }
}
