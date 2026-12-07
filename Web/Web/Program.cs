using System;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.CommandLine;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Hosting;

namespace Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            const string webHostPrefix = "ASPNETCORE_";
            var applicationName = typeof(Startup).Assembly.GetName().Name;
            var useDevelopmentDatabase = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development";

            using var commandLine = new ConfigurationManager();
            commandLine.AddCommandLine(args);

            using var hostConfiguration = new ConfigurationManager();
            hostConfiguration.AddEnvironmentVariables("DOTNET_");
            hostConfiguration.AddCommandLine(args);
            hostConfiguration.AddEnvironmentVariables(webHostPrefix);

            // CreateBuilder consumes these settings before the application sources are restored.
            var bootstrapSettings = commandLine.AsEnumerable()
                .Where(setting => setting.Value != null)
                .ToDictionary(setting => setting.Key, setting => setting.Value, StringComparer.OrdinalIgnoreCase);
            bootstrapSettings[HostDefaults.ApplicationKey] = applicationName;
            bootstrapSettings[WebHostDefaults.PreventHostingStartupKey] =
                hostConfiguration[WebHostDefaults.PreventHostingStartupKey] ?? "false";
            bootstrapSettings[WebHostDefaults.HostingStartupAssembliesKey] =
                hostConfiguration[WebHostDefaults.HostingStartupAssembliesKey] ?? string.Empty;
            bootstrapSettings[WebHostDefaults.HostingStartupExcludeAssembliesKey] =
                hostConfiguration[WebHostDefaults.HostingStartupExcludeAssembliesKey] ?? string.Empty;
            var bootstrapArgs = bootstrapSettings.Select(setting => $"--{setting.Key}={setting.Value}").ToArray();

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = bootstrapArgs,
                EnvironmentName = hostConfiguration[HostDefaults.EnvironmentKey],
                ApplicationName = applicationName,
                ContentRootPath = hostConfiguration[HostDefaults.ContentRootKey]
            });

            var sources = builder.Configuration.Sources;
            for (var index = 0; index < sources.Count; index++)
            {
                if (sources[index] is CommandLineConfigurationSource source && ReferenceEquals(source.Args, bootstrapArgs))
                {
                    sources[index] = new CommandLineConfigurationSource { Args = args };
                }
            }

            // Preserve the web host settings as the last hosting defaults before app configuration.
            var webHostSource = sources.OfType<EnvironmentVariablesConfigurationSource>()
                .First(source => source.Prefix == webHostPrefix);
            var firstAppSettingsSource = sources.OfType<JsonConfigurationSource>().First();
            sources.Remove(webHostSource);
            sources.Insert(sources.IndexOf(firstAppSettingsSource), webHostSource);

            var startup = new Startup(builder.Configuration);
            startup.ConfigureServices(builder.Services, useDevelopmentDatabase);

            var app = builder.Build();
            startup.Configure(app);
            app.Run();
        }
    }
}
