using AuthAPI.Dto.Auth;
using AuthAPI.Validators;
using FluentAssertions;

namespace AuthAPI.Tests.Validators
{
    public class RegisterRequestValidatorTests
    {
        private readonly RegisterRequestValidator _validator = new();

        [Fact]
        public void ValidRequest_PassesValidation()
        {
            var result = _validator.Validate(new RegisterRequest("user@test.com", "validuser", "Password1"));

            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("", "Email is required")]
        [InlineData("not-an-email", "Invalid email format")]
        public void InvalidEmail_FailsWithCorrectMessage(string email, string expectedMessage)
        {
            var result = _validator.Validate(new RegisterRequest(email, "validuser", "Password1"));

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.ErrorMessage == expectedMessage);
        }

        [Theory]
        [InlineData("ab", "Username must be at least 3 characters")]
        [InlineData("has spaces", "Username can only contain letters, numbers, and underscores")]
        [InlineData("has-hyphen", "Username can only contain letters, numbers, and underscores")]
        public void InvalidUsername_FailsWithCorrectMessage(string username, string expectedMessage)
        {
            var result = _validator.Validate(new RegisterRequest("user@test.com", username, "Password1"));

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.ErrorMessage == expectedMessage);
        }

        [Theory]
        [InlineData("short1", "Password must be at least 8 characters")]
        [InlineData("alllowercase1", "Password must contain at least one uppercase letter")]
        [InlineData("ALLUPPERCASE1", "Password must contain at least one lowercase letter")]
        [InlineData("NoNumbersHere", "Password must contain at least one number")]
        public void WeakPassword_FailsWithCorrectMessage(string password, string expectedMessage)
        {
            var result = _validator.Validate(new RegisterRequest("user@test.com", "validuser", password));

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.ErrorMessage == expectedMessage);
        }
    }

    public class LoginRequestValidatorTests
    {
        private readonly LoginRequestValidator _validator = new();

        [Fact]
        public void ValidRequest_PassesValidation()
        {
            var result = _validator.Validate(new LoginRequest("user@test.com", "anypassword"));

            result.IsValid.Should().BeTrue();
        }

        [Fact]
        public void EmptyEmailOrUsername_FailsValidation()
        {
            var result = _validator.Validate(new LoginRequest("", "anypassword"));

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.ErrorMessage == "Email or username is required");
        }

        [Fact]
        public void EmptyPassword_FailsValidation()
        {
            var result = _validator.Validate(new LoginRequest("user@test.com", ""));

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.ErrorMessage == "Password is required");
        }
    }
}
