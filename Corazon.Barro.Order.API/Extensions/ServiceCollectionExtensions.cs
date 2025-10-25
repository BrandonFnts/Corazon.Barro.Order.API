using Corazon.Barro.Application;
using Corazon.Barro.Application.Interfaces;
using Corazon.Barro.Application.Services;
using Corazon.Barro.Domain.Interfaces;
using Corazon.Barro.Infraestructure.DataContext;
using Corazon.Barro.Infraestructure.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;

namespace Corazon.Barro.ShoppingCart.API.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCustomServices(this IServiceCollection services, IConfiguration configuration)
        {
            // DbContext
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            // Repositorios
            services.AddScoped<IOrderRepository, OrderRepository>();

            // Servicios de aplicación
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<ICartService, CartService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IOrderService, OrderService>();

            // HttpContextAccessor
            services.AddHttpContextAccessor();
            services.AddTransient<BackendApiAuthenticationHttpClientHandler>();

            // Configuración de Clientes HTTP
            services.AddHttpClient("ProductApi_User", client =>
            {
                client.BaseAddress = new Uri(configuration["ServiceUrls:ProductApi"]);
            })
            .AddHttpMessageHandler<BackendApiAuthenticationHttpClientHandler>();

            services.AddHttpClient("ProductApi_S2S", client =>
            {
                client.BaseAddress = new Uri(configuration["ServiceUrls:ProductApi"]);

                var apiKey = configuration["InternalApiService:ApiKey"];

                client.DefaultRequestHeaders.Add("Order-Api-Key", apiKey);
            });

            services.AddHttpClient("CartApi_User", client =>
            {
                client.BaseAddress = new Uri(configuration["ServiceUrls:CartApi"]);
            })
            .AddHttpMessageHandler<BackendApiAuthenticationHttpClientHandler>();
            services.AddHttpClient("CartApi_S2S", client =>
            {
                client.BaseAddress = new Uri(configuration["ServiceUrls:CartApi"]);

                var apiKey = configuration["InternalApiService:ApiKey"];

                client.DefaultRequestHeaders.Add("Order-Api-Key", apiKey);
            });


            services.AddHttpClient("Stripe", client =>
            {
                client.BaseAddress = new Uri("https://api.stripe.com/");
                var secretKey = configuration["Stripe:SecretKey"];
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", secretKey);
            });

            // Configuración de CORS
            services.AddCors(options =>
            {
                options.AddPolicy("AllowSpecificOrigins", builder =>
                {
                    builder.WithOrigins("https://example.com", "http://localhost:4321")
                           .AllowAnyHeader()
                           .AllowCredentials();
                });

                options.AddPolicy("AllowAll", builder =>
                {
                    builder.AllowAnyOrigin()
                           .AllowAnyHeader()
                           .AllowAnyMethod();
                });
            });

            // AutoMapper
            services.AddAutoMapper(cfg => {
                cfg.AddProfile<MappingProfile>();
            });

            return services;
        }
    }
}
