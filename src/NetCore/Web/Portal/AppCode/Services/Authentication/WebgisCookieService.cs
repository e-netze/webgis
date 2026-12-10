using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

using E.Standard.Caching.Services;
using E.Standard.Custom.Core.Abstractions;
using E.Standard.Json;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.WebGIS.Core;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Newtonsoft.Json;

using Portal.Core.AppCode.Configuration;
using Portal.Core.AppCode.Extensions;

namespace Portal.Core.AppCode.Services.Authentication;

/// <summary>
/// The portal auth cookie only references a server-side session (KeyValueCache).
/// User, auth type and roles are stored in the session; logout removes the session.
/// </summary>
public class WebgisCookieService
{
    private const string CookieVersionPrefix = "v3.";
    private const string CookiePurpose = "portal-auth-cookie";
    private const string SessionPurpose = "portal-auth-session";
    private const string SessionCacheKeyPrefix = "portal-auth-session:";
    private const string SessionChunksValuePrefix = "chunks:";

    private readonly IEnumerable<IPortalAuthenticationService> _authenticationServices;
    private readonly UrlHelperService _urlHelper;
    private readonly ICryptoService _crypto;
    private readonly KeyValueCacheService _keyValueCache;
    private readonly PortalSecurityOptions _securityOptions;
    private readonly PortalAuthCookiePolicy _cookiePolicy;
    private readonly ILogger<WebgisCookieService> _logger;

    internal const string AuthCookieName = E.Standard.WebMapping.Core.Web.Const.WebgisPortalCookieName;

    public WebgisCookieService(UrlHelperService urlHelper,
                               IEnumerable<IPortalAuthenticationService> authenticationServices,
                               ICryptoService crypto,
                               KeyValueCacheService keyValueCache,
                               IOptions<PortalSecurityOptions> securityOptions,
                               PortalAuthCookiePolicy cookiePolicy,
                               ILogger<WebgisCookieService> logger)
    {
        _authenticationServices = authenticationServices;
        _urlHelper = urlHelper;
        _crypto = crypto;
        _keyValueCache = keyValueCache;
        _securityOptions = securityOptions.Value;
        _cookiePolicy = cookiePolicy;
        _logger = logger;
    }

    async public Task<PortalUser> TryGetCookieUser(HttpContext context, string cookieValue = null)
    {
        if (!_cookiePolicy.IsEnabled)
        {
            // no cookie-based authentication method => cookies are ignored
            if (HasRequestAuthCookie(context))
            {
                context.Response.Cookies.Delete(AuthCookieName);
            }
            return null;
        }

        try
        {
            var data = GetSessionData(context, cookieValue);
            if (data == null)
            {
                if ((cookieValue ?? context.Request.Cookies[AuthCookieName]) != null)
                {
                    context.Response.Cookies.Delete(AuthCookieName);  // cookie not valid (anymore)
                }
            }
            else
            {
                switch ((UserType)data.AuthType)
                {
                    case UserType.ApiSubscriber:
                        return new PortalUser(data.Value, displayName: data.Displayname, userRoles: data.Roles, roleParameters: null);
                    case UserType.CloudPortalLogin:
                        return new PortalUser(data.Value, displayName: data.Displayname, userRoles: data.Roles, roleParameters: null);
                    default:
                        var authenticationService = _authenticationServices
                                                        .Where(a => a.UserType == ((UserType)data.AuthType))
                                                        .FirstOrDefault();

                        if (authenticationService != null)
                        {
                            var authenticationServiceUser = await authenticationService.TryAuthenticationServiceUser(context, data.Value, true);
                            return authenticationServiceUser?.ToPortalUser();
                        }
                        return null;
                }
            }
        }
        catch (System.Security.Cryptography.CryptographicException)  // cookie not valid anymore
        {
            context.Response.Cookies.Delete(AuthCookieName);
        }
        catch (E.Standard.Security.Cryptography.Exceptions.CryptographyException)  // cookie not valid anymore
        {
            context.Response.Cookies.Delete(AuthCookieName);
        }
        catch (System.Runtime.InteropServices.COMException)   // (windows) LDAP: can't query roles, may not a windows user name
        {
            context.Response.Cookies.Delete(AuthCookieName);
        }
        catch (Exception ex)   // e.g. KeyValueCache not reachable => not logged in (fail closed), keep the cookie
        {
            _logger.LogWarning(ex, "Portal auth session could not be validated");
        }

        return null;
    }

