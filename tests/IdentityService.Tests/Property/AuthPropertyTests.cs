// Feature: ticket-booking-system, Property 1: Registration produces a valid JWT
// Feature: ticket-booking-system, Property 2: Login round-trip
// Feature: ticket-booking-system, Property 3: Invalid tokens are rejected
// Feature: ticket-booking-system, Property 4: Role enforcement
// Feature: ticket-booking-system, Property 5: Registration validation rejects incomplete requests

using System.Security.Claims;
using FsCheck;
using FsCheck.Xunit;
using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using IdentityService.Application.Services;
using IdentityService.Application.Validators;
using IdentityService.Domain.Entities;
using IdentityService.Infrastructure;
using IdentityService.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;
using TicketBooking.Shared;
using Xunit;

namespace IdentityService.Tests.Property;

// ─────────────────────────────────────────────────────────────────────────────
// Shared generators
// ─────────────────────────────────────────────────────────────────────────────

public static class AuthGenerators
{
    private static Gen<string> AlphaString(int min, int max) =>
        Gen.Choose(min, max).SelectMany(len =>
            Gen.Elements<char>("abcdefghijklmnopqrstuvwxyz".ToCharArray())
               .ArrayOf(len)
               .Select(chars => new string(chars)));

    public static Gen<string> ValidEmail() =>
        AlphaString(3, 10).SelectMany(local =>
            AlphaString(3, 8).Select(domain => $"{local}@{domain}.com"));

    public static Gen<string> ValidPassword() =>
        AlphaString(6, 16).Select(s => s + "A1!");

    public static Gen<RegisterRequest> ValidRegisterRequest() =>
        from email in ValidEmail()
        from password in ValidPassword()
        from first in AlphaString(2, 8)
        from last in AlphaString(2, 8)
        select new RegisterRequest
        {
            Email = email,
            Password = password,
            FirstName = first,
            LastName = last
        };
}

// ─────────────────────────────────────────────────────────────────────────────
// Shared factory helpers
// ─────────────────────────────────────────────────────────────────────────────

internal static class TokenServiceFactory
{
    public static TokenService Create(string secret = "test-secret-key-at-least-32-chars-long!!")
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Secret"]        = secret,
                ["JwtSettings:Issuer"]        = "TestIssuer",
                ["JwtSettings:Audience"]      = "TestAudience",
                ["JwtSettings:ExpiryMinutes"] = "60"
            })
            .Build();
        return new TokenService(config);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Properties 1 & 2 — Registration and Login
// ─────────────────────────────────────────────────────────────────────────────

public class AuthPropertyTests
{
    private static (AuthService sut, Mock<UserManager<ApplicationUser>> umMock, Mock<ITokenService> tokenMock)
        BuildSut()
    {
        var umMock = MockUserManagerFactory.Create();
        var tokenMock = new Mock<ITokenService>();
        var sut = new AuthService(umMock.Object, tokenMock.Object);
        return (sut, umMock, tokenMock);
    }

