using BlazorTutorial.Application.Interfaces;
using BlazorTutorial.Infrastructure.Persistence;
using BlazorTutorial.Infrastructure.Services;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorTutorial.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        var connectionString = configuration.GetConnectionString("OracleConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'OracleConnection' is not configured. " +
                "개발 환경: dotnet user-secrets set \"ConnectionStrings:OracleConnection\" \"<연결 문자열>\" --project BlazorTutorial.Web / " +
                "운영·Docker: 환경변수 ConnectionStrings__OracleConnection 을 설정하세요.");

        // 1. Dapper용 격리된 IDbConnectionFactory 등록
        services.AddSingleton<IDbConnectionFactory>(_ => new OracleDbConnectionFactory(connectionString));

        // 2. EF Core 10 IDbContextFactory 등록 (Blazor Circuit 멀티스레딩 안전성 확보)
        services.AddDbContextFactory<AppDbContext>(options =>
        {
            options.UseOracle(connectionString);
        });

        // 3. 비즈니스 서비스 등록
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAssetService, AssetService>();
        services.AddScoped<IWorkOrderService, WorkOrderService>();
        services.AddScoped<ITelemetryService, TelemetryService>();

        return services;
    }
}