    public void SetAuthCookie(
        HttpContext context,
        bool persistentCookie,
        string userName,
        UserType authType,
        string displayName = null,
        string[] userRoles = null,
        DateTimeOffset? expires = null,
        [CallerFilePath] string callerFilePath = "",
        [CallerMemberName] string callerMemberName = "")
    {
        if (!_cookiePolicy.IsEnabled)
        {
            if (_cookiePolicy.ShouldWarnSetCookie())
            {
                _logger.LogWarning("Portal auth cookie is disabled (no cookie-based authentication method configured), but {Caller}.{Member} tried to set it. The cookie is not set. If a custom plugin relies on the portal auth cookie, it has to set PortalAuthCookieRequired => true.",
                    Path.GetFileNameWithoutExtension(callerFilePath), callerMemberName);
            }
            return;
        }

        // a new session id for every login (session fixation); the previous session of this browser is removed
        TryRemoveSession(context.Request.Cookies[AuthCookieName]);

        var data = new SessionData()
        {
            SessionId = CreateSessionId(),
            Value = userName,
            AuthType = (int)authType,
            Displayname = displayName,
            Roles = userRoles
        };

        if (expires != null)
        {
            data.Expires = expires.Value.UtcTicks;
        }

        StoreSession(data);

        var ticket = new CookieTicket()
        {
            SessionId = data.SessionId,
            Generation = _securityOptions.AuthCookieGeneration ?? String.Empty,
            Expires = data.Expires
        };

        string cookieValue = CookieVersionPrefix + _crypto.EncryptAuthenticated(JSerializer.Serialize(ticket), CookiePurpose);

        var options = new CookieOptions()
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Secure = _securityOptions.CookieSecure switch
            {
                PortalCookieSecureMode.Always => true,
                PortalCookieSecureMode.Never => false,
                _ => context.Request.IsHttps
            }
        };

        if (expires != null)
        {
            options.Expires = expires;
        }

