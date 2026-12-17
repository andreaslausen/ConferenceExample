using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ConferenceExample.Authentication;

public static class ServiceCollectionExtensions
{
    public const string DefaultDemoJwtSecret =
        "YourSecretKeyHereMinimum32CharactersLongForHS256Algorithm";

    public static IServiceCollection AddAuthenticationServices(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var jwtSettings = configuration.GetSection("Jwt").Get<JwtSettings>()
            ?? throw new InvalidOperationException("JWT settings not found in configuration");

        services.AddSingleton(jwtSettings);
        services.Configure<RegistrationSettings>(
            configuration.GetSection(RegistrationSettings.SectionName)
        );
        services.AddScoped<IUserRepository, MongoDbUserRepository>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUserService>();
        services.AddScoped<Conference.Application.ICurrentUserService>(sp =>
            sp.GetRequiredService<CurrentUserService>()
        );
        services.AddScoped<Speaker.Application.ICurrentUserService>(sp =>
            sp.GetRequiredService<CurrentUserService>()
        );
        services.AddScoped<Talk.Application.ICurrentUserService>(sp =>
            sp.GetRequiredService<CurrentUserService>()
        );

        services
            .AddAuthentication(options =>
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
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.Secret)
                    ),
                    // Prevent claim type mapping (e.g., 'sub' -> 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier')
                    NameClaimType = "sub",
                    RoleClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role",
                };

                // Disable default claim mapping to preserve JWT standard claim names
                options.MapInboundClaims = false;

                options.Events = JwtBearerLogging.Events();
            });

        services.AddAuthorization();

        return services;
    }
}
