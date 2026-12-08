using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Infrastructure.Persistence.Data;
using StockIQ.Infrastructure.Services;
using StockIQ.API.Services;
;


var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<StockIQDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
// Identity
builder.Services.AddIdentity<Microsoft.AspNetCore.Identity.IdentityUser, Microsoft.AspNetCore.Identity.IdentityRole>(options =>
{
    // Bloqueo de cuenta: 5 intentos fallidos seguidos = cuenta bloqueada 10 minutos
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
})
    .AddEntityFrameworkStores<StockIQDbContext>()
    .AddErrorDescriber<SpanishIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

// JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
        ValidAudience = builder.Configuration["JwtSettings:Audience"],
        IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:SecretKey"]!))
    };
});


// IStockIQDbContext ? StockIQDbContext (inyección de dependencias)
builder.Services.AddScoped<IStockIQDbContext, StockIQDbContext>();
builder.Services.AddScoped<IPrediccionService, PrediccionService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<DemoDataService>();


// MediatR
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(
        typeof(StockIQ.Application.Features.Categorias.Commands.CrearCategoriaCommand).Assembly));

// FluentValidation
builder.Services.AddValidatorsFromAssembly(
    typeof(StockIQ.Application.Features.Ventas.Commands.RegistrarVentaValidator).Assembly);


// Controllers
builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "StockIQ API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Ingresá el token JWT"
    });
    c.AddSecurityRequirement(new()
    {
        {
            new()
            {
                Reference = new()
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS (para Blazor)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazor", policy =>
        policy.WithOrigins("https://localhost:7001" , "http://localhost:5004")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseMiddleware<StockIQ.API.Middlewares.ErrorHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseCors("AllowBlazor");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();


// Seed: roles, migración de roles viejos y usuario admin inicial
using (var scope = app.Services.CreateScope())
{
    var userManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Microsoft.AspNetCore.Identity.IdentityUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.RoleManager<Microsoft.AspNetCore.Identity.IdentityRole>>();

    // Crear roles
    string[] roles = { "Admin", "Empleado" };
    foreach (var rol in roles)
    {
        if (!await roleManager.RoleExistsAsync(rol))
            await roleManager.CreateAsync(new Microsoft.AspNetCore.Identity.IdentityRole(rol));
    }

    // Los usuarios con roles viejos pasan a "Empleado"
    foreach (var viejo in new[] { "Vendedor", "Deposito" })
    {
        var rolViejo = await roleManager.FindByNameAsync(viejo);
        if (rolViejo == null) continue;

        foreach (var u in await userManager.GetUsersInRoleAsync(viejo))
        {
            await userManager.RemoveFromRoleAsync(u, viejo);
            if (!await userManager.IsInRoleAsync(u, "Empleado"))
                await userManager.AddToRoleAsync(u, "Empleado");
        }

        await roleManager.DeleteAsync(rolViejo);
    }

    // Crear usuario admin
    var adminEmail = "admin@stockiq.com";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        adminUser = new Microsoft.AspNetCore.Identity.IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };
        await userManager.CreateAsync(adminUser, "Admin123!");
        await userManager.AddToRoleAsync(adminUser, "Admin");
    }
}

app.Run();