    private static void SetupSuccessfulRegistration(
        Mock<UserManager<ApplicationUser>> umMock,
        Mock<ITokenService> tokenMock,
        RegisterRequest request,
        string accessToken,
        string refreshToken)
    {
        umMock.Setup(m => m.FindByEmailAsync(request.Email)).ReturnsAsync((ApplicationUser?)null);
        umMock.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), request.Password)).ReturnsAsync(IdentityResult.Success);
        umMock.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User")).ReturnsAsync(IdentityResult.Success);
        umMock.Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(new List<string> { "User" });
        umMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);
        tokenMock.Setup(t => t.GenerateAccessToken(It.IsAny<ApplicationUser>(), It.IsAny<IList<string>>())).Returns(accessToken);
        tokenMock.Setup(t => t.GenerateRefreshToken()).Returns(refreshToken);
    }

    // Property 1: Registration produces a valid JWT — Validates: Requirements 1.1, 1.5

    [Property(MaxTest = 100)]
    public FsCheck.Property Registration_ReturnsNonEmptyTokens()
    {
        return Prop.ForAll(
            AuthGenerators.ValidRegisterRequest().ToArbitrary(),
            request =>
            {
                var (sut, umMock, tokenMock) = BuildSut();
                SetupSuccessfulRegistration(umMock, tokenMock, request,
                    accessToken: "header.payload.signature",
                    refreshToken: Guid.NewGuid().ToString());

                var result = sut.RegisterAsync(request).GetAwaiter().GetResult();

                return !string.IsNullOrWhiteSpace(result.AccessToken)
                    && !string.IsNullOrWhiteSpace(result.RefreshToken)
                    && result.ExpiresAt > DateTime.UtcNow;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property Registration_AccessTokenContainsThreeParts()
    {
        return Prop.ForAll(
            AuthGenerators.ValidRegisterRequest().ToArbitrary(),
            request =>
            {
                var (sut, umMock, tokenMock) = BuildSut();
                var fakeJwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ0ZXN0In0.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c";
                SetupSuccessfulRegistration(umMock, tokenMock, request,
                    accessToken: fakeJwt,
                    refreshToken: Guid.NewGuid().ToString());

                var result = sut.RegisterAsync(request).GetAwaiter().GetResult();
                return result.AccessToken.Split('.').Length == 3;
            });
    }

    // Property 2: Login round-trip — Validates: Requirements 1.2

    [Property(MaxTest = 100)]
    public FsCheck.Property Login_ReturnsNonEmptyTokens()
    {
        return Prop.ForAll(
            AuthGenerators.ValidRegisterRequest().ToArbitrary(),
            request =>
            {
                var (sut, umMock, tokenMock) = BuildSut();
                var user = new ApplicationUser { Email = request.Email, UserName = request.Email, FirstName = request.FirstName, LastName = request.LastName };

                umMock.Setup(m => m.FindByEmailAsync(request.Email)).ReturnsAsync(user);
                umMock.Setup(m => m.CheckPasswordAsync(user, request.Password)).ReturnsAsync(true);
                umMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "User" });
                umMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);
                tokenMock.Setup(t => t.GenerateAccessToken(It.IsAny<ApplicationUser>(), It.IsAny<IList<string>>())).Returns("header.payload.signature");
                tokenMock.Setup(t => t.GenerateRefreshToken()).Returns(Guid.NewGuid().ToString());

                var loginRequest = new LoginRequest { Email = request.Email, Password = request.Password };
                var result = sut.LoginAsync(loginRequest).GetAwaiter().GetResult();

                return !string.IsNullOrWhiteSpace(result.AccessToken)
                    && !string.IsNullOrWhiteSpace(result.RefreshToken)
                    && result.ExpiresAt > DateTime.UtcNow;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property Login_SameIdentityAsRegistration()
    {
        return Prop.ForAll(
            AuthGenerators.ValidRegisterRequest().ToArbitrary(),
            request =>
            {
                var (sut, umMock, tokenMock) = BuildSut();
                var expectedToken = $"token-for-{request.Email}";
                var user = new ApplicationUser { Email = request.Email, UserName = request.Email };

                umMock.Setup(m => m.FindByEmailAsync(request.Email)).ReturnsAsync(user);
                umMock.Setup(m => m.CheckPasswordAsync(user, request.Password)).ReturnsAsync(true);
                umMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "User" });
                umMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);
                tokenMock.Setup(t => t.GenerateAccessToken(It.IsAny<ApplicationUser>(), It.IsAny<IList<string>>())).Returns(expectedToken);
                tokenMock.Setup(t => t.GenerateRefreshToken()).Returns("rt");

                var loginRequest = new LoginRequest { Email = request.Email, Password = request.Password };
                var result = sut.LoginAsync(loginRequest).GetAwaiter().GetResult();
                return result.AccessToken == expectedToken;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 3: Invalid tokens are rejected — Validates: Requirements 1.3
// ─────────────────────────────────────────────────────────────────────────────

public class TokenRejectionPropertyTests
{
    // For any arbitrary string that is not a properly signed JWT,
    // GetPrincipalFromExpiredToken must return null.

    [Property(MaxTest = 100)]
    public FsCheck.Property InvalidToken_ReturnsNullPrincipal()
    {
        var invalidTokenGen =
            from s in Arb.Generate<string>()
            where s != null && !s.Contains("eyJ")
            select s;

        return Prop.ForAll(
            invalidTokenGen.ToArbitrary(),
            token =>
            {
                var sut = TokenServiceFactory.Create();
                var principal = sut.GetPrincipalFromExpiredToken(token);
                return principal == null;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property TamperedToken_ReturnsNullPrincipal()
    {
        // Tokens signed with a different secret must be rejected by the correct service.
        return Prop.ForAll(
            AuthGenerators.ValidEmail().ToArbitrary(),
            email =>
            {
                var wrongSvc = TokenServiceFactory.Create("wrong-secret-key-at-least-32-chars-long!!");
                var correctSvc = TokenServiceFactory.Create();

                var user = new ApplicationUser { Id = Guid.NewGuid(), Email = email, UserName = email };
                var tokenSignedWithWrongKey = wrongSvc.GenerateAccessToken(user, new List<string> { "User" });

                var principal = correctSvc.GetPrincipalFromExpiredToken(tokenSignedWithWrongKey);
                return principal == null;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 4: Role enforcement — Validates: Requirements 1.4
// ─────────────────────────────────────────────────────────────────────────────

public class RoleEnforcementPropertyTests
{
    // For any JWT generated with role "User", the decoded claims must NOT
    // contain the "Admin" role claim.

    [Property(MaxTest = 100)]
    public FsCheck.Property UserRoleToken_DoesNotContainAdminRole()
    {
        return Prop.ForAll(
            AuthGenerators.ValidEmail().ToArbitrary(),
            email =>
            {
                var sut = TokenServiceFactory.Create();
                var user = new ApplicationUser { Id = Guid.NewGuid(), Email = email, UserName = email };

                var token = sut.GenerateAccessToken(user, new List<string> { "User" });
                var principal = sut.GetPrincipalFromExpiredToken(token);

                if (principal == null) return false;

                var roles = principal.Claims
                    .Where(c => c.Type == ClaimTypes.Role)
                    .Select(c => c.Value)
                    .ToList();

                return roles.Contains("User") && !roles.Contains("Admin");
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property AdminRoleToken_ContainsAdminRole()
    {
        return Prop.ForAll(
            AuthGenerators.ValidEmail().ToArbitrary(),
            email =>
            {
                var sut = TokenServiceFactory.Create();
                var user = new ApplicationUser { Id = Guid.NewGuid(), Email = email, UserName = email };

                var token = sut.GenerateAccessToken(user, new List<string> { "Admin" });
                var principal = sut.GetPrincipalFromExpiredToken(token);

                if (principal == null) return false;

                var roles = principal.Claims
                    .Where(c => c.Type == ClaimTypes.Role)
                    .Select(c => c.Value)
                    .ToList();

                return roles.Contains("Admin");
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 5: Registration validation rejects incomplete requests
// Validates: Requirements 1.7
// ─────────────────────────────────────────────────────────────────────────────

public class RegistrationValidationPropertyTests
{
    private static RegisterRequestValidator Validator() => new();

    // For any request where at least one required field is empty,
    // validation must fail.

    [Property(MaxTest = 100)]
    public FsCheck.Property EmptyEmail_FailsValidation()
    {
        return Prop.ForAll(
            AuthGenerators.ValidPassword().ToArbitrary(),
            password =>
            {
                var request = new RegisterRequest
                {
                    Email = string.Empty,
                    Password = password,
                    FirstName = "Alice",
                    LastName = "Smith"
                };
                return !Validator().Validate(request).IsValid;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property EmptyPassword_FailsValidation()
    {
        return Prop.ForAll(
            AuthGenerators.ValidEmail().ToArbitrary(),
            email =>
            {
                var request = new RegisterRequest
                {
                    Email = email,
                    Password = string.Empty,
                    FirstName = "Alice",
                    LastName = "Smith"
                };
                return !Validator().Validate(request).IsValid;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property EmptyFirstName_FailsValidation()
    {
        return Prop.ForAll(
            AuthGenerators.ValidRegisterRequest().ToArbitrary(),
            req =>
            {
                var request = new RegisterRequest
                {
                    Email = req.Email,
                    Password = req.Password,
                    FirstName = string.Empty,
                    LastName = req.LastName
                };
                return !Validator().Validate(request).IsValid;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property EmptyLastName_FailsValidation()
    {
        return Prop.ForAll(
            AuthGenerators.ValidRegisterRequest().ToArbitrary(),
            req =>
            {
                var request = new RegisterRequest
                {
                    Email = req.Email,
                    Password = req.Password,
                    FirstName = req.FirstName,
                    LastName = string.Empty
                };
                return !Validator().Validate(request).IsValid;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property ValidRequest_PassesValidation()
    {
        return Prop.ForAll(
            AuthGenerators.ValidRegisterRequest().ToArbitrary(),
            request => Validator().Validate(request).IsValid);
    }
}
