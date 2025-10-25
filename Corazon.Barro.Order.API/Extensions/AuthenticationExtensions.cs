using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;

namespace Corazon.Barro.ShoppingCart.API.Extensions
{
    public static class AuthenticationExtensions
    {
        /// <summary>
        /// Configura JWT Bearer Authentication para la API.
        /// Lee los valores desde ApiSettings:JwOptions:{Secret, Issuer, Audience}.
        /// </summary>
        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var secretKey = configuration["ApiSettings:JwtOptions:Secret"];
            if (string.IsNullOrWhiteSpace(secretKey))
                throw new InvalidOperationException("ApiSettings:JwtOptions:Secret no está configurado.");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = true;
                options.SaveToken = true;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero,
                    //ValidIssuer = configuration["ApiSettings:JwtOptions:Issuer"],
                    //ValidAudience = configuration["ApiSettings:JwtOptions:Audience"],
                    ValidIssuer = "barro-auth-api",
                    ValidAudience = "barro-client",
                    IssuerSigningKey = key,
                    RoleClaimType = ClaimTypes.Role
                };
            });

            services.AddAuthorization(options =>
            {
                options.AddPolicy("PublicFiles", policy =>
                    policy.RequireAssertion(context =>
                    {
                        var path = context.Resource as HttpRequest;
                        if (path != null && path.Path.StartsWithSegments("/ProductImages"))
                            return true;
                        return context.User.Identity?.IsAuthenticated ?? false;
                    }));

                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            return services;
        }

        /// <summary>
        /// Configura Swagger con autenticación JWT integrada.
        /// </summary>
        public static IServiceCollection AddSwaggerWithJwtAuthentication(this IServiceCollection services)
        {
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Products API",
                    Version = "v1",
                    Description = "API para la gestión de productos e imágenes"
                });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Ejemplo: 'Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...'"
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

            return services;
        }
    }
}
