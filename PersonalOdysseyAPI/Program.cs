using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Npgsql;
using PersonalOdysseyAPI.Background;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Interceptors;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Environments;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Models;
using PersonalOdysseyAPI.Security.Policies;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Configuración JWT (sección "Jwt" de appsettings)
AuthConfigEnv.Cargar(builder.Configuration);

// 2. Base de datos: un DbContext por request, con el interceptor que registra el actor para la auditoría
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditoriaSesionInterceptor>();
builder.Services.AddDbContext<PersonalOdysseyEntities>((sp, options) =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PersonalOdyssey"))
        .AddInterceptors(sp.GetRequiredService<AuditoriaSesionInterceptor>()));

// 3. Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(config =>
    {
        config.MapInboundClaims = false;
        config.TokenValidationParameters = AuthConfigEnv.CrearParametrosValidacion();
        config.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                // El refresh token solo sirve para pedir tokens nuevos en POST /token
                var tipoToken = context.Principal?.FindFirstValue(AuthClaimTypes.TipoToken);
                if (tipoToken != TokenClaims.TipoAcceso)
                {
                    context.Fail("Se requiere un access token.");
                    return;
                }

                // La cuenta debe seguir activa y conservar el perfil y el rol con que se emitió el token
                var db = context.HttpContext.RequestServices.GetRequiredService<PersonalOdysseyEntities>();
                if (!await CuentaVigenteAsync(db, context.Principal!, context.HttpContext.RequestAborted))
                    context.Fail("La cuenta ya no tiene acceso.");
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(ConRuta(context.HttpContext,
                    ApiResponse.Error("Se requiere un access token válido", CodigosError.NoAutenticado)));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(ConRuta(context.HttpContext,
                    ApiResponse.Error("No tenés permiso para esta acción", CodigosError.SinPermiso)));
            }
        };
    });

// 4. Authorization: policies Cliente, Personal y Admin
builder.Services.AddAuthorization(AuthPolicies.Configurar);

// 5. Helpers de Security
builder.Services.AddScoped<PasswordValidate>();
builder.Services.AddScoped<TokenClaims>();
builder.Services.AddScoped<TokenGenerator>();

// 6. MVC: PascalCase, fechas locales de Honduras y guard manual de ModelState
builder.Services.AddControllers(options => options.Filters.Add<ApiResponsePathFilter>())
    .AddJsonOptions(x =>
    {
        x.JsonSerializerOptions.PropertyNamingPolicy = null;
        x.JsonSerializerOptions.Converters.Add(new FechaHondurasJsonConverter());
    })
    .ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true);

// Mismo formato para lo que escriben los eventos JWT y el manejador de excepciones fuera de MVC
builder.Services.ConfigureHttpJsonOptions(x =>
{
    x.SerializerOptions.PropertyNamingPolicy = null;
    x.SerializerOptions.Converters.Add(new FechaHondurasJsonConverter());
});

// 7. Tarea de vencimiento dentro del proceso
builder.Services.AddHostedService<VencimientoReservasJob>();

// 8. OpenAPI + esquema Bearer aplicado a las operaciones protegidas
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

    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var protegida = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
        if (protegida)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });
        }

        return Task.CompletedTask;
    });
});

var app = builder.Build();

// Errores no controlados con el mismo contrato ApiResponse
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var postgres = (error as DbUpdateException)?.InnerException as PostgresException ?? error as PostgresException;

    var (status, respuesta) = postgres?.SqlState switch
    {
        PostgresErrorCodes.UniqueViolation => (StatusCodes.Status409Conflict,
            ApiResponse.Error("Ya existe un registro con esos datos", CodigosError.RegistroDuplicado)),
        PostgresErrorCodes.ForeignKeyViolation => (StatusCodes.Status409Conflict,
            ApiResponse.Error("El registro hace referencia a datos inexistentes o en uso", CodigosError.ReferenciaInvalida)),
        _ => (StatusCodes.Status500InternalServerError,
            ApiResponse.Error("Ocurrió un error interno", CodigosError.ErrorInterno))
    };

    context.Response.StatusCode = status;
    await context.Response.WriteAsJsonAsync(ConRuta(context, respuesta));
}));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes("Bearer"));
}

app.UseHttpsRedirection();

// Imágenes de paquetes guardadas en wwwroot/uploads
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

static ApiResponse ConRuta(HttpContext context, ApiResponse respuesta)
{
    respuesta.Path = context.Request.Path;
    return respuesta;
}

static async Task<bool> CuentaVigenteAsync(PersonalOdysseyEntities db, ClaimsPrincipal principal, CancellationToken ct)
{
    if (!int.TryParse(principal.FindFirstValue(AuthClaimTypes.UsuarioId), out var usuarioId))
        return false;

    var cuenta = await db.Usuarios.AsNoTracking()
        .Where(x => x.Id == usuarioId && x.Activo && !x.Eliminado)
        .Select(x => new
        {
            Tipo = x.TipoUsuario.Codigo,
            ClienteId = x.ClienteUsuario != null && !x.ClienteUsuario.Eliminado ? (int?)x.ClienteUsuario.Id : null,
            EmpleadoId = x.EmpleadoUsuario != null && !x.EmpleadoUsuario.Eliminado ? (int?)x.EmpleadoUsuario.Id : null,
            Rol = x.EmpleadoUsuario != null ? x.EmpleadoUsuario.Rol.Codigo : null
        })
        .FirstOrDefaultAsync(ct);

    if (cuenta is null || cuenta.Tipo != principal.FindFirstValue(AuthClaimTypes.TipoUsuario))
        return false;

    if (cuenta.Tipo == CodigosCuenta.TipoCliente)
        return cuenta.ClienteId?.ToString() == principal.FindFirstValue(AuthClaimTypes.ClienteId);

    if (cuenta.Tipo == CodigosCuenta.TipoEmpleado)
        return cuenta.EmpleadoId?.ToString() == principal.FindFirstValue(AuthClaimTypes.EmpleadoId)
               && cuenta.Rol == principal.FindFirstValue(AuthClaimTypes.Rol);

    return false;
}
