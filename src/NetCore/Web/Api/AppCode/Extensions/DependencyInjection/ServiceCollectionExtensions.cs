using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Api.Core.AppCode.Extensions.Razor;
using Api.Core.AppCode.Services;
using Api.Core.AppCode.Services.Api;
using Api.Core.AppCode.Services.Api.DataLinqEngines;
using Api.Core.AppCode.Services.Authentication;
using Api.Core.AppCode.Services.Authentication.LoginThrottling;
using Api.Core.AppCode.Services.Authentication.Mfa;
using Api.Core.AppCode.Services.Authentication.PasswordPolicy;
using Api.Core.AppCode.Services.DataLinq;
using Api.Core.AppCode.Services.Endpoints;
using Api.Core.AppCode.Services.Logging;
using Api.Core.AppCode.Services.Logging.Db;
using Api.Core.AppCode.Services.Ogc;
using Api.Core.AppCode.Services.Rest;
using Api.Core.AppCode.Services.Security;
using Api.Core.Models.DataLinq;

using E.DataLinq.Core;
using E.DataLinq.Core.Engines.Abstraction;
using E.DataLinq.Core.Services.Abstraction;
using E.DataLinq.Core.Services.Persistance;
using E.DataLinq.Web;
using E.DataLinq.Web.Extensions.DependencyInjection;
using E.Standard.Api.App.Configuration;
using E.Standard.Api.App.Extensions;
using E.Standard.Api.App.Extensions.DependencyInjection;
using E.Standard.Api.App.Services;
using E.Standard.Api.App.Services.Cache;
using E.Standard.Caching.Extensions.DependencyInjection;
using E.Standard.Configuration.Extensions;
using E.Standard.Custom.Core.Abstractions;
using E.Standard.Custom.Core.Extensions;
using E.Standard.Extensions.Compare;
using E.Standard.GeoCoding.Extensions.DependencyInjection;
using E.Standard.Platform;
using E.Standard.Security.App.Extensions.DependencyInjection;
using E.Standard.Security.Cryptography;
using E.Standard.WebApp.Abstraction;
using E.Standard.WebGIS.Api.Abstractions;
using E.Standard.WebMapping.Core.Extensions.DependencyInjection;
using E.Standard.WebMapping.Core.Logging;
using E.Standard.WebMapping.Core.Logging.Abstraction;
using E.Standard.WebMapping.GeoServices.Extensions.DependencyInjection;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Api.Core.AppCode.Extensions.DependencyInjection;

static public class ServiceCollectionExtensions
{
    public static IServiceCollection IfServiceNotRegistered<TService>(this IServiceCollection services, Action action)
    {
        if (services.Any(s => s.ServiceType == typeof(TService)) == false)
        {
            action();
        }

        return services;
    }

    static public IServiceCollection AddEssentialWebgisApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTransient<IAppEnvironment, AppEnvironment>();
        services.AddSingleton<CacheService>();
        services.AddSingleton<ApiConfigurationService>();
        services.AddSingleton<ApiGlobalsService>();

        services.AddTransient<UrlHelperService>();                    // UrlHelperInstance
        services.AddTransient<IUrlHelperService, UrlHelperService>(); // UrlHelperInstance as IUrlHelperService (used in MapServerInitializerServer)
        services.AddScoped<HttpRequestContextService>();

        services.AddTransient<ApiToolsService>();
        services.AddTransient<PortalMapAuthorAuthorizationService>();
        services.AddTransient<UploadFilesService>();
        services.AddTransient<WebgisPortalService>();
        services.AddTransient<EtagService>();
        services.AddTransient<OgcRequestService>();
        services.AddSingleton<ApiAuthCookiePolicy>();
        services.AddTransient<ApiCookieAuthenticationService>();
        services.AddTransient<HmacAuthenticationService>();
        services.AddTransient<ViewDataHelperService>();
        services.AddTransient<ContentResourceService>();
        //services.AddTransient<WebProxyService>();
        services.AddTransient<ApiLoggingService>();
        services.AddTransient<ApiJavaScriptService>();
        services.AddMapServiceIntitializerService();
        services.AddLookupService();
        services.AddTransient<ICustomApiInteractionService, CustomApiInteractionService>();
        services.AddTransient<IExtendedControllerService, ExtendedControllerService>();
        services.AddTransient<ExportGeoFeaturesService>();

