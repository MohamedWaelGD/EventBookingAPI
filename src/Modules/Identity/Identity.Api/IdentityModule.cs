using System.Text;
using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using FluentValidation;
using Identity.Api.Endpoints;
using Identity.Application;
using Identity.Application.Abstractions;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Repositories;
using Identity.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api;

public class IdentityModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<IdentityDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "identity"));
        });

        services.Configure<JwtOptions>(
            services.BuildServiceProvider().GetRequiredService<IConfiguration>()
                .GetSection(JwtOptions.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IIdentityUnitOfWork, IdentityUnitOfWork>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        var applicationAssembly = typeof(IdentityApplicationAssemblyMarker).Assembly;

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(applicationAssembly));

        services.AddValidatorsFromAssembly(applicationAssembly);

        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            var sp = services.BuildServiceProvider();
            var jwtOptions = sp.GetRequiredService<IConfiguration>()
                .GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidAudience = jwtOptions.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtOptions.SecretKey))
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy =>
                policy.RequireRole("Admin"));
        });
    }

    public void ConfigureApp(WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapIdentityEndpoints();
    }
}
