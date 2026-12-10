using System.Threading.Tasks;

using E.Standard.Custom.Core.Models;

using Microsoft.AspNetCore.Http;

namespace E.Standard.Custom.Core.Abstractions;

public interface ICustomPortalAuthenticationMiddlewareService
{
    bool ForceInvoke(HttpContext httpContext);

    Task<CustomAuthenticationUser> InvokeFromMiddleware(HttpContext httpContext);

    /// <summary>
    /// True, if the returned user (CustomAuthenticationUser.SetCookie) should be stored in the portal auth cookie.
    /// If no registered service/method needs the cookie, the portal ignores/does not set it.
    /// </summary>
    bool PortalAuthCookieRequired => false;
}
