namespace E.Standard.Api.App.Configuration;

public class ApiConfigKeys
{
    static public string ToKey(string key) => $"{ConfigurationSectionName}:{key}";

    public const string ConfigurationSectionName = "Api";

    public const string SharedCryptoKeysPath = ConfigurationSectionName + ":shared-crypto-keys-path";
    public const string AppRoles = ConfigurationSectionName + ":app-roles";

    public const string ApiUrl = ConfigurationSectionName + ":api-url";
    public const string PortalUrl = ConfigurationSectionName + ":portal-url";
    public const string PortalInternalUrl = ConfigurationSectionName + ":portal-internal-url";

    public const string OutputUrl = ConfigurationSectionName + ":outputUrl";
    public const string OutputPath = ConfigurationSectionName + ":outputPath";

    public const string TempFolderPath = ConfigurationSectionName + ":tempFolderPath";

    public const string LogPath = ConfigurationSectionName + ":Log_Path";
    public const string LogPerformanceColumns = ConfigurationSectionName + ":Log_Performance_Columns";
    public const string LogUsageColumns = ConfigurationSectionName + ":Log_Performance_Columns";
    public const string Trace = ConfigurationSectionName + ":trace";

    public const string SecurityDisableAntiForgery = ConfigurationSectionName + ":security:disable-anti-forgery";
    public const string SecuritySecureEndpointUrlPassword = ConfigurationSectionName + ":security:secure-endpoint-url-password";
    public const string SecuritySecureEndpointBasicAuthUsername = ConfigurationSectionName + ":security:secure-endpoint-basicauth-username";
    public const string SecuritySecureEndpointBasicAuthPassword = ConfigurationSectionName + ":security:secure-endpoint-basicauth-password";
    public const string SecurityCookieSecure = ConfigurationSectionName + ":security:cookie-secure";
    public const string SecuritySessionMaxLifetimeMinutes = ConfigurationSectionName + ":security:session-max-lifetime-minutes";
    public const string SecuritySessionIdleTimeoutMinutes = ConfigurationSectionName + ":security:session-idle-timeout-minutes";
    public const string SecurityPasswordMinLength = ConfigurationSectionName + ":security:password-min-length";
    public const string SecurityPasswordRequiredCharacterClasses = ConfigurationSectionName + ":security:password-required-character-classes";
    public const string SecurityPasswordBlocklistFile = ConfigurationSectionName + ":security:password-blocklist-file";
    public const string SecurityLoginCaptchaAfterFailedAttempts = ConfigurationSectionName + ":security:login-captcha-after-failed-attempts";
    public const string SecurityLoginLockoutAfterFailedAttempts = ConfigurationSectionName + ":security:login-lockout-after-failed-attempts";
    public const string SecurityLoginLockoutMinutes = ConfigurationSectionName + ":security:login-lockout-minutes";
    public const string SecurityLoginFailedAttemptsResetMinutes = ConfigurationSectionName + ":security:login-failed-attempts-reset-minutes";
    public const string SecurityLoginIpMaxFailedAttempts = ConfigurationSectionName + ":security:login-ip-max-failed-attempts";
    public const string SecurityLoginIpWindowMinutes = ConfigurationSectionName + ":security:login-ip-window-minutes";
    public const string SecurityLoginThrottleRedisConnectionString = ConfigurationSectionName + ":security:login-throttle-redis-connectionstring";
    public const string SecurityCaptchaLifetimeMinutes = ConfigurationSectionName + ":security:captcha-lifetime-minutes";
    public const string SecurityPasswordVerificationCacheSeconds = ConfigurationSectionName + ":security:password-verification-cache-seconds";
    public const string SecurityMfaRequired = ConfigurationSectionName + ":security:mfa-required";
    public const string SecurityMfaIssuer = ConfigurationSectionName + ":security:mfa-issuer";
    public const string SecurityHmacKeyLifetimeMinutes = ConfigurationSectionName + ":security:hmac-key-lifetime-minutes";
    public const string SecurityHmacMinVersion = ConfigurationSectionName + ":security:hmac-min-version";
    public const string SecurityHmacMaxClockSkewSeconds = ConfigurationSectionName + ":security:hmac-max-clock-skew-seconds";

