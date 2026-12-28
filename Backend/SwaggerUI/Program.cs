using System;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Scene_WebAPIvegpontok.Models;
using Scene_WebAPIvegpontok.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. DbContext konfigurálása az appsettings.json alapján
string? connstr = builder.Configuration["sceneConnectionstring"]
    ?? builder.Configuration.GetConnectionString("sceneConnectionstring")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connstr))
{
    throw new InvalidOperationException("Hiányzik a connection string az appsettings.json fájlból!");
}

builder.Services.AddDbContext<SceneContext>(options =>
{
    options.UseMySql(
        connstr,
        ServerVersion.Parse("10.4.32-mariadb")
    );
});

// 2. CORS beállítások
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });

    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// 3. JWT Authentication regisztrációja
var jwtSettings = builder.Configuration.GetSection("Jwt");
var keyString = jwtSettings["Key"]
    ?? throw new InvalidOperationException("Hiányzik a Jwt:Key beállítás az appsettings.json fájlból!");
var key = Encoding.UTF8.GetBytes(keyString);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine($"[JWT HIBA] Hitelesítés sikertelen: {context.Exception.Message}");
            return Task.CompletedTask;
        },
        OnChallenge = context =>
        {
            Console.WriteLine($"[JWT HIBA] Letiltva: {context.Error}, {context.ErrorDescription}");
            return Task.CompletedTask;
        }
    };
});

// 4. Szolgáltatások (Services) regisztrációja
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<ArtistService>();
builder.Services.AddScoped<VendorService>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<PerformanceService>();
builder.Services.AddScoped<EventVendorService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<EventPhotoService>();
builder.Services.AddScoped<EventReviewService>();
builder.Services.AddScoped<XpTransactionService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpClient<ImageModerationService>();

// 5. Swagger beállítása Bearer Token támogatással
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SCENE Web API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Illeszd be az Access Tokent (a 'Bearer ' elõtagot a Swagger automatikusan hozzáadja):",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// 6. Adatbázis létrehozása és alap admin felhasználó seedelése
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<SceneContext>();
        context.Database.EnsureCreated();

        if (!context.Users.Any(u => u.Username == "admin"))
        {
            var authService = services.GetRequiredService<AuthService>();
            var adminDto = new Scene_WebAPIvegpontok.DTOs.CreateUserDto
            {
                Username = "admin",
                Email = "admin@scene.hu",
                Password = "Admin123!",
                DisplayName = "Rendszergazda",
                Role = "Admin"
            };

            var (success, error) = await authService.Register(adminDto);
            if (!success)
            {
                Console.WriteLine("Admin létrehozása sikertelen: " + error);
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Seed / DB init hiba: " + ex.Message);
    }
}

// 7. Middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "SCENE Web API v1");
    });
}

app.UseRouting();
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles();

app.MapControllers();

app.Run();