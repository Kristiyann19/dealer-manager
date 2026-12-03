using DealerManager.WebAPI.Identity;
using DealerManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DealerManager.WebAPI.Extensions;
using DealerManager.WebAPI.ExceptionHandling;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<DealerManagerDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("MainDbConnectionString")
    ));

builder.Services.AddControllers();
builder.Services.AddDealerIdentity(builder.Environment);
builder.Services.ConfigureRepositories();
builder.Services.ConfigureServices();
builder.Services.ConfigureAutoMapper();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CandidateExceptionHandler>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();
if (args.Contains("--create-admin", StringComparer.Ordinal))
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var provisioner = scope.ServiceProvider.GetRequiredService<DealerManager.Infrastructure.Service.Identity.AdminAccountProvisioner>();
        var created = await provisioner.Create(builder.Configuration["AdminBootstrap:Email"], builder.Configuration["AdminBootstrap:Password"]);
        app.Logger.LogInformation(created ? "Administrator account created." : "Administrator account already exists; no changes made.");
    }
    await app.DisposeAsync();
    return;
}
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
