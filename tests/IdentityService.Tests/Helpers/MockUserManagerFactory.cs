using IdentityService.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace IdentityService.Tests.Helpers;

/// <summary>Creates a Moq mock for UserManager&lt;ApplicationUser&gt;.</summary>
public static class MockUserManagerFactory
{
    public static Mock<UserManager<ApplicationUser>> Create()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mgr = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        mgr.Object.UserValidators.Add(new UserValidator<ApplicationUser>());
        mgr.Object.PasswordValidators.Add(new PasswordValidator<ApplicationUser>());
        return mgr;
    }
}
