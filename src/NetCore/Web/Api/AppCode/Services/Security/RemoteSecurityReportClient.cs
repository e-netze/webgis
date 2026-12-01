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
/// Reads the security report of another instance (the own webgis-portal, further APIs/portals from
/// security:report-instances) via <c>{url}/securityreport/data</c>.
/// The request is authorized with a short-living bearer token, the response is encrypted
/// (<see cref="CryptoPurposes.SecurityReport"/>). Both only work if the instances share the same crypto keys.
/// </summary>
public class RemoteSecurityReportClient
{
    private const int TimeoutSeconds = 10;

    private readonly UrlHelperService _urlHelper;
    private readonly IHttpService _http;
    private readonly ICryptoService _crypto;
    private readonly JwtAccessTokenService _tokenService;
    private readonly SecurityOptions _securityOptions;
    private readonly ILogger<RemoteSecurityReportClient> _logger;

    public RemoteSecurityReportClient(UrlHelperService urlHelper,
                                      IHttpService http,
                                      ICryptoService crypto,
                                      JwtAccessTokenService tokenService,
                                      IOptions<SecurityOptions> securityOptions,
                                      ILogger<RemoteSecurityReportClient> logger)
    {
        _urlHelper = urlHelper;
        _http = http;
        _crypto = crypto;
        _tokenService = tokenService;
        _securityOptions = securityOptions.Value;
        _logger = logger;
    }

    /// <summary>Report of the own portal (portal-internal-url / portal-url).</summary>
    public Task<SecurityReportInstance> GetPortalReportAsync()
    {
        var portalUrl = _urlHelper.PortalInternalUrl()?.Trim().TrimEnd('/');
        if (String.IsNullOrEmpty(portalUrl))
        {
            return Task.FromResult(new SecurityReportInstance
            {
                Title = "WebGIS Portal",
                ConfigFile = "portal.config",
                Error = "Es ist keine Portal-URL konfiguriert (portal-url bzw. portal-internal-url in der api.config)."
            });
        }

        return GetReportAsync(new SecurityReportRemoteInstance(null, portalUrl));
    }

    public async Task<SecurityReportInstance> GetReportAsync(SecurityReportRemoteInstance instance)
    {
        var url = instance.Url;

        SecurityReportInstance Failed(string error) => new()
        {
            Title = instance.Name ?? url,
            Source = url,
            Error = error
        };

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return Failed($"Ungültige URL: {url}");
        }

        string response;
        try
        {
            var token = _tokenService.GenerateToken(_securityOptions.EndpointAuthorizationBearerUsername, 1);
            response = await _http.GetStringAsync($"{url}/securityreport/data?token={Uri.EscapeDataString(token)}",
                                                  timeOutSeconds: TimeoutSeconds);
        }
        catch (HttpServiceException ex)
        {
            _logger.LogWarning("Security report: reading the report from {url} failed: {status}", url, ex.StatusCode);
            return Failed(ex.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    => $"Die Instanz ({url}) hat die Anfrage abgelehnt (HTTP {(int)ex.StatusCode}). Vermutlich verwenden die Instanzen unterschiedliche Crypto-Keys (key.config / shared-crypto-keys-path).",
                HttpStatusCode.NotFound
                    => $"Die Instanz ({url}) kennt den Endpoint securityreport/data nicht (HTTP 404). Ist die Instanz auf einer aktuellen Version?",
                _ => $"Die Instanz ({url}) antwortet mit HTTP {(int)ex.StatusCode} ({ex.StatusCode})."
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Security report: instance {url} not reachable", url);
            return Failed($"Die Instanz ({url}) ist nicht erreichbar: {ex.Message}");
        }

        if (!_crypto.TryDecryptAuthenticated(response?.Trim() ?? "", CryptoPurposes.SecurityReport, out var json))
        {
            return Failed($"Die Antwort der Instanz ({url}) konnte nicht entschlüsselt werden. Die Instanzen müssen dieselben Crypto-Keys verwenden (key.config / shared-crypto-keys-path).");
        }

        SecurityReportData? data;
        try
        {
            data = SecurityReportData.FromJson(json);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Security report: invalid report from {url}", url);
            data = null;
        }

        if (data == null)
        {
            return Failed($"Die Antwort der Instanz ({url}) hat ein unbekanntes Format. Ist die Instanz auf derselben Version?");
        }

        var (title, configFile) = data.InstanceType switch
        {
            "api" => ("WebGIS API", "api.config"),
            "portal" => ("WebGIS Portal", "portal.config"),
            _ => ($"WebGIS {data.InstanceType}", "")
        };
        var name = instance.Name ?? (String.IsNullOrWhiteSpace(data.InstanceName) ? null : data.InstanceName);

        return new SecurityReportInstance
        {
            Title = name == null ? title : $"{title} ({name})",
            ConfigFile = configFile,
            Source = url,
            Version = data.Version,
            Rows = data.Rows,
            Groups = SecurityReportEvaluator.BuildGroups(data.Rows),
            LoginEnabled = data.LoginEnabled,
            Profile = data.Profile
        };
    }
}
