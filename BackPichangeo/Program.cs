using BackPichangeo.Data;
using BackPichangeo.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

//Servicio del dbContext para la base de datos de postgre
//builder.Services.AddDbContext<ApplicationDbContext>(options =>
  //options.UseSqlServer(
    //builder.Configuration.GetConnectionString("DefaultConnection")
 //));

// Controladores estándar de la API
builder.Services.AddControllers();

// Configuración nativa de .NET para documentar la API
builder.Services.AddOpenApi();

// A) Configurar Entity Framework Core con tu Cadena de Conexión y Reintentos
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlServerOptionsAction: sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5, // Intentará conectarse 5 veces antes de rendirse
                maxRetryDelay: TimeSpan.FromSeconds(30), // Esperará hasta 30 segundos entre intentos
                errorNumbersToAdd: null);
        });
});

// 1. Inyección de dependencias de TU servicio
builder.Services.AddScoped<itokenservice, TokenService>();

// 2. Configuración de JWT
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Secret"]!); // Lee la clave secreta de tu appsettings.json

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
        ClockSkew = TimeSpan.Zero // Hace que el token expire exactamente al segundo, sin tiempo de gracia
    };
});

builder.Services.AddScoped<ICommentFilterService, CommentFilterService>();
var app = builder.Build();


//Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
   app.MapOpenApi();
}

//app.UseHttpsRedirection();
app.UseAuthentication(); // Primero validas QUIÉN es el usuario
app.UseAuthorization();  // Luego validas QUÉ puede hacer

app.MapControllers();

app.Run();