        services.AddTransient<CacheClearService>();

        services.AddScoped<SecureEndpointHandlerService>();

        services.AddRestServiceFactory(configuration);

        // obsolote: https://github.com/aspnet/Announcements/issues/520 ... replaces by IHttpContextAccessor
        //services.AddTransient<IActionContextAccessor, ActionContextAccessor>();
        services.AddHttpContextAccessor();

        services.AddRoutingEndPointReflectionService(options =>
        {
            options.AppRoles = E.Standard.Api.App.AppRoles.None;

            var roles = configuration[ApiConfigKeys.AppRoles];
            if (String.IsNullOrWhiteSpace(roles))
            {
                options.AppRoles = E.Standard.Api.App.AppRoles.All;
            }
            else
            {
                foreach (var role in roles.Split(','))
                {
                    if (Enum.TryParse(typeof(E.Standard.Api.App.AppRoles), role, true, out object appRole))
                    {
                        options.AppRoles |= (E.Standard.Api.App.AppRoles)appRole;
                    }
                }
            }
        });
        services.AddRequestContextService();

        services.AddGeoServiceDependencies();

        services.AddFileSystemTempDataCache(config =>
         {
             config.RootPath = configuration.TempFolderPath();
             config.SubFolder = "webgis-cache";
         });
        services.AddInAppTempDataObjectCache();

        services.AddCancellationTokenService(config =>
        {
            config.TimeoutMillisecnds = configuration.BufferResultsTimeoutSeconds() * 1000;
        });

        services.AddBotDetection();

