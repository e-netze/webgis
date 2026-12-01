#nullable enable

using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;

using E.Standard.Security.Cryptography;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.Security.Cryptography.Services;
using E.Standard.Web.Abstractions;
using E.Standard.Web.Exceptions;
using E.Standard.WebApp.Options;
using E.Standard.WebApp.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Api.Core.AppCode.Services.Security;

/// <summary>
/// Reads the security report of the webgis-portal (<c>{portal-internal-url}/securityreport/data</c>).
/// The request is authorized with a short-living bearer token, the response is encrypted
/// (<see cref="CryptoPurposes.SecurityReport"/>). Both only work if API and portal share the same crypto keys.
/// </summary>
public class PortalSecurityReportClient
{
    private const int TimeoutSeconds = 10;

    private readonly UrlHelperService _urlHelper;
    private readonly IHttpService _http;
    private readonly ICryptoService _crypto;
    private readonly JwtAccessTokenService _tokenService;
    private readonly SecurityOptions _securityOptions;
    private readonly ILogger<PortalSecurityReportClient> _logger;

    public PortalSecurityReportClient(UrlHelperService urlHelper,
                                      IHttpService http,
                                      ICryptoService crypto,
                                      JwtAccessTokenService tokenService,
                                      IOptions<SecurityOptions> securityOptions,
                                      ILogger<PortalSecurityReportClient> logger)
    {
        _urlHelper = urlHelper;
        _http = http;
        _crypto = crypto;
        _tokenService = tokenService;
        _securityOptions = securityOptions.Value;
        _logger = logger;
    }

    public async Task<SecurityReportInstance> GetReportAsync()
    {
        const string title = "WebGIS Portal";
        const string configFile = "portal.config";

        SecurityReportInstance Failed(string error) => new() { Title = title, ConfigFile = configFile, Error = error };

        var portalUrl = _urlHelper.PortalInternalUrl()?.Trim().TrimEnd('/');
        if (String.IsNullOrEmpty(portalUrl))
        {
            return Failed("Es ist keine Portal-URL konfiguriert (portal-url bzw. portal-internal-url in der api.config).");
        }

        string response;
        try
        {
            var token = _tokenService.GenerateToken(_securityOptions.EndpointAuthorizationBearerUsername, 1);
            response = await _http.GetStringAsync($"{portalUrl}/securityreport/data?token={Uri.EscapeDataString(token)}",
                                                  timeOutSeconds: TimeoutSeconds);
        }
        catch (HttpServiceException ex)
        {
            _logger.LogWarning("Security report: reading the portal report from {url} failed: {status}", portalUrl, ex.StatusCode);
            return Failed(ex.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    => $"Das Portal ({portalUrl}) hat die Anfrage abgelehnt (HTTP {(int)ex.StatusCode}). Vermutlich verwenden API und Portal unterschiedliche Crypto-Keys (key.config / shared-crypto-keys-path).",
                HttpStatusCode.NotFound
                    => $"Das Portal ({portalUrl}) kennt den Endpoint securityreport/data nicht (HTTP 404). Ist das Portal auf derselben Version wie die API?",
                _ => $"Das Portal ({portalUrl}) antwortet mit HTTP {(int)ex.StatusCode} ({ex.StatusCode})."
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Security report: portal {url} not reachable", portalUrl);
            return Failed($"Das Portal ({portalUrl}) ist nicht erreichbar: {ex.Message}");
        }

        if (!_crypto.TryDecryptAuthenticated(response?.Trim() ?? "", CryptoPurposes.SecurityReport, out var json))
        {
            return Failed("Die Antwort des Portals konnte nicht entschlüsselt werden. API und Portal müssen dieselben Crypto-Keys verwenden (key.config / shared-crypto-keys-path).");
        }

        SecurityReportData? data;
        try
        {
            data = SecurityReportData.FromJson(json);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Security report: invalid portal report");
            data = null;
        }

        if (data == null)
        {
            return Failed("Die Antwort des Portals hat ein unbekanntes Format. Ist das Portal auf derselben Version wie die API?");
        }

        return new SecurityReportInstance
        {
            Title = String.IsNullOrWhiteSpace(data.InstanceName) ? title : $"{title} ({data.InstanceName})",
            ConfigFile = configFile,
            Version = data.Version,
            Rows = data.Rows,
            Groups = SecurityReportEvaluator.BuildGroups(data.Rows),
            LoginEnabled = data.LoginEnabled,
            Profile = data.Profile
        };
    }
}
