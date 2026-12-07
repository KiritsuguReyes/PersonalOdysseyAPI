using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Security.Environments;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Models;
using PersonalOdysseyAPI.Security.Policies;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Configuración JWT (sección "Jwt" de appsettings)
AuthConfigEnv.Cargar(builder.Configuration);

// 2. Base de datos: un solo DbContext, una instancia por request, inyectado en cada controlador
builder.Services.AddDbContext<PersonalOdysseyEntities>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PersonalOdyssey")));

// 3. Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(config =>
    {
        config.MapInboundClaims = false;
        config.TokenValidationParameters = AuthConfigEnv.CrearParametrosValidacion();
        config.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                // El refresh token solo sirve para pedir tokens nuevos en POST /token
                var tipoToken = context.Principal?.FindFirstValue(AuthClaimTypes.TipoToken);
                if (tipoToken != TokenClaims.TipoAcceso)
                    context.Fail("Se requiere un access token.");

                return Task.CompletedTask;
            }
        };
    });

// 4. Authorization: policies Cliente, Personal y Admin
builder.Services.AddAuthorization(AuthPolicies.Configurar);

// 5. Helpers de Security
builder.Services.AddScoped<PasswordValidate>();
builder.Services.AddScoped<TokenClaims>();
builder.Services.AddScoped<TokenGenerator>();

builder.Services.AddControllers()
    .AddJsonOptions(x => x.JsonSerializerOptions.PropertyNamingPolicy = null);

// 6. OpenAPI + esquema Bearer para probar con token desde Scalar
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "access_token obtenido en POST /token"
        };
        return Task.CompletedTask;
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes("Bearer"));
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
