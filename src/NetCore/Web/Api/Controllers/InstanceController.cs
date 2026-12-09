using System.Collections.Generic;
using System.Threading.Tasks;

using Api.Core.AppCode.Mvc;
using Api.Core.AppCode.Services;

using E.Standard.Api.App.Services;
using E.Standard.Api.App.Services.Cache;
using E.Standard.Custom.Core.Abstractions;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.Security.Cryptography.Services;
using E.Standard.Web.Abstractions;
using E.Standard.WebApp.Options;
using E.Standard.WebGIS.Core;
using E.Standard.WebGIS.Core.Models;
using E.Standard.WebMapping.Core.Abstraction;
using E.Standard.WebMapping.Core.Logging.Abstraction;
using E.Standard.WebMapping.Core.Logging;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Api.Core.Controllers;

public class InstanceController : ApiBaseController
{
    private readonly ILogger<InstanceController> _logger;
    private readonly CacheService _cache;
    private readonly ApiConfigurationService _apiConfig;
    private readonly ApiGlobalsService _apiGlobals;
    private readonly IEnumerable<IExpectableUserRoleNamesProvider> _expectableUserRolesNamesProviders;
    private readonly CryptoServiceOptions _cryptoServiceOptions;
    private readonly ApiJavaScriptService _apiJs;
    private readonly IGeoServicePerformanceLogger _geoServicePerformanceLogger;
    private readonly IUsagePerformanceLogger _usagePerformanceLogger;
    private readonly IRequestContext _requestContext;
    private readonly IRotatingKeyRing _keyRing;
    private readonly JwtAccessTokenService _tokenService;
    private readonly SecurityOptions _securityOptions;

    public InstanceController(ILogger<InstanceController> logger,
                              UrlHelperService urlHelper,
                              CacheService cache,
                              ApiConfigurationService apiConfig,
                              ApiGlobalsService apiGlobals,
                              IHttpService http,
                              ApiJavaScriptService apiJs,
                              IEnumerable<IExpectableUserRoleNamesProvider> expectableUserRolesNamesProviders,
                              IOptionsMonitor<CryptoServiceOptions> cryptoServiceOptions,
                              IGeoServicePerformanceLogger geoServicePerformanceLogger,
                              IUsagePerformanceLogger usagePerformanceLogger,
                              IRequestContext requestContext,
                              IRotatingKeyRing keyRing,
                              JwtAccessTokenService tokenService,
                              IOptions<SecurityOptions> securityOptions,
                              IEnumerable<ICustomApiService> customServices = null)
        : base(logger, urlHelper, http, customServices)
    {
        _keyRing = keyRing;
        _tokenService = tokenService;
        _securityOptions = securityOptions.Value;
        _logger = logger;
        _cache = cache;
        _apiConfig = apiConfig;
        _apiGlobals = apiGlobals;
        _apiJs = apiJs;
        _expectableUserRolesNamesProviders = expectableUserRolesNamesProviders;
        _cryptoServiceOptions = cryptoServiceOptions.CurrentValue;
        _geoServicePerformanceLogger = geoServicePerformanceLogger;
        _usagePerformanceLogger = usagePerformanceLogger;
        _requestContext = requestContext;
    }

    public IActionResult Index()
    {
        return ViewResult();
    }

    async public Task<IActionResult> Info(string token = "")
    {
        if (_cache.CacheInfo.CmsCount == 0)
        {
            _cache.Init(_expectableUserRolesNamesProviders);
        }

        var apiInfo = new ApiInfoDTO()
        {
            JsVersion = _apiJs.GetJsVersion(),
            Cache = _cache.CacheInfo,
            CryptoCompatibilityHash = _cryptoServiceOptions.GenerateHashCode(),
            RotationKeysHash = _keyRing.Current.Fingerprint
        };

        // Hashes are derived from the configured secrets => only for authorized callers (e.g. the portal)
        if (!IsAuthorizedToken(token))
        {
            apiInfo.HideHashes();
        }

        if (Request.Query["f"] == "json" || Request.Query["f"] == "pjson")
        {
            return await JsonObject(apiInfo);
        }

        return ViewResult(apiInfo);
    }

    private bool IsAuthorizedToken(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        try
        {
            return _securityOptions.EndpointAuthorizationBearerUsername.Equals(_tokenService.ValidateToken(token)?.Identity?.Name);
        }
        catch
        {
            return false;
        }
    }

    public IActionResult Logging()
    {
        if (Request.Query["flush"] == "true")
        {
            _requestContext.GetRequiredService<GeoServicePerformanceLogService>().Flush();
            _requestContext.GetRequiredService<IOgcPerformanceLogger>().Flush();
            _requestContext.GetRequiredService<IUsagePerformanceLogger>().Flush();
            _requestContext.GetRequiredService<IDatalinqPerformanceLogger>().Flush();
        }


        return Json(new
        {
            performed_flush = Request.Query["flush"],
        });
    }

    public IActionResult SecInfo()
    {
        return Json(new ApiSecurityInfo()
        {
            InstanceRoles = _apiConfig.InstanceRoles
        });
    }
}
