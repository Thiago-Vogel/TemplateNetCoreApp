using AppCore.Implementations;
using AppCore.Services;
using Infrastructure.DataTypes;
using Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace IoC
{
    public class DependencyContainer
    {
        public static void RegisterServices(IServiceCollection services, IConfiguration _configuration, bool isDevelopment)
        {
            var currentUrl = _configuration.GetSection("AppUrl").Value;
            services.AddHttpClient("Self", client =>
            {
                client.BaseAddress = new Uri(currentUrl);
                client.Timeout = TimeSpan.FromMinutes(1);
            });

            var newSchema = _configuration.GetSection("SqlServerNewSchema");
            if (isDevelopment)
            {
                services.AddDbContext<EF_Context>(options =>
                    options.UseSqlite("Data Source=Desenvolvimento.db"));
            }
            else if (newSchema["Migration"] == EF_SqlServerContext.InitialMigrationId)
            {
                var connectionString = newSchema["ConnectionString"];
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("SqlServerNewSchema:ConnectionString is required for the selected SQL Server schema.");
                }

                services.AddDbContext<EF_Context, EF_SqlServerContext>(options =>
                    options.UseSqlServer(connectionString));
            }
            else
            {
                services.AddDbContext<EF_Context>(options =>
                    options.UseSqlServer(ApplyLegacyEncryptionDefault(_configuration.GetConnectionString("SqlServer"))));
            }

            services.AddScoped(typeof(IEF_Repository<>), typeof(EF_Repository<>));
            services.AddScoped(typeof(IEF_Service<>), typeof(EF_Service<>));
        }

        private static string ApplyLegacyEncryptionDefault(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return connectionString;
            }

            var builder = new SqlConnectionStringBuilder(connectionString);
            if (builder.ShouldSerialize(nameof(SqlConnectionStringBuilder.Encrypt)))
            {
                return connectionString;
            }

            builder.Encrypt = SqlConnectionEncryptOption.Optional;
            return builder.ConnectionString;
        }
    }
}
