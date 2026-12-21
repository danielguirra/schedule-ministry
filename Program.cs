using ApiEscala.Database;
using ApiEscala.Exceptions;
using ApiEscala.Middlewares;
using ApiEscala.Modules.Auth;
using ApiEscala.Modules.Guard;
using ApiEscala.Modules.Member;
using ApiEscala.Modules.Ministry;
using ApiEscala.Modules.Schedule;
using ApiEscala.Modules.Users;
using ApiEscala.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=schedule-ministry.db";
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelAndHandleErrorsFilter>();
}).ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true);

builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

string[] corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (corsOrigins.Length > 0)
            policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.AddUserModule();
builder.Services.AddMemberModule();
builder.Services.AddScheduleModule();
builder.Services.AddMinistryModule();
builder.Services.AddAuthModule(builder.Configuration);
builder.Services.AddGuardModule();

WebApplication app = builder.Build();

// Banco SQLite: cria/atualiza via migrations e semeia o primeiro admin se configurado.
using (IServiceScope scope = app.Services.CreateScope())
{
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    string? adminUser = builder.Configuration["Admin:UserName"];
    string? adminPassword = builder.Configuration["Admin:Password"];
    if (!db.Users.Any() && !string.IsNullOrWhiteSpace(adminUser) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var admin = new UserModel
        {
            Name = builder.Configuration["Admin:Name"] ?? "Administrador",
            UserName = adminUser,
            Password = "",
            Role = ApiEscala.Enum.Roles.Admin,
        };
        admin.Password = new PasswordHasher<UserModel>().HashPassword(admin, adminPassword);
        db.Users.Add(admin);
        db.SaveChanges();
    }
}

app.UseMiddleware<JsonExceptionHandlingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseRouting();
app.UseCors();
app.UseGuardModule();
app.MapOpenApi();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

public partial class Program { }
