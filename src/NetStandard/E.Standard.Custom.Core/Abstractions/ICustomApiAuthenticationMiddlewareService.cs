using System.Threading.Tasks;

using E.Standard.Custom.Core.Models;

using Microsoft.AspNetCore.Http;

namespace E.Standard.Custom.Core.Abstractions;

public interface ICustomApiAuthenticationMiddlewareService
{
    ApiAuthenticationTypes AuthTypes { get; }

    Task<CustomAuthenticationUser> InvokeFromMiddleware(HttpContext httpContext);

    /// <summary>
    /// True, if the returned user should be stored in the api auth cookie.
    /// If subscriber login is not allowed and no registered service needs the cookie, the api ignores/does not set it.
    /// </summary>
    bool ApiAuthCookieRequired => false;
}
