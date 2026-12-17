using Microsoft.EntityFrameworkCore;
using Taasinge.Data.Models;

var builder = WebApplication.CreateBuilder(args);

// From user-secrets while developing. Never in appsettings.json: the repository is public.
string connectionString = builder.Configuration.GetConnectionString("Test")
    ?? throw new InvalidOperationException("ConnectionStrings:Test is missing. Set it with dotnet user-secrets.");

builder.Services.AddDbContext<TaasingeContext>(options => options.UseMySQL(connectionString));
builder.Services.AddRazorPages();

var app = builder.Build();

app.MapRazorPages();

app.Run();
