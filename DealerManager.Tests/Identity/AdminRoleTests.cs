using System.Net;
using System.Net.Http.Json;
using DealerManager.Application.Dtos.Identity;
using DealerManager.Domain.Common;
using DealerManager.Domain.Entities;
using DealerManager.Infrastructure.Persistence;
using DealerManager.Infrastructure.Service.Identity;
using DealerManager.WebAPI.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DealerManager.Tests.Identity;

// Added only to the test host; the application exposes no admin management endpoints yet.
[ApiController, Route("test/admin-access"), Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class AdminAuthorizationProbeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();
}

public class AdminRoleTests
{
    private const string Email = "admin@example.test";
    private const string Password = "Admin!SecurePassword123";

    private static async Task Provision(AuthApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<AdminAccountProvisioner>().Create(Email, Password));
    }

    private static async Task<CurrentUserDto> Login(HttpClient client)
    {
        await AuthApiFactory.Csrf(client);
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = Email, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AuthApiFactory.Csrf(client);
        return (await response.Content.ReadFromJsonAsync<CurrentUserDto>())!;
    }

    [Fact]
    public async Task AdminCanLoginReadSessionAndLogoutWithoutDealership()
    {
        using var factory = new AuthApiFactory(); using var client = factory.Client();
        await Provision(factory);
        var login = await Login(client);
        Assert.Null(login.Dealership);
        Assert.Equal([ApplicationRoles.Admin], login.Roles);
        var me = await client.GetFromJsonAsync<CurrentUserDto>("/api/auth/me");
        Assert.Equal(login.Id, me!.Id); Assert.Null(me.Dealership);
        Assert.Equal([ApplicationRoles.Admin], me.Roles);
        using (var scope = factory.Services.CreateScope())
        {
            var user = (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync(Email))!;
            var principal = await scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>().CreateAsync(user);
            Assert.True(principal.IsInRole(ApplicationRoles.Admin));
            Assert.Null(principal.FindFirst(CurrentUserContext.DealershipClaim));
        }
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/test/admin-access")).StatusCode);
    }

    [Theory]
    [InlineData("/api/dashboard")]
    [InlineData("/api/candidates")]
    [InlineData("/api/vehicles")]
    [InlineData("/api/capital-accounts")]
    [InlineData("/api/vehicles/1/photos")]
    public async Task AdminDoesNotBypassDealershipAuthorization(string path)
    {
        using var factory = new AuthApiFactory(); using var client = factory.Client();
        await Provision(factory); await Login(client);
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Null(response.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/capital-accounts", new { name = "Denied", currency = "EUR" })).StatusCode);
    }

    [Fact]
    public async Task AdminPolicyRequiresRoleAndRevalidatesExistingCookieAfterRevocation()
    {
        using var factory = new AuthApiFactory(); using var admin = factory.Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/test/admin-access")).StatusCode);
        var (owner, _) = await factory.Register("owner@example.test", "Auto"); using var owned = owner;
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/test/admin-access")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/candidates")).StatusCode);
        await Provision(factory); await Login(admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/test/admin-access")).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByEmailAsync(Email))!;
            Assert.True((await users.RemoveFromRoleAsync(user, ApplicationRoles.Admin)).Succeeded);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/test/admin-access")).StatusCode);
    }

    [Fact]
    public async Task PublicRegistrationCannotAssignAdminOrOverrideDealership()
    {
        using var factory = new AuthApiFactory(); using var client = factory.Client(); await AuthApiFactory.Csrf(client);
        var result = await client.PostAsJsonAsync("/api/auth/register", new {
            email = "owner@example.test", password = Password, confirmPassword = Password, dealershipName = "Auto",
            roles = new[] { ApplicationRoles.Admin }, role = ApplicationRoles.Admin, dealershipId = (int?)null
        });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        var user = (await result.Content.ReadFromJsonAsync<CurrentUserDto>())!;
        Assert.NotNull(user.Dealership); Assert.True(user.Dealership.Id > 0);
        Assert.Equal([ApplicationRoles.Owner], user.Roles);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/test/admin-access")).StatusCode);
    }

    [Fact]
    public async Task ProvisioningIsIdempotentAndDoesNotCreateDealershipOrResetPassword()
    {
        using var factory = new AuthApiFactory(); using var client = factory.Client(); await Provision(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var provisioner = scope.ServiceProvider.GetRequiredService<AdminAccountProvisioner>();
            Assert.False(await provisioner.Create(Email.ToUpperInvariant(), "Different!Password456"));
            var db = scope.ServiceProvider.GetRequiredService<DealerManagerDbContext>();
            Assert.Single(await db.Users.ToListAsync());
            Assert.Single(await db.Dealerships.ToListAsync()); // Legacy holding tenant only.
            Assert.Equal(2, await db.Roles.CountAsync());
        }
        await Login(client); // Original credentials still work.
    }

    [Fact]
    public async Task ProvisioningRefusesToPromoteAnExistingOwner()
    {
        using var factory = new AuthApiFactory(); var (client, _) = await factory.Register(Email, "Auto"); using var owned = client;
        using var scope = factory.Services.CreateScope();
        await Assert.ThrowsAsync<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<AdminAccountProvisioner>().Create(Email, Password));
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await users.FindByEmailAsync(Email))!;
        Assert.NotNull(user.DealershipId); Assert.Equal([ApplicationRoles.Owner], await users.GetRolesAsync(user));
    }

    [Fact]
    public async Task InvalidAdminPasswordLeavesNoAccount()
    {
        using var factory = new AuthApiFactory(); using var client = factory.Client();
        using var scope = factory.Services.CreateScope();
        await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
            scope.ServiceProvider.GetRequiredService<AdminAccountProvisioner>().Create(Email, "short"));
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<DealerManagerDbContext>().Users.ToListAsync());
    }

    [Fact]
    public async Task OwnerWithoutDealershipCannotAccessBusinessEndpoints()
    {
        using var factory = new AuthApiFactory(); var (client, user) = await factory.Register("owner@example.test", "Auto"); using var owned = client;
        using var db = factory.TenantDb(null);
        (await db.Users.SingleAsync(u => u.Id == user.Id)).DealershipId = null;
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/candidates")).StatusCode);
        Assert.Null((await client.GetFromJsonAsync<CurrentUserDto>("/api/auth/me"))!.Dealership);
    }
}
