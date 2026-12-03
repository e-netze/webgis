using E.Standard.Cms.Configuration;
using E.Standard.Security.Cryptography.Abstractions;
using E.Standard.Security.Cryptography.Services;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Cms.Controllers;

public class InstanceController : Controller
{
    private readonly CryptoServiceOptions _cryptoServiceOptions;
    private readonly IRotatingKeyRing _keyRing;

    public InstanceController(IOptionsMonitor<CryptoServiceOptions> cryptoServiceOptions, IRotatingKeyRing keyRing)
    {
        _cryptoServiceOptions = cryptoServiceOptions.CurrentValue;
        _keyRing = keyRing;
    }

    public IActionResult Info()
    {
        return Json(new
        {
            version = CmsGlobals.Version.ToString(),
            rk_hash = _keyRing.Current.Fingerprint
            //cc_hash = _cryptoServiceOptions.GenerateHashCode()
        });
    }
}