        context.Response.Cookies.Append(AuthCookieName, cookieValue, options);
        context.Response.Headers.Append("P3P", "CP='IDC DSP COR ADM DEVi TAIi PSA PSD IVAi IVDi CONi HIS OUR IND CNT'");
    }

    public bool HasAuthCookie(HttpContext context)
    {
        return _cookiePolicy.IsEnabled && HasRequestAuthCookie(context);
    }

    private static bool HasRequestAuthCookie(HttpContext context)
        => context.Request.Cookies[AuthCookieName] != null;

    public void SignOut(HttpContext context)
    {
        try
        {
            TryRemoveSession(context.Request.Cookies[AuthCookieName]);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Portal auth session could not be removed on logout");
        }

        context.Response.Cookies.Delete(AuthCookieName);
    }

    //public string GetAuthCookieUsername(HttpContext context)
    //{
    //    var data = GetCookieData(context);

    //    return data?.Value ?? String.Empty;
    //}

    private static readonly Dictionary<string, string> _setAuthCookeiFor = new Dictionary<string, string>()
    {
        { "app","PortalApp" },
        { "auth", "Login" },
        { "home", "Index" },
        //{ "home", "SecurityPrefixes" },
        //{ "home", "SecurityAutocomplete" },
        { "map", "Index" }
    };

    public bool SetAuthCookieFor(string controllerName, string actionName)
    {
        return
            _setAuthCookeiFor.ContainsKey(controllerName.ToLower()) &&
            _setAuthCookeiFor[controllerName.ToLower()].Equals(actionName, StringComparison.InvariantCultureIgnoreCase);
    }

    public bool SetAuthCookieFor(HttpContext context)
    {
        var endPointInfo = _urlHelper.GetEndpointInfo(context);

        return SetAuthCookieFor(endPointInfo.controllerName, endPointInfo.actionName);
    }

    #region Helpers

    private SessionData GetSessionData(HttpContext context, string cookieValue = null)
    {
        var ticket = ReadTicket(cookieValue ?? context.Request.Cookies[AuthCookieName]);
        if (ticket == null)
        {
            return null;
        }

        if (ticket.IsExpired || ticket.Generation != (_securityOptions.AuthCookieGeneration ?? String.Empty))
        {
            RemoveSession(ticket.SessionId);
            return null;
        }

        var data = LoadSession(ticket.SessionId);
        if (data != null && data.IsExpired)
        {
            // fs/db caches do not (reliably) remove expired entries
            RemoveSession(ticket.SessionId);
            return null;
        }

        return data;
    }

    // v2. and legacy (AES-CBC) cookies are not accepted: there is no server-side session for them
    private CookieTicket ReadTicket(string cookieValue)
    {
        if (cookieValue == null
            || !cookieValue.StartsWith(CookieVersionPrefix, StringComparison.Ordinal)
            || !_crypto.TryDecryptAuthenticated(cookieValue.Substring(CookieVersionPrefix.Length), CookiePurpose, out var ticketString))
        {
            return null;
        }

        var ticket = JSerializer.Deserialize<CookieTicket>(ticketString);

        return String.IsNullOrEmpty(ticket?.SessionId) ? null : ticket;
    }

    private void TryRemoveSession(string cookieValue)
    {
        try
        {
            var ticket = ReadTicket(cookieValue);
            if (ticket != null)
            {
                RemoveSession(ticket.SessionId);
            }
        }
        catch (E.Standard.Security.Cryptography.Exceptions.CryptographyException) { }
    }

    private static string CreateSessionId()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    private static string SessionCacheKey(string sessionId) => SessionCacheKeyPrefix + sessionId;

    private void StoreSession(SessionData data)
    {
        string key = SessionCacheKey(data.SessionId);
        string payload = _crypto.EncryptAuthenticated(JSerializer.Serialize(data), SessionPurpose);
        double expireSeconds = Math.Max(1, (new DateTime(data.Expires, DateTimeKind.Utc) - DateTime.UtcNow).TotalSeconds);
        int maxChunkSize = _keyValueCache.MaxChunkSize;

        if (payload.Length <= maxChunkSize)
        {
            _keyValueCache.Set(key, payload, expireSeconds);
            return;
        }

        // eg. DbCache: values are limited => split into chunks
        var chunks = Enumerable.Range(0, (payload.Length + maxChunkSize - 1) / maxChunkSize)
                               .Select(i => payload.Substring(i * maxChunkSize, Math.Min(maxChunkSize, payload.Length - i * maxChunkSize)))
                               .ToArray();

        _keyValueCache.Set(chunks.Select((_, i) => $"{key}:{i}").ToArray(), chunks, expireSeconds);
        _keyValueCache.Set(key, $"{SessionChunksValuePrefix}{chunks.Length}", expireSeconds);
    }

    private SessionData LoadSession(string sessionId)
    {
        string key = SessionCacheKey(sessionId);
        string value = _keyValueCache.Get(key);

        if (String.IsNullOrEmpty(value))
        {
            return null;
        }

        if (value.StartsWith(SessionChunksValuePrefix, StringComparison.Ordinal))
        {
            if (!int.TryParse(value.Substring(SessionChunksValuePrefix.Length), out int chunkCount))
            {
                return null;
            }

            var payload = new StringBuilder();
            for (int i = 0; i < chunkCount; i++)
            {
                string chunk = _keyValueCache.Get($"{key}:{i}");
                if (String.IsNullOrEmpty(chunk))
                {
                    return null;
                }
                payload.Append(chunk);
            }
            value = payload.ToString();
        }

        if (!_crypto.TryDecryptAuthenticated(value, SessionPurpose, out var dataString))
        {
            return null;
        }

        var data = JSerializer.Deserialize<SessionData>(dataString);

        // the session payload is bound to its key: entries can't be swapped
        return data?.SessionId == sessionId ? data : null;
    }

    private void RemoveSession(string sessionId)
    {
        string key = SessionCacheKey(sessionId);
        string value = _keyValueCache.Get(key);

        if (value != null
            && value.StartsWith(SessionChunksValuePrefix, StringComparison.Ordinal)
            && int.TryParse(value.Substring(SessionChunksValuePrefix.Length), out int chunkCount))
        {
            for (int i = 0; i < chunkCount; i++)
            {
                _keyValueCache.Remove($"{key}:{i}");
            }
        }

        _keyValueCache.Remove(key);
    }

    #endregion

    #region Classes

    // content of the (encrypted) cookie: only a reference to the server-side session
    private class CookieTicket
    {
        [JsonProperty(PropertyName = "sid")]
        [System.Text.Json.Serialization.JsonPropertyName("sid")]
        public string SessionId { get; set; }

        [JsonProperty(PropertyName = "gen")]
        [System.Text.Json.Serialization.JsonPropertyName("gen")]
        public string Generation { get; set; }

        [JsonProperty(PropertyName = "expires")]
        [System.Text.Json.Serialization.JsonPropertyName("expires")]
        public long Expires { get; set; }

        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsExpired
        {
            get { return DateTime.UtcNow > new DateTime(Expires, DateTimeKind.Utc); }
        }
    }

    private class SessionData
    {
        public SessionData()
        {
            this.Created = DateTime.UtcNow.Ticks;
            this.Expires = DateTime.UtcNow.AddDays(1).Ticks;
        }

        [JsonProperty(PropertyName = "sid")]
        [System.Text.Json.Serialization.JsonPropertyName("sid")]
        public string SessionId { get; set; }

        [JsonProperty(PropertyName = "value")]
        [System.Text.Json.Serialization.JsonPropertyName("value")]
        public string Value { get; set; }

        [JsonProperty(PropertyName = "authtype")]
        [System.Text.Json.Serialization.JsonPropertyName("authtype")]
        public int AuthType { get; set; }

        [JsonProperty(PropertyName = "created")]
        [System.Text.Json.Serialization.JsonPropertyName("created")]
        public long Created { get; set; }

        [JsonProperty(PropertyName = "expires")]
        [System.Text.Json.Serialization.JsonPropertyName("expires")]
        public long Expires { get; set; }

        [JsonProperty(PropertyName = "dn", NullValueHandling = NullValueHandling.Ignore)]
        [System.Text.Json.Serialization.JsonPropertyName("dn")]
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string Displayname { get; set; }

        [JsonProperty(PropertyName = "roles", NullValueHandling = NullValueHandling.Ignore)]
        [System.Text.Json.Serialization.JsonPropertyName("roles")]
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string[] Roles { get; set; }

        [JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsExpired
        {
            get { return DateTime.UtcNow > new DateTime(Expires, DateTimeKind.Utc); }
        }
    }

    #endregion
}