        services.AddSingleton<SubscriberPasswordVerificationService>();
        services.AddSingleton<TotpService>();
        services.AddSingleton<SubscriberPasswordPolicyService>();
        services.AddSingleton<SubscriberSecurityStampCache>();
        services.AddTransient<SubscriberAccountSecurityService>();
        services.AddHostedService<SubscriberMfaStartupCheckService>();
        services.AddSingleton<SecurityReportService>();
        services.AddTransient<SubscriberSecurityOverviewService>();
        services.AddTransient<RemoteSecurityReportClient>();
        services.AddHostedService<SecurityReportStartupService>();
        services.AddSingleton<SubscriberLoginThrottleService>();
        services.AddSingleton<ILoginThrottleStore>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<SubscriberSecurityOptions>>().Value;
            if (!String.IsNullOrWhiteSpace(options.LoginThrottleRedisConnectionString))
            {
                return new RedisLoginThrottleStore(
                    options.LoginThrottleRedisConnectionString,
                    serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger<RedisLoginThrottleStore>());
            }
            return new InMemoryLoginThrottleStore();
        });


        return services;
    }

    static public IServiceCollection AddRestServiceFactory(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddTransient<RestServiceFactory>()
            .AddTransient<RestHelperService>()
            .AddTransient<RestMappingHelperService>()
            .AddTransient<RestQueryHelperService>()
            .AddTransient<RestEditingHelperService>()
            .AddTransient<RestToolsHelperService>()
            .Configure<RestSearchHelperServiceOptions>((config) =>
            {
                config.DefaultQuerySrefId = configuration.DefaultQuerySrefId();
                config.AllowGeoCodesInput = configuration.QuickSearchAllowGeoCodesInput();
                config.MaxResultItems = configuration.QuickSearchMaxResultItems();
            })
            .AddGeoCoders(configuration.QuickSearchAllowedGeoCodesInput())
            .AddTransient<RestSearchHelperService>()
            .AddTransient<RestPrintHelperService>()
            .AddTransient<RestRequestHmacHelperService>()
            .AddTransient<RestImagingService>()
            .AddTransient<RestSnappingService>()
            // Transient (depends on IHttpContextAccessor
            .AddTransient<BridgeService>();

        return services;
    }

    static public IServiceCollection AddRoutingEndPointReflectionService(this IServiceCollection services,
                                                      Action<RoutingEndPointReflectionServiceOptions> configureOptions)
    {
        services.Configure<RoutingEndPointReflectionServiceOptions>(configureOptions);
        services.AddScoped<IEndPointReflectionProvider, RoutingEndPointReflectionService>();  // Scoped => eine Instanz pro Http Request!!
        return services;
    }

    static public IServiceCollection AddCancellationTokenService(this IServiceCollection services, Action<CancellationTokenServiceOptions> configAction)
    {
        services.Configure<CancellationTokenServiceOptions>(configAction);
        services.AddTransient<CancellationTokenService>();
        return services;
    }

    static public IServiceCollection AddWebGISLogging(this IServiceCollection services, IConfiguration configuration)
    {
        // Comma-separated so multiple backends can run side by side, e.g. "files,microsoft" or
        // "files,sqlserver" - performance/exception entries are then written to every configured
        // backend (see GeoServicePerformanceLogService/ExceptionLogService below).
        var loggingTypes = (configuration[ApiConfigKeys.LoggingType] ?? String.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(type => type.ToLowerInvariant())
            .ToArray();

        bool logPerformance = configuration[ApiConfigKeys.LoggingLogPerformance]?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        bool logExceptions = configuration[ApiConfigKeys.LoggingLogExceptions]?.Equals("false", StringComparison.OrdinalIgnoreCase) != true;
        var usernameMode = UsernameLoggingModeResolver.Resolve(configuration);

        foreach (var loggingType in loggingTypes)
        {
            switch (loggingType)
            {
                case "files":
                    if (logPerformance)
                    {
                        services.AddSingleton<IGeoServicePerformanceLogger, CsvGeoServicePerformanceLogger>();
                        services.AddSingleton<IOgcPerformanceLogger, CsvOgcPerformanceLogger>();
                    }

                    if (configuration[ApiConfigKeys.LoggingLogUsage]?.Equals("true", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        services.AddSingleton<IUsagePerformanceLogger, CsvUsagePerformaceLogger>();
                        services.AddSingleton<IDatalinqPerformanceLogger, CsvDatalinqPerformanceLogger>();
                    }

                    services.AddSingleton<IExceptionLogger, FileExceptionLogger>();
                    services.AddSingleton<IWarningsLogger, FileWarningsLogger>();
                    break;

                case "microsoft":
                    if (logPerformance)
                    {
                        services.AddSingleton<IGeoServicePerformanceLogger, MicrosoftGeoServicePerformanceLogger>();
                    }
                    if (configuration[ApiConfigKeys.LoggingLogUsage]?.Equals("true", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        services.AddSingleton<IUsagePerformanceLogger, MicrosoftUsagePerformanceLogger>();
                    }
                    if (configuration[ApiConfigKeys.LoggingLogOgcPerformance]?.Equals("true", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        services.AddSingleton<IOgcPerformanceLogger, MicrosoftOgcPerformanceLogger>();
                    }
                    if (configuration[ApiConfigKeys.LoggingLogDataLinq]?.Equals("true", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        services.AddSingleton<IDatalinqPerformanceLogger, MicrosoftDatalinqPerformanceLogger>();
                    }

                    if (configuration[ApiConfigKeys.LoggingLogWarnings]?.Equals("false", StringComparison.OrdinalIgnoreCase) != true)
                    {
                        services.AddSingleton<IWarningsLogger, MicrosoftWarningsLogger>();
                    }
                    if (logExceptions)
                    {
                        services.AddSingleton<IExceptionLogger, MicrosoftExceptionLogger>();
                    }
                    break;

                case "sqlserver":
                case "postgres":
                case "sqlite":
                case "oracle":
                    // Tables are created automatically on first use - see DbLoggingSchema.
                    var connectionString = DbLoggingConnectionStrings.ForLoggingType(loggingType, configuration);
                    if (String.IsNullOrEmpty(connectionString))
                    {
                        break;
                    }

                    if (logPerformance)
                    {
                        services.AddSingleton<IGeoServicePerformanceLogger>(_ => new DbGeoServicePerformanceLogger(connectionString, usernameMode));
                    }
                    if (logExceptions)
                    {
                        services.AddSingleton<IExceptionLogger>(_ => new DbExceptionLogger(connectionString, usernameMode));
                    }
                    break;
            }
        }

        if (configuration[ApiConfigKeys.LoggingLogServiceRequests]?.Equals("true", StringComparison.OrdinalIgnoreCase) == true
            && configuration[ApiConfigKeys.Trace] == "true")
        {
            if (loggingTypes.Contains("microsoft"))
            {
                services.AddSingleton<IGeoServiceRequestLogger, MicrosoftGeoServiceRequestLogger>();
            }
            else if (!String.IsNullOrEmpty(configuration[ApiConfigKeys.LogPath]))
            {
                services.AddSingleton<IGeoServiceRequestLogger, SimpleServiceRequestLogger>(
                    _ => new SimpleServiceRequestLogger(configuration[ApiConfigKeys.LogPath], 50));
            }
        }


        services.IfServiceNotRegistered<IGeoServicePerformanceLogger>(() => services.AddSingleton<IGeoServicePerformanceLogger, NullGeoServicePerformanceLogger>());
        services.IfServiceNotRegistered<IOgcPerformanceLogger>(() => services.AddSingleton<IOgcPerformanceLogger, NullGeoServicePerformanceLogger>());
        services.IfServiceNotRegistered<IUsagePerformanceLogger>(() => services.AddSingleton<IUsagePerformanceLogger, NullUsagePerformanceLogger>());
        services.IfServiceNotRegistered<IDatalinqPerformanceLogger>(() => services.AddSingleton<IDatalinqPerformanceLogger, NullUsagePerformanceLogger>());
        services.IfServiceNotRegistered<IWarningsLogger>(() => services.AddSingleton<IWarningsLogger, NullWarningsLogger>());
        services.IfServiceNotRegistered<IExceptionLogger>(() => services.AddSingleton<IExceptionLogger, NullExceptionLogger>());
        services.IfServiceNotRegistered<IGeoServiceRequestLogger>(() => services.AddSingleton<IGeoServiceRequestLogger, NullLogger>());

        // Single entry point for GeoService/host code (GetRequiredService<GeoServicePerformanceLogService>()/
        // <ExceptionLogService>()) that fans out to every backend registered above - see their
        // XML docs. Registered as themselves (not as IGeoServicePerformanceLogger/IExceptionLogger),
        // so their own IEnumerable<...> constructor injection only ever sees the real backends.
        services.AddSingleton<GeoServicePerformanceLogService>();
        services.AddSingleton<ExceptionLogService>();

        return services;
    }



    #region DataLinq

    static public IServiceCollection AddDatalinqServices(this IServiceCollection services,
                                                         IConfiguration configuration,
                                                         IEnumerable<ICustomStartupService> customStartupServices)
    {
        var configService = configuration.ToServiceInstanceWithHostEnvironmentParser();

        services.AddDataLinqHostAuthenticatoinService<DatalinqHostAuthenticationService>();
        services.AddDataLinqServices<FileSystemPersistanceService,
                                     E.DataLinq.Core.Services.Crypto.CryptoService,
                                     UrlHelperService>(
            dataLinqOptions: config =>
            {
                List<string> customCssUrls = new List<string>(new[]
                {
                    $"~/content/styles/default.css?{WebGISVersion.CssVersion}",
                    $"~/content/Site.css?{WebGISVersion.CssVersion}"
                });
                customCssUrls.AddRange(configuration.DataLinqCustomCssUrls(WebGISVersion.CssVersion));

                var customReportJavascriptUrls = new List<string>(new[]
                    {
                    $"src=~/scripts/api/api.min.js?{WebGISVersion.JsVersion};id=webgis-api-script",
                    $"~/scripts/api/api-ui.min.js?{WebGISVersion.JsVersion}",
                    $"~/scripts/api/datalinq-overrides.js?{WebGISVersion.JsVersion}"
                });
                customReportJavascriptUrls.AddRange(configuration.DataLinqCustomJavaScriptUrls(WebGISVersion.JsVersion));

                config.CustomReportCssUrls = customCssUrls.ToArray();
                config.CustomReportJavascriptUrls = customReportJavascriptUrls.ToArray();

                if (Enum.TryParse<E.DataLinq.Core.DataLinqEnvironmentType>(configuration.DataLinqEnvrionment(), true, out var environmentType))
                {
                    config.EnvironmentType = environmentType;
                }
                else
                {
                    config.EnvironmentType = E.DataLinq.Core.DataLinqEnvironmentType.Default;
                }

                config.EngineId = configuration.DataLinqEngineId().ToLowerInvariant() switch
                {
                    "legacy" => RazorEngineIds.LegacyEngine,
                    _ => RazorEngineIds.DataLinqLanguageEngineRazor
                };

                if (config.EngineId == RazorEngineIds.DataLinqLanguageEngineRazor)
                {
                    // add assemblies to use DataLinqHelper Extensions
                    config.AddAssemblyReferene(typeof(IDataLinqHelper).Assembly);
                    config.AddAssemblyReferene(typeof(DataLinqHelperExtensions).Assembly);

                    var tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "datalinq");
                    config.TempPath = tempPath;

                    Console.WriteLine($"Datalinq Cache TempPath: {tempPath}");
                }

                config.AddRazorNamespace("Api.Core.AppCode.Extensions.Razor");
                foreach (var razorNamespace in configuration.DataLinqAddRazorNamesapces())
                {
                    config.AddRazorNamespace(razorNamespace);
                }

                config.AddToRazorWhiteList(configuration.DataLinqRazorWhiteListItems());
                config.AddToRazorBlackList(configuration.DataLinqRazorBlackListItems());

                config.AddSupportedEndPointTypes<WebGISCustomEndPointTypes>();

                var imageRequestWhileList = configuration.GetSection(ApiConfigKeys.ToKey("datalinq:ImageRequestWhiteList")).Get<string[]>() ?? [];
                config.AddToImageRequestWhiteList(imageRequestWhileList);
            },
            persistanceOptions: config =>
            {
                config.ConnectionString = Path.Combine(configService[ApiConfigKeys.StorageRootPath], "webgis.tools.datalinq.endpoints");
                if (Enum.TryParse<EncryptionLevel>(configuration.DataLinqApiEncryptionLevel(), true, out EncryptionLevel encryptionLevel))
                {
                    config.SecureStringEncryptionLevel = encryptionLevel;
                }
                else
                {
                    config.SecureStringEncryptionLevel = EncryptionLevel.DefaultStaticEncryption;
                }
            },
            cryptoOptions: config =>
            {
                if (!customStartupServices.ImplementsCryptographyService(configuration))
                {
                    var cryptoOptions = new E.Standard.Security.Cryptography.Services.CryptoServiceOptions();
                    cryptoOptions.LoadOrCreate(
                                configuration[ApiConfigKeys.SharedCryptoKeysPath].PrependToDefaultConfigPaths().ToArray(),
                                typeof(CustomPasswords),
                                customLegacySalt:
                                    !String.IsNullOrEmpty(configuration[$"{ApiConfigKeys.ConfigurationSectionName}:security:use-legacy-salt"])
                                        ? Convert.FromBase64String(configuration[$"{ApiConfigKeys.ConfigurationSectionName}:security:use-legacy-salt"])
                                        : null,
                                legacyDataLinqDefaultPassword: configuration[$"{ApiConfigKeys.ConfigurationSectionName}:security:use-legacy-datalinq-crypto-key"]);

                    config.DefaultPassword = cryptoOptions.DefaultPasswordDataLinq.OrTake(cryptoOptions.DefaultPassword);
                    config.HashBytesSalt = cryptoOptions.HashBytesSalt;
                    config.Saltsize = cryptoOptions.Saltsize;
                }
                else
                {
                    var cryptoOptions = customStartupServices.GetCryproServiceOptions(configuration);
                    if (cryptoOptions != null)
                    {
                        config.DefaultPassword = cryptoOptions.DefaultPassword;
                        config.HashBytesSalt = cryptoOptions.HashBytesSalt;
                        config.Saltsize = cryptoOptions.Saltsize;
                    }
                }
            });

        services.AddDefaultDatalinqEngines(configuration.GetSection(ApiConfigKeys.ToKey("datalinq:SelectEngines")));
        services.AddDataLinqSelectEngine<ApiEngine>();
        services.AddDataLinqSelectEngine<GeoJsonEngine>();
        services.AddDataLinqSelectEngine<GeoRssEngine>();
        services.AddDataLinqDbFactoryProvider<E.DataLinq.Engine.SqlServer.SqlClientDbFactoryProvider>();
        services.AddDataLinqDbFactoryProvider<E.DataLinq.Engine.MsSqlServer.MsSqlClientDbFactoryProvider>();
        services.AddDataLinqDbFactoryProvider<E.DataLinq.Engine.Postgres.DbFactoryProvider>();
        services.AddDataLinqDbFactoryProvider<E.DataLinq.Engine.SQLite.DbFactoryProvider>();
        services.AddDataLinqDbFactoryProvider<E.DataLinq.Engine.OracleClient.DbFactoryProvider>();

        services.AddSingleton<IDbFactoryProviderConnectionStringModifyService, DataLinqDbFactoryProviderConnectionStringModifyService>();

        services.AddTransient<IEngineFieldParserService, DataLinqLocationFieldParserService>();
        services.AddTransient<ISelectResultProvider, DataLinqGeoJsonSelectResultProvider>();

        services.AddTransient<IExpectableUserRoleNamesProvider, DataLinqExpectableUserRoleNamesProvider>();
        services.AddTransient<E.DataLinq.Web.Services.Abstraction.IDataLinqLogger, DataLinqLogger>();

        services.AddTransient<IDataLinqCustomSelectArgumentsProvider, DataLinqRoleParameterSelectArgumentsProvider>();

        services.AddDataLinqCacheTokenService(E.DataLinq.Web.Html.Abstractions.DataLinqCacheTokenStorageType.File,
            config =>
            {
                config.FilePath = Path.Combine(configService[ApiConfigKeys.StorageRootPath], "webgis.tools.datalinq.cache");
            });

        return services;
    }

    static public IServiceCollection AddDatalinqCodeApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .AddTransient<E.DataLinq.Web.Services.Abstraction.IRoutingEndPointReflectionProvider, DataLinqRoutingEndPointReflectionProvider>()
            .AddDataLinqCodeApiServices<DataLinqCodeIdentityProvider>(config =>
            {
                config.DataLinqCodeClients = configuration.DataLinqCodeApiClients()?.ToArray();
                config.InitializeSandboxOnStartup = configuration.DataLinqInitlaizeSandboxOnStartup();
            });
    }

    #endregion
}
