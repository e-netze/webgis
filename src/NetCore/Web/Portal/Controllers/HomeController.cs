using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using E.Standard.Configuration.Services;
using E.Standard.Custom.Core.Abstractions;
using E.Standard.Custom.Core.Exceptions;
using E.Standard.Json;
using E.Standard.OpenIdConnect.Extensions;
using E.Standard.Platform;
using E.Standard.Security.App.Exceptions;
using E.Standard.Security.App.Extensions;
using E.Standard.Security.App.Json;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.CMS.Core.Branches;
using E.Standard.WebGIS.Core;
using E.Standard.WebGIS.Core.Models;
using E.Standard.WebGIS.SubscriberDatabase.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Newtonsoft.Json;

using Portal.Core.AppCode.Configuration;
using Portal.Core.AppCode.Exceptions;
using Portal.Core.AppCode.Extensions;
using Portal.Core.AppCode.Mvc;
using Portal.Core.AppCode.Services;
using Portal.Core.AppCode.Services.Authentication;
using Portal.Core.AppCode.Services.WebgisApi;
using Portal.Core.Models.Portal;

namespace Portal.Controllers;

public class HomeController : PortalBaseController
{
    private readonly ILogger<HomeController> _logger;
    private readonly ConfigurationService _config;
    private readonly WebgisCookieService _cookies;
    private readonly UploadFilesService _uploadFiles;
    private readonly WebgisApiService _api;
    private readonly ApplicationSecurityConfig _appSecurityConfig;
    private readonly UrlHelperService _urlHelper;
    private readonly ProxyService _proxy;
    private readonly SubscriberDatabaseService _subscriberDb;
    private readonly IEnumerable<ICustomPortalSecurityService> _customSecurity;

    public HomeController(ILogger<HomeController> logger,
                          ConfigurationService config,
                          WebgisCookieService webgisCookie,
                          WebgisApiService api,
                          UploadFilesService uploadFile,
                          UrlHelperService urlHelper,
                          ProxyService proxy,
                          ICryptoService crypto,
                          SubscriberDatabaseService subscriberDb,
                          IOptions<ApplicationSecurityConfig> appSecurityConfig,
                          IEnumerable<ICustomPortalSecurityService> customSecurity = null)
        : base(logger, urlHelper, appSecurityConfig, customSecurity, crypto)
    {
        _logger = logger;
        _config = config;
        _cookies = webgisCookie;
        _api = api;
        _uploadFiles = uploadFile;
        _urlHelper = urlHelper;
        _proxy = proxy;
        _subscriberDb = subscriberDb;
        _appSecurityConfig = appSecurityConfig.Value;
        _customSecurity = customSecurity;
    }