    public const string UseXForwardedHeadersMiddleware = ConfigurationSectionName + ":middleware:use-x-forwarded-headers";
    public const string UseXForwardedHeadersLoggingMiddleware = ConfigurationSectionName + ":middleware:use-x-forwarded-headers-logging";
    public const string XForwardedHeadersKnownProxies = ConfigurationSectionName + ":middleware:x-forwarded-known-proxies";
    public const string XForwardedHeadersKnownNetworks = ConfigurationSectionName + ":middleware:x-forwarded-known-networks";

    public const string StorageRootPath = ConfigurationSectionName + ":storage-rootpath";
    public const string StorageRootPath2 = ConfigurationSectionName + ":storage-rootpath2";

    public const string P4DefaultValue = ConfigurationSectionName + ":p4_default";
    public const string AllowedGeoCodesInput = ConfigurationSectionName + ":quick-search:allowed-geocodes";

    public const string ServerSideConfigurationPath = ConfigurationSectionName + ":server-side-configuration-path";

    public const string InstanceRoles = ConfigurationSectionName + ":instance-roles";
    public const string AllowBranches = ConfigurationSectionName + ":allow-branches";
    //public const string UseAuthExclusives = ConfigurationSectionName + ":use-auth-exclusives";

    public const string SubscriberDbConnectionString = ConfigurationSectionName + ":subscriber-db-connectionstring";
    public const string AllowSubscriberLogin = ConfigurationSectionName + ":allow-subscriber-login";
    public const string SubscriberLoginAllowedRedirectHosts = ConfigurationSectionName + ":subscriber-login-allowed-redirect-hosts";
    public const string AllowRegisterNewSubscribers = ConfigurationSectionName + ":allow-register-new-subscribers";
    public const string AdminSubscribers = ConfigurationSectionName + ":subscriber-admins";
    public const string SubscriberTools = ConfigurationSectionName + ":subscription-tools";

    /// <summary>Further instances (API/portal) shown in the security report: comma separated <c>[name|]url</c>.</summary>
    public const string SecurityReportInstances = ConfigurationSectionName + ":security:report-instances";

    public const string KeyValueCacheProvider = ConfigurationSectionName + ":cache-provider";
    public const string KeyValueCacheConnectionString = ConfigurationSectionName + ":cache-connectionstring";
    public const string KeyValueAsideCacheProvider = ConfigurationSectionName + ":cache-aside-provider";
    public const string KeyValueAsideCacheConnectionString = ConfigurationSectionName + ":cache-aside-connectionstring";


    public const string Proj4DatabaseConnectionString = ConfigurationSectionName + ":p4database";

    public const string OgcOnlineResource = ConfigurationSectionName + ":ogc-online-resource";
    public const string OgcLoginService = ConfigurationSectionName + ":ogc-login-service";
    public const string OgcLogoutService = ConfigurationSectionName + ":ogc-logout-service";
    public const string OgcDefaultSupportedCrs = ConfigurationSectionName + ":ogc-default-supported-crs";

    public const string GdiSchemeDefault = ConfigurationSectionName + ":cmsgdischema_default";
    public const string GdiScheme = ConfigurationSectionName + ":cmsgdischema";

    public const string DefaultHttpReferer = ConfigurationSectionName + ":default-httpreferer";

    public const string UseConsoleLogging = ConfigurationSectionName + ":console-logging";
    public const string LoggingType = ConfigurationSectionName + ":logging-type";
    public const string LoggingLogPerformance = ConfigurationSectionName + ":logging-log-performance";
    public const string LoggingLogPerformanceAppName = ConfigurationSectionName + ":logging-log-performance-appname";
    public const string LoggingLogExceptions = ConfigurationSectionName + ":logging-log-exceptions";
    public const string LoggingLogExceptionsAppName = ConfigurationSectionName + ":logging-log-exceptions-appname";
    public const string LoggingLogUsage = ConfigurationSectionName + ":logging-log-usage";
    public const string LoggingLogUsageAppName = ConfigurationSectionName + ":logging-log-usage-appname";
    public const string LoggingLogWarnings = ConfigurationSectionName + ":logging-log-warnings";
    public const string LoggingLogWarningAppName = ConfigurationSectionName + ":logging-log-warnings-appname";
    public const string LoggingLogOgcPerformance = ConfigurationSectionName + ":logging-log-ogcperformance";
    public const string LoggingLogOgcPerformanceAppName = ConfigurationSectionName + ":logging-log-warnings-ogcperformance";
    public const string LoggingLogDataLinq = ConfigurationSectionName + ":logging-log-datalinq";
    public const string LoggingLogDataLinqAppName = ConfigurationSectionName + ":logging-log-datalinq-appname";
    public const string LoggingLogInsights = ConfigurationSectionName + ":logging-log-insights";
    public const string LoggingLogInsightsAppName = ConfigurationSectionName + ":logging-log-insights-appname";
    public const string LoggingLogServiceRequests = ConfigurationSectionName + ":logging-log-service-requests";

