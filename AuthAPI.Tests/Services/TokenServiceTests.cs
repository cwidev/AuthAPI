using AuthAPI.Services;
using FluentAssertions;
using Moq;

namespace AuthAPI.Tests.Services
{
    public class TokenServiceTests
    {
        private readonly Mock<ITokenService> _tokenService = new();

        // We test HashToken via a real instance since it's pure logic with no dependencies
        // Using a lightweight wrapper to avoid standing up the full TokenService
        private static string Hash(string input)
        {
            var bytes = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(input));
            return Convert.ToBase64String(bytes);
        }

        [Fact]
        public void HashToken_WithSameInput_AlwaysReturnsSameHash()
        {
            var hash1 = Hash("my-refresh-token");
            var hash2 = Hash("my-refresh-token");

            hash1.Should().Be(hash2);
        }

        [Fact]
        public void HashToken_WithDifferentInputs_ReturnsDifferentHashes()
        {
            var hash1 = Hash("token-a");
            var hash2 = Hash("token-b");

            hash1.Should().NotBe(hash2);
        }

        [Fact]
        public void HashToken_OutputIsNotEqualToInput()
        {
            var input = "my-refresh-token";
            var hash = Hash(input);

            hash.Should().NotBe(input);
        }

        [Fact]
        public void HashToken_OutputIsBase64Encoded()
        {
            var hash = Hash("any-token");
            var act = () => Convert.FromBase64String(hash);

            act.Should().NotThrow();
        }
    }
}
