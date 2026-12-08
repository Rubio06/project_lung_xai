using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;
using _2.BusinessLayer.Services;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using _1.PresentationLayer.Security;
using _4.Common.Constants;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;


// Carga las claves del archivo .env (busca hacia carpetas superiores hasta encontrarlo).
// NoClobber: si la variable ya existe (por ejemplo en Docker), no la sobrescribe.
// Si no hay .env (dentro del contenedor), no hace nada.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Los errores de validacion de los DTOs ([Required], [StringLength]...) se devuelven
        // con el mismo formato ApiResponse que el resto de la API.
        options.InvalidModelStateResponseFactory = context =>
        {
            var firstError = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Datos invalidos." : e.ErrorMessage)
                .FirstOrDefault() ?? "Datos invalidos.";

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new ApiResponse<object>(3, firstError));
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Conexion a base de datos
var sqlString = builder.Configuration.GetConnectionString("sqlString");
builder.Services.AddScoped<IAuthDL>(u => new AuthDL(sqlString!));
builder.Services.AddScoped<IAuthBL, AuthBL>();

builder.Services.AddScoped<IHomeDL>(u => new HomeDL(sqlString!));
builder.Services.AddScoped<IHomeBL, HomeBL>();

builder.Services.AddScoped<IUserDL>(u => new UserDL(sqlString!));
builder.Services.AddScoped<IUserBL, UserBL>();

builder.Services.AddScoped<JwtBL>();
builder.Services.AddScoped<IEmailService, EmailService>();

// Configuracion JWT
var jwtKey = builder.Configuration["Jwt:Key"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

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
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        RoleClaimType = System.Security.Claims.ClaimTypes.Role
    };
});

// Definir la politica de CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "1.PresentationLayer", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingresa tu token JWT (sin la palabra 'Bearer', solo el token)"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            new List<string>()
        }
    });
});

// Por defecto TODOS los endpoints exigen token.
// Los publicos (login, olvide contrasena...) se marcan con [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // Endpoints de administracion: rol Administrador en el token y confirmado en la base de datos
    options.AddPolicy(Policies.AdministradorActivo, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new ActiveAdminRequirement()));
});
builder.Services.AddScoped<IAuthorizationHandler, ActiveAdminHandler>();



var app = builder.Build();
app.UseRouting();

app.UseStaticFiles();
app.UseCors("AllowFrontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();