using _1.PresentationLayer.Filters;
using _4.Common.Wrappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

namespace _1.PresentationLayer.Extensions
{
    /// <summary>Controladores, CORS y Swagger.</summary>
    public static class ApiExtensions
    {
        public const string FrontendCorsPolicy = "AllowFrontend";

        public static IServiceCollection AddApiControllers(this IServiceCollection services)
        {
            services.AddControllers(options =>
                {
                    // Todas las excepciones no controladas salen con formato ApiResponse
                    // (BusinessException -> 400, ConflictException -> 409, NotFoundException -> 404, resto -> 500)
                    options.Filters.Add<BusinessExceptionFilter>();
                })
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

                        return new BadRequestObjectResult(new ApiResponse<object>(3, firstError));
                    };
                });

            return services;
        }

        public static IServiceCollection AddFrontendCors(this IServiceCollection services)
        {
            services.AddCors(options =>
            {
                options.AddPolicy(FrontendCorsPolicy, policy =>
                {
                    policy.WithOrigins("http://localhost:4200")
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            return services;
        }

        public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(options =>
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

            return services;
        }
    }
}
