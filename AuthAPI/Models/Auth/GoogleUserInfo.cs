using System.Text.Json.Serialization;

namespace AuthAPI.Models.Auth
{
    public class GoogleUserInfo
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = null!;

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("picture")]
        public string? Picture { get; set; }

        [JsonPropertyName("sub")]
        public string Sub { get; set; } = null!;

        [JsonPropertyName("locale")]
        public string? Locale { get; set; }
    }
}
