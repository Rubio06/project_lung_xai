using _1.PresentationLayer.Security;
using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Security;
using _2.BusinessLayer.Services;
using _3.DataLayer.Database;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;

namespace _1.PresentationLayer.Extensions
{
    /// <summary>
    /// Registro de repositorios y servicios de negocio.
    /// Modulo nuevo: agrega su XDL en AddDataLayer y su XBL en AddBusinessLayer.
    /// </summary>
    public static class LayersExtensions
    {
        public static IServiceCollection AddDataLayer(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<ISqlConnectionFactory>(
                new SqlConnectionFactory(configuration.GetConnectionString("sqlString")!));

            services.AddScoped<IAuthDL, AuthDL>();
            services.AddScoped<IHomeDL, HomeDL>();
            services.AddScoped<IAuditDL, AuditDL>();
            services.AddScoped<IUserDL, UserDL>();
            services.AddScoped<IPermissionDL, PermissionDL>();
            services.AddScoped<IPatientDL, PatientDL>();

            return services;
        }

        public static IServiceCollection AddBusinessLayer(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<IAuthBL, AuthBL>();
            services.AddScoped<IHomeBL, HomeBL>();
            services.AddScoped<IUserBL, UserBL>();
            services.AddScoped<IPermissionBL, PermissionBL>();
            services.AddScoped<IPatientBL, PatientBL>();

            // Auditoria: el contexto (usuario, IP) sale del HttpContext de la peticion
            services.AddHttpContextAccessor();
            services.AddScoped<IAuditContext, HttpAuditContext>();
            services.AddScoped<IAuditService, AuditService>();

            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<JwtService>();
            // Cifrado del secreto MFA: se crea aqui para que falle al arrancar si falta MFA__ENCRYPTIONKEY
            services.AddSingleton(new MfaSecretProtector(configuration));

            return services;
        }
    }
}
