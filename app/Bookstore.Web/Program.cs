
    using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using System.Data.Entity;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc.NewtonsoftJson;

namespace Bookstore
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add connection strings from Web.config
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

            // Store configuration in static ConfigurationManager
            ConfigurationManager.Configuration = builder.Configuration;

            // Add services to the container (formerly ConfigureServices)
            builder.Services.AddControllersWithViews(options =>
            {
                // Configure MVC options from Web.config appSettings
                options.EnableEndpointRouting = true;
            });

            // Configure JSON serialization to use Newtonsoft.Json
            builder.Services.AddControllers()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });

            // Register areas
            builder.Services.AddMvc()
                .AddMvcOptions(options => {
                    // Client validation settings from Web.config
                    if (!builder.Configuration.GetValue<bool>("ClientValidationEnabled", true))
                    {
                        // If client validation is disabled, clear the providers
                        options.ModelValidatorProviders.Clear();
                    }
                    // Otherwise, use the default validation behavior (providers are added automatically)
                });

            // Add configuration settings from Web.config appSettings
            builder.Services.Configure<AppSettings>(builder.Configuration);

            // Configure Entity Framework 6
            // Note: EF6 is configured via code rather than through dependency injection
            // The connection string will be accessed via ConfigurationManager

            // Configure logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Add NLog if it was used in the original application
            // builder.Logging.AddNLog();

            var app = builder.Build();

            // Configure the HTTP request pipeline (formerly Configure method)
            if (app.Environment.IsDevelopment() ||
                app.Configuration.GetValue<string>("Environment") == "Development")
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "areas",
                    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
                );

                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });

            // Global error handling
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (Exception ex)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An unhandled exception occurred");
                    throw;
                }
            });

            app.Run();
        }
    }

    public class ConfigurationManager
    {
        public static IConfiguration Configuration { get; set; }
    }

    public class AppSettings
    {
        // Web.config appSettings properties
        public string Environment { get; set; } = "Development";
        public string AuthenticationService { get; set; } = "local";
        public string DatabaseService { get; set; } = "local";
        public string FileService { get; set; } = "local";
        public string ImageValidationService { get; set; } = "local";
        public string LoggingService { get; set; } = "local";
        public bool ClientValidationEnabled { get; set; } = true;
    }
}