    async public Task<IActionResult> Index(string id)
    {
        try
        {
            if (String.IsNullOrWhiteSpace(id))
            {
                return Start();
            }

            var portalUser = CurrentPortalUser();
            if (portalUser == null)
            {
                throw new NotAuthorizedException();
            }

            var portal = await _api.GetApiPortalPageAsync(this.HttpContext, id);

            if (!IsAuthorizedPortalUser(portal, portalUser))
            {
                if (_cookies.HasAuthCookie(this.HttpContext))
                {
                    throw new Exception($"Not allowed {this.User.GetUsername()} - {String.Join(",", this.User.GetRoles())}");
                }

                throw new NotAuthorizedException();
            }

            if (_config.UseFavoriteDetection() && !portalUser.IsAnonymous)
            {
                var favItems = await _subscriberDb
                                            .CreateInstance()
                                            .GetFavItemsAsync(portalUser.Username, String.Empty, "webgis.tools.portal.publish.categorymaps");
            }

            string scopeUrl = String.Empty, manifestUrl = String.Empty;

            if (_config.RegisterServiceWorker())
            {
                scopeUrl = $"{_urlHelper.AppRootUrl(this.Request, this).WithoutEndingSlashes()}/{id}";
                manifestUrl = String.IsNullOrEmpty(_config.ManifestRootUrl()) ?
                    $"{_urlHelper.PortalUrl()}/content/manifests/{id}/manifest.json" :
                    $"{_config.ManifestRootUrl().WithoutEndingSlashes()}/{id}/manifest.json";
            }

            var isMapAuthor = IsAuthorizedPortalMapAuthor(portal, portalUser);
            var isPortalPageOwner = portalUser.Username.Equals(portal.Subscriber, StringComparison.OrdinalIgnoreCase);

            return ViewResult("Cloud", new PortalModel()
            {
                PortalPageId = id,
                PortalPageName = portal.Name,
                PortalPageDescription = portal.Description,
                IsMapAuthor = isMapAuthor,
                IsContentAuthor = UserManagement.IsAllowed(portalUser.Username, portal.ContentAuthors) ||
                                    UserManagement.IsAllowed(portalUser.UserRoles, portal.ContentAuthors),
                IsPortalPageOwner = isPortalPageOwner,
                AllowUserAccessSettings = _config.Get<bool>(PortalConfigKeys.AllowSubscriberAccessPageSettings) &&
                                          portalUser.Username.Equals(portal.Subscriber, StringComparison.OrdinalIgnoreCase),
                BannerId = portal.BannerId,
                BannerVersion = String.IsNullOrEmpty(portal.BannerId)
                    ? null
                    : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(portal.BannerId)))[..12].ToLowerInvariant(),
                Heading = portal.Heading,
                CurrentUsername = portalUser.DisplayName,
                AllowLogout = !String.IsNullOrWhiteSpace(portalUser?.Username) &&
                                (_cookies.HasAuthCookie(HttpContext) ||                                                        // Über (WebGIS) Cookie angemeldet
                                 _appSecurityConfig?.IdentityType == ApplicationSecurityIdentityTypes.OpenIdConnection ||      // Über OpenIdConnect angemeldet
                                 !String.IsNullOrEmpty(Request.Query["credentials"])),                                         // Als Admin/Subsriber angemeldet

                AllowLogin = false,                                                                                            // not support (login => with startpage or redirect)

                ScopeUrl = scopeUrl,
                ManifestUrl = manifestUrl,

                ShowOptimizationFilter = _config.PortalPageShowOptimizationFilter(),

                HtmlMetaTags = portal.HtmlMetaTags,

                ConfigBranches = isMapAuthor || isPortalPageOwner
                    ? (await _api.GetBranches(HttpContext.Request)).WithBranchTokens(Crypto)
                    : Array.Empty<E.Standard.WebGIS.Core.Models.ApiBranchDTO>()
            });
        }
        catch (RedirectException rde)
        {
            return RedirectResult(rde.RedirectUrl);
        }
        catch (NotAuthorizedException)
        {
            if (_appSecurityConfig.UseOpenIdConnect() ||
                _appSecurityConfig.UseAzureAD()
               )
            {
                return RedirectToAction("LoginOidc", "Auth", new { id = id });
            }
            return RedirectToActionResult("Login", "Auth", new { id = id });
        }
        catch (NotLicensedException)
        {
            return NotlicendedExceptionView();
        }
        catch (Exception ex)
        {
            return ExceptionView(ex);
        }
    }

    public IActionResult Start()
    {
        string defaultPageId = _config.DefaultPortalPageId();
        if (!String.IsNullOrWhiteSpace(defaultPageId))
        {
            return RedirectToActionResult("Index", parameters: new { id = defaultPageId });
        }

        return RedirectToActionResult("Login", "Auth");
    }

    async public Task<IActionResult> SortItems(string id, string sortingMethod, string items, string currentCategory = null)
    {
        return JsonViewSuccess(
            await _api.SortPortalItems(this.HttpContext, id, sortingMethod, items, currentCategory)
            );
    }

    // deployed cms branches (api rest/branches) incl. branch tokens; only for map authors and the portal page owner
    async public Task<IActionResult> Branches(string id)
    {
        try
        {
            await AuthorizeBranchUser(id);

            return JsonObject((await _api.GetBranches(HttpContext.Request)).WithBranchTokens(Crypto));
        }
        catch (Exception ex)
        {
            return JsonObject(new { success = false, exception = ex is NotAuthorizedException ? "not authorized" : ex.Message });
        }
    }

    // temporary branch link token for users, that are not allowed to select a branch (hours: 1 or 24)
    async public Task<IActionResult> BranchLink(string id, string branch, int hours = 24)
    {
        try
        {
            await AuthorizeBranchUser(id);

            if (hours != 1 && hours != 24)
            {
                throw new ArgumentException("hours: 1 or 24");
            }

            if (String.IsNullOrEmpty(branch) ||
                !(await _api.GetBranches(HttpContext.Request)).Any(b => !b.IsMain && b.Encoded == branch))
            {
                throw new ArgumentException("Unknown branch");
            }

            var expires = DateTime.UtcNow.AddHours(hours);

            return JsonObject(new
            {
                success = true,
                token = CmsBranchTokens.Create(Crypto, branch, expires),
                expires = expires
            });
        }
        catch (Exception ex)
        {
            return JsonObject(new { success = false, exception = ex is NotAuthorizedException ? "not authorized" : ex.Message });
        }
    }

    private async Task AuthorizeBranchUser(string id)
    {
        var portalUser = CurrentPortalUser();
        if (portalUser == null || portalUser.IsAnonymous)
        {
            throw new NotAuthorizedException();
        }

        var portal = await _api.GetApiPortalPageAsync(this.HttpContext, id);
        if (portal == null ||
            !(IsAuthorizedPortalMapAuthor(portal, portalUser) ||
              portalUser.Username.Equals(portal.Subscriber, StringComparison.OrdinalIgnoreCase)))
        {
            throw new NotAuthorizedException();
        }
    }

    //[ValidateInput(false)]
    [HttpPost]
    async public Task<IActionResult> EditContent(string id, string contentId, string content, string sorting)
    {
        return JsonObject(new
        {
            success = await _api.UpdatePortalPageContentAsync(this.HttpContext, id, contentId, content, sorting)
        });
    }

    //[ValidateInput(false)]
    [HttpPost]
    async public Task<IActionResult> RemoveContent(string id, string contentId)
    {
        return JsonObject(new
        {
            success = await _api.RemovePortalPageContentAsync(this.HttpContext, id, contentId)
        });
    }

    [HttpPost]
    async public Task<IActionResult> SortContent(string id, string sorting)
    {
        return JsonObject(new
        {
            success = await _api.UpdatePortalPageContentSortingAsync(this.HttpContext, id, sorting)
        });
    }

    async public Task<IActionResult> UploadContentImage(string id, IFormCollection form)
    {
        try
        {
            string contentId = form["contentId"];
            if (String.IsNullOrWhiteSpace(contentId))
            {
                throw new Exception("Unknown content id");
            }

            var file = _uploadFiles.GetFiles(this.Request)["content-image"];
            if (file == null)
            {
                throw new UploadImageException("Es wurde keine Datei hochgeladen.");
            }

            byte[] data = file.Data;
            ValidateUploadImageSize(data);

            string storageName = (await _api.UploadPortalPageContentImageAsync(this.HttpContext, id, contentId, data))?.Trim();

            if (String.IsNullOrEmpty(storageName))
            {
                throw new UploadImageException("Das Bild konnte nicht gespeichert werden (keine Berechtigung).");
            }
            if (!UploadImageStorageNameRegex.IsMatch(storageName))
            {
                // e.g. an error message from the api => never write it into the client response
                throw new Exception($"Invalid content image storage name returned from api: {storageName}");
            }

            string url = "./" + id + "/ContentImage/?format=image/png&iid=" + storageName;

            return ViewResult(new PortalUploadContentModel()
            {
                ImageUrl = url
            });
        }
        catch (Exception ex)
        {
            return UploadImageErrorView(ex);
        }
    }

    async public Task<IActionResult> ContentImage(string id, string iid)
    {
        var result = await _api.CallToolMethodBytesAsync(this.HttpContext, "WebGIS.Tools.Portal.Portal", "content-image",
            new Dictionary<string, string>()
            {
                {"id",iid}
            });

        return RawResponse(result.data, result.contentType);
    }

    async public Task<IActionResult> Banner(string id)
    {
        var portalUser = CurrentPortalUser();
        if (portalUser == null)
        {
            return NotFound();
        }

        var portal = await _api.GetApiPortalPageAsync(this.HttpContext, id);
        if (String.IsNullOrEmpty(portal?.BannerId) || !IsAuthorizedPortalUser(portal, portalUser, redirectIfNecessary: false))
        {
            return NotFound();
        }

        var result = await _api.CallToolMethodBytesAsync(this.HttpContext, "WebGIS.Tools.Portal.Portal", "page-banner",
            new Dictionary<string, string>()
            {
                {"id", portal.BannerId}
            });

        if (result.data == null || result.data.Length == 0 || result.contentType?.StartsWith("image/") != true)
        {
            return NotFound();
        }

        return RawResponse(result.data, result.contentType);
    }

    async public Task<IActionResult> SecurityPrefixes(string id)
    {
        var portalUser = CurrentPortalUser();
        if (portalUser == null)
        {
            throw new NotAuthorizedException();
        }

        var portal = await _api.GetApiPortalPageAsync(this.HttpContext, id);
        if (portalUser.Username == portal.Subscriber && _config.Get<bool>(PortalConfigKeys.AllowSubscriberAccessPageSettings, false))
        {
            return JsonObject(_proxy.SecurityPrefixes(id).Select(m => m.name).ToArray());
        }

        return null;
    }

    async public Task<IActionResult> SecurityAutocomplete(string id)
    {
        var portalUser = CurrentPortalUser();
        if (portalUser == null)
        {
            throw new NotAuthorizedException();
        }

        var portal = await _api.GetApiPortalPageAsync(this.HttpContext, id);
        if (portalUser.Username == portal.Subscriber && _config.Get<bool>(PortalConfigKeys.AllowSubscriberAccessPageSettings, false))
        {
            string term = Request.Query["term"];
            string prefix = Request.Query["prefix"];

            return JsonObject(await _proxy.SecurityAutocomplete(this.Request, term, prefix));
        }

        return null;
    }

    public IActionResult NotLicensed()
    {
        return ViewResult();
    }

    // Not implementet any more
    async public Task<IActionResult> CustomLogin(string id)
    {
        try
        {
            var portal = await _api.GetApiPortalPageAsync(this.HttpContext, id);
            if (portal == null)
            {
                throw new Exception($"Unknown portal id {id}");
            }

            throw new NotImplementedException();
        }
        catch (RedirectException rde)
        {
            return RedirectResult(rde.RedirectUrl);
        }
        catch (Exception ex)
        {
            return ExceptionView(ex);
        }
    }

    async public Task<IActionResult> ServiceWorker(string id)
    {
        var serviceWorkserScript = await System.IO.File.ReadAllTextAsync($"{_urlHelper.WWWRootPath()}/webgis-serviceworker.js");

        serviceWorkserScript = serviceWorkserScript.Replace("{{version}}", WebGISVersion.Version.ToString());

        return File(Encoding.UTF8.GetBytes(serviceWorkserScript), "application/javascript");
    }

    #region Rss Feed

    public IActionResult Rss(string id)
    {
        return null; // Not Implemented
    }

    #endregion
}