    // DB-backed logging.type entries ("sqlserver"/"postgres"/"sqlite"/"oracle") - write the
    // webgis_performance/webgis_exceptions tables directly into a relational database instead of
    // (or in addition to) "files"/"microsoft". Tables are created automatically on first use.
    // Named "logging-*-connectionstring" (not just "sqlserver_connectionstring") because other
    // unrelated connection strings for these same DB engines can exist elsewhere in the config -
    // this key is specifically the one used for logging.
    public const string LoggingSqlServerConnectionString = ConfigurationSectionName + ":logging-sqlserver-connectionstring";
    public const string LoggingPostgresConnectionString = ConfigurationSectionName + ":logging-postgres-connectionstring";
    public const string LoggingSqliteConnectionString = ConfigurationSectionName + ":logging-sqlite-connectionstring";
    public const string LoggingOracleConnectionString = ConfigurationSectionName + ":logging-oracle-connectionstring";

    // Controls how (or whether) usernames are written into performance/exception log entries,
    // across every configured logging backend: "none", "plaintext" (default, backward-compatible),
    // "hash" (one-way SHA-256, for customers who want traceability without storing plain-text
    // usernames), "domain", "masked", "domainhash", "partial" or "prefix" (see
    // UsernameLoggingMode/UsernameLogging in E.Standard.WebMapping.Core).
    public const string LoggingUsernameMode = ConfigurationSectionName + ":logging-username-mode";

    public const string ShowWarningsInPrintLayout = ConfigurationSectionName + ":show_warnings_in_print_output";

    public const string DefaultUserLanguage = ConfigurationSectionName + ":default-user-language";

    public const string HttpClientDefaultTimeoutSeconds = ConfigurationSectionName + ":httpclient:default-timeout-seconds";

    public const string GraphicsEninge = ConfigurationSectionName + ":graphics-engine";

    public const string UseDeChunkerMiddleware = ConfigurationSectionName + ":use-dechunker-middleware";
    public const string UseDeChunkerMiddlewareFromSection = ConfigurationSectionName + ":middleware:use-dechunker";

    public const string DefaultMarkerColors = ConfigurationSectionName + ":default-marker-colors";

    public const string DefaultTextDownloadEncoding = ConfigurationSectionName + ":default-text-download-encoding";

    public const string BackgroundTaskClearOuput = ConfigurationSectionName + ":background-task-clear-output";
    public const string BackgroundTaskClearSharedMaps = ConfigurationSectionName + ":background-task-clear-shared-maps";

    public const string SecurityUsermanagementAllowWildcards = ConfigurationSectionName + ":security-usernamangement-allow-wildcards";

    public const string SecuritySetupPassword = ConfigurationSectionName + ":security-setup-pwd";
    public const string SecurityAddCustomServiceHostBlacklist = ConfigurationSectionName + ":security-add-custom-services-host-blacklist";
    public const string SecurityAllowCustomServices = ConfigurationSectionName + ":security:allow-custom-services";
    public const string SecurityCustomServicesAllowHosts = ConfigurationSectionName + ":security:custom-services-allow-hosts";
    public const string SecurityCustomServicesMaxRedirects = ConfigurationSectionName + ":security:custom-services-max-redirects";
    public const string SecurityVisFilterValueValidation = ConfigurationSectionName + ":security:visfilter-value-validation";

    public const string SupportedLanguages = ConfigurationSectionName + ":supported-languages";

    public const string QueryResultsSelectionColor = ConfigurationSectionName + ":query-results:selection-color";
    public const string QueryResultsHighlightColor = ConfigurationSectionName + ":query-results:highlight-color";
    public const string QueryResultsBufferColor = ConfigurationSectionName + ":query-results:buffer-color";
    public const string QueryResultsSelectionFillColor = ConfigurationSectionName + ":query-results:selection-fill-color";
    public const string QueryResultsHighlightFillColor = ConfigurationSectionName + ":query-results:highlight-fill-color";
    public const string QueryResultsBufferFillColor = ConfigurationSectionName + ":query-results:buffer-fill-color";
}
