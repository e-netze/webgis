using Microsoft.Extensions.Primitives;

namespace E.Standard.WebApp.Options;

public class SecurityOptions
{
    public bool DisableAntiforgery { get; set; } = false;

    public string EndpointAuthorizationUrlPassword { get; set; } = "";
    public string EndpointAuthorizationBasicUsername { get; set; } = "";
    public string EndpointAuthorizationBasicPassword { get; set; } = "";
    public string EndpointAuthorizationBearerUsername { get; set; } = "";

    /// <summary>
    /// Allows wildcards (*) in user and role names of ACLs (e.g. "nt-group::dep-*").
    /// Applied to the static E.Standard.WebGIS.Core.UserManagement.AllowWildcards at startup.
    /// </summary>
    public bool UserManagementAllowWildcards { get; set; } = false;
}
