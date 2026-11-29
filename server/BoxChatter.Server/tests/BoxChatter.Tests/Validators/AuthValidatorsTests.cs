using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Validators;
using FluentAssertions;

namespace BoxChatter.Tests.Validators
{
    /// <summary>
    /// Unit tests for authentication FluentValidation request validators.
    /// </summary>
    public class AuthValidatorsTests
    {
        private readonly RegisterRequestValidator _registerValidator = new();
        private readonly LoginRequestValidator _loginValidator = new();
        private readonly ChangePasswordRequestValidator _changePasswordValidator = new();

        [Fact]
        public void RegisterRequestValidator_WithValidRequest_PassesValidation()
        {
            // Arrange
            var request = new RegisterRequest
            {
                Username = "john_doe_01",
                Email = "john@example.com",
                Password = "Password1",
                FullName = "  John Doe  "
            };

            // Act
            var result = _registerValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("ab")]
        [InlineData("invalid-username")]
        [InlineData("user name")]
        public void RegisterRequestValidator_WithInvalidUsername_FailsValidation(string username)
        {
            // Arrange
            var request = new RegisterRequest
            {
                Username = username,
                Email = "john@example.com",
                Password = "Password1",
                FullName = "John Doe"
            };

            // Act
            var result = _registerValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterRequest.Username));
        }

        [Theory]
        [InlineData("short1A")]
        [InlineData("lowercase1")]
        [InlineData("UPPERCASE1")]
        [InlineData("NoDigitsHere")]
        public void RegisterRequestValidator_WithWeakPassword_FailsValidation(string password)
        {
            // Arrange
            var request = new RegisterRequest
            {
                Username = "john_doe",
                Email = "john@example.com",
                Password = password,
                FullName = "John Doe"
            };

            // Act
            var result = _registerValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterRequest.Password));
        }

        [Fact]
        public void RegisterRequestValidator_WithTooShortTrimmedFullName_FailsValidation()
        {
            // Arrange
            var request = new RegisterRequest
            {
                Username = "john_doe",
                Email = "john@example.com",
                Password = "Password1",
                FullName = "  A  "
            };

            // Act
            var result = _registerValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterRequest.FullName));
        }

        [Fact]
        public void LoginRequestValidator_WithEmptyFields_FailsValidation()
        {
            // Arrange
            var request = new LoginRequest
            {
                Identifier = "",
                Password = ""
            };

            // Act
            var result = _loginValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == nameof(LoginRequest.Identifier));
            result.Errors.Should().Contain(e => e.PropertyName == nameof(LoginRequest.Password));
        }

        [Fact]
        public void ChangePasswordRequestValidator_WhenConfirmDoesNotMatch_FailsValidation()
        {
            // Arrange
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "OldPassword1",
                NewPassword = "NewPassword1",
                ConfirmNewPassword = "DifferentPassword1"
            };

            // Act
            var result = _changePasswordValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == nameof(ChangePasswordRequest.ConfirmNewPassword));
        }

        [Fact]
        public void ChangePasswordRequestValidator_WhenNewPasswordEqualsCurrentPassword_FailsValidation()
        {
            // Arrange
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "SamePassword1",
                NewPassword = "SamePassword1",
                ConfirmNewPassword = "SamePassword1"
            };

            // Act
            var result = _changePasswordValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == nameof(ChangePasswordRequest.NewPassword));
        }
    }
}
