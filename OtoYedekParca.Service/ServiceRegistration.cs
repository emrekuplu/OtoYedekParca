using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OtoYedekParca.Core.Interfaces;
using OtoYedekParca.Data.Context;
using OtoYedekParca.Data.Repositories;
using OtoYedekParca.Service.Interfaces;
using OtoYedekParca.Service.Services;

namespace OtoYedekParca.Service;

public static class ServiceRegistration
{
    public static void AddServiceDependencies(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IBackupService, BackupService>();
        services.AddScoped<ITestDataSeeder, TestDataSeeder>();
        services.AddSingleton<IDatabaseNotificationService, DatabaseNotificationService>();
    }
}
