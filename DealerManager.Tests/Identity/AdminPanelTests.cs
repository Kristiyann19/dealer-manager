using System.Net;
using System.Net.Http.Json;
using DealerManager.Application.Dtos.Admin;
using DealerManager.Application.Dtos.Identity;
using DealerManager.Domain.Common;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Infrastructure.Service.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace DealerManager.Tests.Identity;

public class AdminPanelTests
{
    private const string Password = "Admin!SecurePassword123";
    private static async Task<HttpClient> Admin(AuthApiFactory factory)
    {
        var client = factory.Client();
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<AdminAccountProvisioner>().Create("admin@example.test", Password);
        await AuthApiFactory.Csrf(client);
        (await client.PostAsJsonAsync("/api/auth/login", new { email = "admin@example.test", password = Password })).EnsureSuccessStatusCode();
        await AuthApiFactory.Csrf(client); return client;
    }
    private static Task<HttpResponseMessage> Change(HttpClient client, string path, bool active, bool expected, string reason = "Test access change")
        => client.PatchAsJsonAsync(path, new { isActive = active, expectedIsActive = expected, reason });

    [Theory]
    [InlineData("overview")] [InlineData("dealerships")] [InlineData("users")] [InlineData("audit")] [InlineData("dealerships/1")]
    public async Task AdminReadsAreNotAvailableToAnonymousOrOwners(string endpoint)
    {
        using var factory = new AuthApiFactory(); using var anonymous = factory.Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/admin/{endpoint}")).StatusCode);
        var (owner, _) = await factory.Register("owner@example.test", "Auto"); using var owned = owner;
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync($"/api/admin/{endpoint}")).StatusCode);
    }
    [Fact]
    public async Task OverviewListsDetailsAndAuditExcludeLegacyAndNeverExposeSecrets()
    {
        using var factory = new AuthApiFactory(); using var admin = await Admin(factory);
        var (a, userA) = await factory.Register("a@example.test", "Alpha"); using var ownedA = a;
        var (b, _) = await factory.Register("b@example.test", "Beta"); using var ownedB = b;
        var overview = (await admin.GetFromJsonAsync<AdminOverviewDto>("/api/admin/overview"))!;
        Assert.Equal(2, overview.Dealerships); Assert.Equal(2, overview.ActiveDealerships); Assert.Equal(0, overview.SuspendedDealerships);
        Assert.Equal(3, overview.Users); Assert.Equal(1, overview.Admins);
        var page = (await admin.GetFromJsonAsync<AdminPage<AdminDealershipDto>>("/api/admin/dealerships?search=ALP&limit=1"))!;
        Assert.Equal(1, page.TotalCount); Assert.Equal("Alpha", Assert.Single(page.Items).Name); Assert.Equal(1, page.Items[0].UserCount);
        var details = (await admin.GetFromJsonAsync<AdminDealershipDetailsDto>($"/api/admin/dealerships/{userA.Dealership!.Id}"))!;
        Assert.Equal("a@example.test", Assert.Single(details.Users.Items).Email);
        var all = await admin.GetStringAsync("/api/admin/users?limit=1");
        Assert.DoesNotContain("password", all, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("stamp", all, StringComparison.OrdinalIgnoreCase);
        var users = (await admin.GetFromJsonAsync<AdminPage<AdminUserDto>>("/api/admin/users?search=admin"))!;
        Assert.False(Assert.Single(users.Items).CanManage); Assert.Equal([ApplicationRoles.Admin], users.Items[0].Roles);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/dealerships/-1")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/admin/users?limit=1000")).StatusCode);
    }
    [Fact]
    public async Task DealershipSuspensionRevokesSessionsBlocksLoginAndRestoreDoesNotReviveOldCookies()
    {
        using var factory = new AuthApiFactory(); using var admin = await Admin(factory);
        var (owner, user) = await factory.Register("owner@example.test", "Auto"); using var owned = owner;
        using var dormant = factory.Client(); await AuthApiFactory.Csrf(dormant);
        (await dormant.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "Test!SecurePassword123" })).EnsureSuccessStatusCode();
        var path = $"/api/admin/dealerships/{user.Dealership!.Id}/access";
        (await Change(admin, path, false, true)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync("/api/candidates")).StatusCode);
        using var fresh = factory.Client(); await AuthApiFactory.Csrf(fresh);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fresh.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "Test!SecurePassword123" })).StatusCode);
        var summary = (await admin.GetFromJsonAsync<AdminOverviewDto>("/api/admin/overview"))!; Assert.Equal(1, summary.SuspendedDealerships);
        (await Change(admin, path, true, false)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await dormant.GetAsync("/api/auth/me")).StatusCode);
        (await fresh.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "Test!SecurePassword123" })).EnsureSuccessStatusCode();
        var audit = (await admin.GetFromJsonAsync<AdminPage<AdminAuditDto>>("/api/admin/audit"))!;
        Assert.Equal(2, audit.TotalCount); Assert.Equal(AdminAuditAction.DealershipActivated, audit.Items[0].Action);
        Assert.All(audit.Items, row => { Assert.Equal("admin@example.test", row.ActorEmail); Assert.Equal("Test access change", row.Reason); Assert.Equal(user.Dealership.Id, row.TargetId); });
    }
    [Fact]
    public async Task UserSuspensionIsIndependentAndCannotBeUndoneByRestoringDealership()
    {
        using var factory = new AuthApiFactory(); using var admin = await Admin(factory);
        var (owner, user) = await factory.Register("owner@example.test", "Auto"); using var owned = owner;
        var userPath = $"/api/admin/users/{user.Id}/access";
        (await Change(admin, userPath, false, true)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync("/api/auth/me")).StatusCode);
        var dealerPath = $"/api/admin/dealerships/{user.Dealership!.Id}/access";
        (await Change(admin, dealerPath, false, true)).EnsureSuccessStatusCode();
        (await Change(admin, dealerPath, true, false)).EnsureSuccessStatusCode();
        using var login = factory.Client(); await AuthApiFactory.Csrf(login);
        Assert.Equal(HttpStatusCode.Unauthorized, (await login.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "Test!SecurePassword123" })).StatusCode);
        (await Change(admin, userPath, true, false)).EnsureSuccessStatusCode();
        (await login.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "Test!SecurePassword123" })).EnsureSuccessStatusCode();
    }
    [Fact]
    public async Task MutationRequiresCsrfValidReasonAndExpectedStateAndProtectsAdmins()
    {
        using var factory = new AuthApiFactory(); using var admin = await Admin(factory);
        var (owner, user) = await factory.Register("owner@example.test", "Auto"); using var owned = owner;
        var path = $"/api/admin/users/{user.Id}/access";
        Assert.Equal(HttpStatusCode.Forbidden, (await Change(owner, path, false, true)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Change(admin, path, false, true, "   ")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsJsonAsync(path, new { reason = "Missing values" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Change(admin, path, false, false)).StatusCode);
        var me = (await admin.GetFromJsonAsync<CurrentUserDto>("/api/auth/me"))!;
        Assert.Equal(HttpStatusCode.Conflict, (await Change(admin, $"/api/admin/users/{me.Id}/access", false, true)).StatusCode);
        admin.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await Change(admin, path, false, true)).StatusCode);
        await AuthApiFactory.Csrf(admin);
        (await Change(admin, path, true, true)).EnsureSuccessStatusCode(); // No-op: no audit record.
        Assert.Equal(0, (await admin.GetFromJsonAsync<AdminPage<AdminAuditDto>>("/api/admin/audit"))!.TotalCount);
        using var db = factory.TenantDb(null); Assert.True((await db.Users.SingleAsync(u => u.Id == user.Id)).IsActive);
    }
    [Fact]
    public async Task CookieValidationChecksAccessEvenWithoutSecurityStampChange()
    {
        using var factory = new AuthApiFactory(); var (owner, user) = await factory.Register("owner@example.test", "Auto"); using var owned = owner;
        using var db = factory.TenantDb(null);
        (await db.Dealerships.SingleAsync(d => d.Id == user.Dealership!.Id)).IsActive = false;
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync("/api/auth/me")).StatusCode);
    }
}
