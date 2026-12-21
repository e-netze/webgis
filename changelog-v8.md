# Change Log - WebGIS V8

All notable changes to WebGIS V8 are documented in this file.
A compact, admin-oriented summary is available in [release-notes-v8.md](release-notes-v8.md).

The format is based on [Keep a Changelog](http://keepachangelog.com/)
and this project adheres to [Semantic Versioning](http://semver.org/).

## Unreleased

### Added
### Fixed

## 8.26.5101

### Added

- DataLinq: Update 8.26.5102

- New `security:usermanagement-allow-wildcards` key in `api.config` and `portal.config` (default `false`): allows `*` at any position of user/role names in ACLs (e.g. `nt-group::gis-*`).
  * Replaces the undocumented `api.config` key `security-usernamangement-allow-wildcards` (removed without fallback).
  * Portal: no longer controlled by `ICustomPortalSecurityService.AllowUsernamesAndRolesWithWildcard` (removed from the interface); value now comes from `SecurityOptions.UserManagementAllowWildcards`.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-security-usermanagement-wildcards)

### Fixed

## 8.26.5002

### Added

- Security: Rotating security keys for short-lived encrypted/signed values (cookies, access tokens
  (JWT), encrypted parameters) via an optional `keys.rotation.config` next to `keys.config`.
  - Keys have the status `accepted` (only decrypt) or `active` (encrypt). Without the file, or with
    only accepted keys, the default key (`keys.config`) still encrypts (no breaking change); with an
    active key the default key is no longer accepted for these purposes.
  - Persistently stored values (`CustomServiceConnection`, `PortalContentImage`,
    `VisFilterSignature`, `DynamicContentSignature`) keep using the default key.
  - Reload without restart: API `/cache/reloadkeys`, Portal `/cache/reloadkeys?reloadApi=true`
    (secure-endpoint credentials required), CMS `/admin/reloadkeys`; propagated to other instances
    via message queue. Key fingerprint `rk_hash` in `/instance/info`, the Portal info page shows
    whether Portal and API keys match. An invalid or corrupt file prevents the application from
    starting with an error message naming `keys.rotation.config`.
  - `webgis.deploy`: new commands `--keys-rotation-create|add|activate|remove|list|copy`
    (`--active`, `--force`, `--target`); the file is copied with every deployment.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/hardening/index.html#hardening-rotation-keys)
  [Docs: step-by-step guide](https://docs.webgiscloud.com/en/webgis/annex/rotating-keys.html#annex-rotating-keys)
  [Architecture](docs/architecture/rotating-security-keys.md)
- Security: HMAC request authentication hardened (code review finding 4.2).
  - Request timestamps (`hmac_ts`) are checked in both directions; timestamps in the future were
    previously accepted without limit. New `api.config` key `security:hmac-max-clock-skew-seconds` (default 60).
  - HMAC signatures are compared in constant time (`CryptographicOperations.FixedTimeEquals`).
  - New `api.config` key `security:hmac-min-version` (default 1 = all versions) rejects older key versions.
  - Key lifetime configurable: `api.config` `security:hmac-key-lifetime-minutes` for API client keys
    (`requesthmac`), `portal.config` `security:hmac-key-lifetime-minutes` for logged-in portal users
    (anonymous users unchanged). Default 0 = cache default (7 days).
  - New options class `HmacSecurityOptions` (API), `PortalSecurityOptions.HmacKeyLifetimeMinutes` (Portal).
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-security-hmac)
  [Docs: portal.config](https://docs.webgiscloud.com/en/webgis/config/portal/index.html#portal-config-hmac-key-lifetime)
- Internal: security helpers collected in `E.Standard.Security.Core` (`UrlExtensions`:
  `IsHttpOrHttps`, `IsHttpUrl`, `IsHttpUrlOrContainsBacks`, `ToSafeHttpOrRelativeUrl`;
  `SqlExtensions`: `EscapeSqlLiteral`, `ToSafeSqlValue`; `SafePath` moved from
  `E.Standard.Platform`, plus `IsValidRelativePathPart`). Replaces private helpers and inline
  http(s) checks; `IsUrl`/`IsUrlOrContainsBacks` removed from `E.Standard.Extensions.Security`.
- Security: Portal auth cookie (`webgis5core-portal-auth2`) only references a server-side session (pentest finding 1.2,
  recheck). **!! Breaking Change !!**
  - Cookie format `v3.` (AES-GCM, purpose `portal-auth-cookie`) contains only session id, generation and expiry. User,
    auth type, roles and expiry are stored encrypted (purpose `portal-auth-session`) in the `KeyValueCacheService`
    (`cache-provider` + optional `cache-aside-*`) under `portal-auth-session:{sid}` (chunked if needed).
  - Logout (`PortalBaseController.SignOut` → `WebgisCookieService.SignOut`) deletes the session, so a copied cookie is
    no longer valid. Every `SetCookie` creates a new session and deletes the previous one. Expiry and generation are
    checked on every request; mismatching/expired sessions are removed. Cache errors = not logged in (fail-closed).
  - New `portal.config` key `security:auth-cookie-generation` (default empty): changing it invalidates all sessions.
  - `security:accept-legacy-auth-cookie` removed (and its security report rule); `v2.` and legacy cookies are
    rejected, users have to log in once again.
  - Startup warning if no `cache-provider` is configured (`DummyCache`, portal login not possible).
  - With several instances and `cache-aside-provider` = `inapp`, a logged-out session can stay valid on other
    instances for up to `cache-aside-connectionstring` seconds; use `redis` as cache aside.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-sessions)
  [Docs: portal.config](https://docs.webgiscloud.com/en/webgis/config/portal/index.html#portal-config-security)
- Security: Portal and API auth cookies are only used if a configured authentication method needs them; otherwise
  incoming cookies are ignored and deleted and none are set. **!! Breaking Change !!**
  - Portal (`PortalAuthCookiePolicy`, checked in `WebgisCookieService`): needed with `windows` in
    `security_allowed_methods`, `allow-subscriber-login=true`, OIDC `extended-roles-from=windows`, or a custom plugin
    with `PortalAuthCookieRequired` (new default interface member on `ICustomPortalSecurityService` - only if its
    method is allowed - and `ICustomPortalAuthenticationMiddlewareService`, default `false`).
  - API (`ApiAuthCookiePolicy`, checked in `ApiCookieAuthenticationService`): needed with `allow-subscriber-login=true`
    or a `ICustomApiAuthenticationMiddlewareService` with `ApiAuthCookieRequired` (default `false`).
  - Decided once at startup and logged (`... auth cookie enabled/disabled`). If disabled, `SetAuthCookie` is a no-op
    and logs a warning once with the caller.
  - `allow-subscriber-login=false` now also blocks Portal `/auth/loginAsAdmin`, API `/rest/login` (GET/POST) and the
    subscriber self-registration (`allow-register-new-subscribers` requires `allow-subscriber-login`).
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-cookies-required)
- Logging: new `logging-username-mode` values `domain`, `masked`, `domainhash`, `partial`, `prefix`
  (`UsernameLoggingMode`/`UsernameLogging.Apply`), for all logging backends.
  - WebGIS prefix (`nt-user::`, `subscriber::`, ...) is always kept; domain = part before `\` (`DOMAIN\user`),
    otherwise after the last `@`, trimmed and lowercased.
  - `domain` → `example.com`, `masked` → `*@example.com`, `domainhash` → `<hash>@example.com` (same hash as `hash`),
    `partial` → `us***@example.com`, `prefix` → `nt-user::`. Without domain/prefix: `domain`/`prefix` log nothing.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-logging)
  [Docs: DB logging](https://docs.webgiscloud.com/en/webgis/annex/logging.html#annex-logging-db)
### Fixed

- Security: Portal app templates (`/{page}/app/...`): reflected XSS fixed.
  - `scale`/`center` are only applied if they are valid numbers.
  - Values of `?parameters=key=value|...` are JavaScript-string encoded; placeholders used outside of a string literal and `javascript:`/`vbscript:`/`data:` values are ignored; `portal-url` can no longer be overridden.
  - Opt-out (unsafe): portal.config `security:encode-app-template-query-parameters=false`.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/portal/index.html)
- `webgis.deploy`: No longer crashes with "invalid handle" (`Console.WindowWidth`) when the output is
  redirected (file, pipe, scheduled task, CI).
- Security: `keys.config` is now loaded only from the first existing location: the shared
  keys path configured in `api.config`, `portal.config` or `cms.config` first, then
  `<app>/_config` (Windows). Previously both were applied (default password/salt from the shared path,
  custom passwords from `_config`), and a new random `keys.config` was created in the shared path if
  only `_config` existed. A warning is logged at startup if a further, differing `keys.config` exists.
  `AppendToDefaultConfigPaths` was renamed to `PrependToDefaultConfigPaths`.
- Security: `SqlInjection.ParsePro` default whitelist regex fixed (`^[0-9\p{L} _.,%/#-]{0,120}$`).
  The unescaped `-` in ` -_` formed the range 0x20-0x5F and unintentionally allowed
  `! $ ( ) + : ; @ [ \ ] ^`. Additionally the sequence `--` is now rejected (blacklist).
  Affects autocomplete lookups (`Lookup_SqlClause`), edit autocomplete (`EditService`) and
  edit domain SQL with placeholders (`EditEnvironment`).
  **!! Breaking Change !!** Input/stored values containing these characters are now rejected
  (autocomplete: per search field allow characters via `SqlInjectionWhiteList`; edit domain lists
  with such stored values fail to load). Direct DB lookups are legacy; placeholders must be quoted.
  [Docs](https://docs.webgiscloud.com/en/webgis/apps/cms/queries/index.html#cms-queries-lookup-security)
  [Docs: edit lookup lists](https://docs.webgiscloud.com/en/webgis/apps/cms/editing/fields_domains_db.html#cms-editing-domains-db-security)
- Security: Path traversal in template/defaults file access: `rest/getjsontemplate?name=` (API),
  Portal `App` templates (`template`), `AppBuilder/TemplateMeta?template=` and `MapBuilder/Defaults`/`SetDefaults` (`id`)
  now reject names containing `..`, path separators or drive specifiers and restrict the resolved path to the
  respective root directory (new helper `E.Standard.Platform.SafePath`). Template names in subdirectories are no longer supported.
  - Security: Reflected XSS in OGC/WMS error responses: exception messages (which may contain request
    values like `service`, `srs`/`crs`) are now HTML-encoded in the `GetFeatureInfo` HTML error
    output and XML-escaped in the WMS `ServiceExceptionReport` (1.1.1/1.3.0). HTML in custom
    `etc/ogc/exceptions/*.txt` templates is now shown as text in `GetFeatureInfo` errors.
- Security: SSRF protection of user-added custom services (`security:allow-custom-services`) could
  be bypassed via redirects, DNS rebinding and image `href`s from the service response.
  - Validated custom service hosts are marked as untrusted; `HttpService` sends requests to them via
    new `untrusted` http clients: no automatic redirects (every hop is validated like the service url,
    new `api.config` key `security:custom-services-max-redirects`, default 5) and connect only to
    public ip addresses (unless listed in `security:custom-services-allow-hosts`). They never get
    client certificates or default (Windows) credentials.
  - Hosts of services configured in the CMS are never marked as untrusted
    (`CacheService.IsConfiguredServiceHost`), so CMS services behave as before even if a custom
    service on the same host is added.
  - AGS `export`/`exportImage` `href`s and WMS capabilities `OnlineResource` urls of untrusted
    services must pass the same check (`IHttpService.IsAllowedFollowUpUrlAsync`); otherwise the
    image is rejected or the service url is used.
  - Downloaded images are always saved under a new unique name; an existing file in the output
    folder with a name derived from the url is no longer reused (and then deleted) by the image merger.
- Query result table / feature info popup: images in hotlinks (CMS hotlink column with image
  expression) were no longer shown since 8.26.4801 (DOM XSS fix, `webgis.buildSafeLink`).
  - `webgis.buildSafeLink` now additionally takes over a single `<img>` inside the link: it is
    rebuilt with only `src` (`http:`/`https:`/relative), `width`/`height` (1-1000px) and fixed
    styles; all other attributes are dropped. Images without explicit size are limited to
    `max-width:100%`/`max-height:200px`.
  [Issue #540](https://github.com/e-netze/webgis-community/issues/540)
- Security: DOM XSS in search results, autocomplete and the result history (code review finding 1.6).
  - Client: `_fulltext`, autocomplete labels and the autocomplete item html (thumbnail/link) are
    sanitized via `webgis.sanitizeHtml` (DOMPurify) in `webgis_search.js`, `webgis.map.ui.js`
    (result history), `webgis.js`, `webgis_queryResults.js` and `geosearch.js`. Intended markup in
    index data (`<b>`, `<br>`, ...) is kept.
  - Server: `RestSearchHelperService` only takes over http(s)/relative thumbnail urls into
    `_fulltext` and html-encodes them in the `src` attribute.
- Portal map viewer: url parameters `showlayers`/`sichtbar` and `hidelayers`/`unsichtbar` with group
  paths (`Group\Layer`) no longer worked since 8.26.4903. `MapParameters` still doubled backslashes for
  the former `parseJSON('...')` in `Map/Index.cshtml`; since the XSS fix (`Html.JsRawJson`) the JSON is
  only unescaped once, so the doubling was removed.
  [Discussion #542](https://github.com/e-netze/webgis-community/discussions/542)

## Unreleased

### 8.26.4903

- Security (Subscriber login): Hardened the forms login `/Subscribers/Login` (map authors and admins),
  which can now be reachable from the internet.
  - Auth cookie: `HttpOnly`, `SameSite=Lax`, `Secure` flag via new `api.config` key
    `security:cookie-secure` (`auto` = HTTPS only, so `http://localhost` keeps working; `always`;
    `never`), absolute lifetime `security:session-max-lifetime-minutes` (default 480) and optional
    idle timeout `security:session-idle-timeout-minutes`.
  - Generic login error messages, timing protection against username enumeration, audit log of
    logins.
  - Passwords are hashed with PBKDF2-SHA256; legacy hashes are still accepted and re-hashed on the
    next successful login.
  - Brute force protection per username and client IP: captcha after failed attempts, escalating
    temporary lockout, slow-down per IP (`security:login-*` keys, in-memory or shared via Redis
    `security:login-throttle-redis-connectionstring`). Captchas are single-use and expire
    (`security:captcha-lifetime-minutes`).
  - Successful Basic-Auth/DataLinq password verifications are cached
    (`security:password-verification-cache-seconds`).
  - New `api.config` keys `middleware:x-forwarded-known-proxies` / `x-forwarded-known-networks` for
    reverse proxies that are not on the same machine (default: loopback only, as before).
  - Settings are bound to `SubscriberSecurityOptions` (options pattern).
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-security-subscriber-login)
- Security (Subscriber login): Optional two-factor authentication (TOTP) for subscribers.
  - Set up on the new account page with QR code and recovery codes; admins can reset it.
  - Can be made mandatory via `api.config` key `security:mfa-required` (`none` (default), `admins`,
    `all`); affected subscribers are guided through the setup at login. Issuer name:
    `security:mfa-issuer`.
  - Stored separately from the subscribers (SQL: new table `webgis_api_subscriber_mfa`, created by
    the Setup page; FileDb/MongoDb work out of the box). Without the table, MFA is greyed out with a
    hint and the login works as before.
  - The auth cookie (v3) contains a security stamp, so changing the password or MFA invalidates
    other sessions.
  - Basic-Auth and DataLinq still use username/password only.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/hardening/index.html#hardening-subscriber-mfa)
- Subscriber account page: Subscribers can change their own password (current password required) and
  manage two-factor authentication.
- Subscriber password policy for new/changed passwords (existing passwords remain valid):
  - minimum length `security:password-min-length` (default 12), built-in blocklist of common
    passwords plus optional `security:password-blocklist-file`, no username/name/email, no trivial
    repetitions or sequences, optional `security:password-required-character-classes` (0-4).
  - The default password `webgisauthor` of the initial installation is blocked; subscribers logging
    in with it must change it immediately (not enforced in DEBUG builds).
  [Docs](https://docs.webgiscloud.com/en/webgis/config/hardening/index.html#hardening-default-passwords)
- Redesigned subscriber login, two-factor and account pages (card layout, language switch,
  show-password toggle, caps lock hint, password confirmation check).
  - New `wwwroot/content/subscriber-auth.css`, `wwwroot/scripts/api/subscriber-auth.js` and partial
    `_NewPasswordFields.cshtml`; `_Layout.cshtml` got an optional `styles` section.
- Security report page `/SecurityReport` (admin tile *Security-Bericht* in the subscriber admin): rates the
  security-relevant `api.config` keys (value, default, category, risk) for internet and intranet installations side by
  side and lists all subscribers with their 2FA status. UI text is German only (localization follows in v9).
  - Own endpoint, independent of the subscriber login: `[EndpointAuthorization]` (url password, Basic, bearer token),
    fail-closed: without configured credentials only direct local requests (no proxy headers) are allowed.
  - Rules in `SecurityReportRules` (kept in sync with the annex table manually), `SecurityReportService`,
    `SubscriberSecurityOverviewService`; `SecurityReportStartupService` logs high/medium findings under
    `WebGIS.Security.Audit` at startup. Secrets are only shown as set / not set.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-report)
  [Architecture](docs/architecture/security-report.md)
- Portal: hardened handling of `/hmac?redirect=`. **!! Breaking Change !!**
  - The redirect target is now signed
    (`CryptoImpl.SignText`/`TryVerifyText`, HMAC-SHA256 with an HKDF-derived key, format `hex(payload).hex(sig)`,
    timestamp, valid 10 minutes) and verified again in `AuthController.LoginOidc`. Old encrypted `webgis-redirect`
    links no longer work.
  - Redirect targets must be absolute http/https URLs and are checked against an allow-list
    (`UrlHelperService.IsAllowedRedirectUrl`): host of `AppRootUrl` and `ApiUrl` are always allowed, further hosts via
    `portal.config` `security:allowed-redirect-hosts` (exact host or `*.domain`, comma/semicolon separated). External
    DataLinq hosts must be added there, otherwise `/hmac` returns no `authEndpoint`.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-redirects)
- Portal auth cookie (`webgis5core-portal-auth2`) uses a new, hardened format (AES-GCM , `v2.` prefix, purpose as AAD,
  new `ICryptoService.EncryptAuthenticated`/`TryDecryptAuthenticated`) and its `Expires` is now checked (also for legacy
  cookies). Invalid or expired cookies are deleted. **!! Breaking Change !!**
 - Legacy cookies are rejected by default, so users have to log in once again; old Portal instances
    cannot read `v2.` cookies (update all instances together). Opt-out: `portal.config` `security:accept-legacy-auth-cookie`
    = `true` (default `false`), new `PortalSecurityOptions`.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-sessions)
- Portal auth cookie is now always set with `HttpOnly`, `SameSite=Lax`, `Path=/` and a `Secure` flag controlled by the new
  `portal.config` key `security:cookie-secure` (`auto` = HTTPS requests only (default), `always`, `never`;
  `PortalSecurityOptions.CookieSecure`). Previously the cookie had no attributes (except `Expires`).
  [Docs](https://docs.webgiscloud.com/en/webgis/config/portal/index.html#portal-config-security)
- Security (MapBuilder/AppBuilder): Hardened the handover of client IDs between API and Portal; parameters are now
  signed and short-lived (new purpose constants in `CryptoPurposes`). **!! Breaking Change !!**
  - The MapBuilder for a subscriber client is opened via the new API action `Subscribers/OpenMapBuilder`
    (clients page); old/bookmarked MapBuilder links with a `clientid` parameter no longer work.
  - API and Portal must be updated together.
  - Unified access check `PortalBaseController.VerifyBuilderAccess`: requests without portal id are rejected,
    a `clientid` must be signed, `~/mapbuilder` / `~/appbuilder` (no portal) is only allowed with a signed
    `clientid`, and a portal id still requires a map author of the portal page.
- Security (Storage): Disabled the legacy HTTP storage (API -> API via `/storage/...`), which
  derived the user identity from client-supplied, only encrypted (not authenticated) parameters and
  allowed anonymous writes. **!! Breaking Change !!**
  - `StorageController` and `WebStorage` are excluded from the build (`#if LEGACY_HTTP_STORAGE`);
    they must be secured before they are re-enabled.
  - An `http(s)` URL in `api.config` `storage-rootpath` is no longer supported; use a local or
    shared directory instead.
- Security (custom services): The connection of user-added custom services (url, name, user, password in
  `custom_request_parameters.connection` / `custom.{serviceId}.connection`, also stored in saved maps) is now
  encrypted with purpose-bound AES-GCM (`CryptoPurposes.CustomServiceConnection`) instead of the static default key
  AES-CBC (padding oracle). **!! Breaking Change !!**
  - Legacy values (static AES/3DES) in existing saved maps are still accepted; every invalid value (also a forged one
    that decrypts to garbage) is treated the same way as a missing connection.
  - Maps with custom services saved with this version cannot be opened by older API versions (e.g. when copying
    storage from a test to a production system that is not updated yet).
- Security report: new rule for `security-add-custom-services-host-blacklist` (user-added custom services, SSRF).
  Internet: `forbidden` => ok, blacklist => warning (new verdict `SecurityVerdict.PartialDeviation`), not set =>
  critical; intranet: not set => hint.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-custom-services)
- Portal: Removed the legacy portal page view `Portal.cshtml` (and `webgis-portal.js`); portal pages
  always use the `Cloud` view. The `portal.config` key `portal-home-view-name` was removed and is ignored.
- Portal content images: new image ids (`iid`) are encrypted with AES-GCM (purpose `PortalContentImage`)
  instead of the default key; legacy ids in existing content remain readable.
- Georeferencing (images): the image urls (`/rest/tooldata/.../get?id=...`) are encrypted with AES-GCM (purpose
  `GeorefImageUrl`, random nonce per request) instead of the default key. Old urls are not accepted any more (they
  are only generated per map session).
- Security (custom services, SSRF): user-added custom services must be enabled on the server and may only reach
  public hosts by default. **!! Breaking Change !!**
  - New `api.config` keys `security:allow-custom-services` (default `false`; without it `/rest/customserviceinfo`
    returns 403 and stored `custom.{id}.connection` values are ignored) and `security:custom-services-allow-hosts`
    (exact host or `*.domain`, `*` = all; skips the address check, e.g. for intranet map servers). Bound to
    `CustomServicesOptions`.
  - `CustomServiceUrlValidator`: http/https only, `security-add-custom-services-host-blacklist` still applies
    (`forbidden` disables custom services), the host must resolve to public addresses only (no loopback, private,
    link-local, ...). The url is checked again when a stored connection is loaded. The previous exception
    "localhost is allowed if the API runs on localhost" was removed (use `custom-services-allow-hosts=localhost`).
  - Generic error messages ("Url is not allowed", "Service could not be loaded"), details are only logged.
  - Residual risk: DNS rebinding and redirects, because the service requests resolve the host again.
  - Security report: new rules for both keys; the blacklist is now rated as fine-tuning (low risk). This replaces
    the rating of the blacklist described above.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-security-custom-services)
- Security (signatures): the signatures of TOC vis filters (`VisFilterDefinitionDTO.Signature`) and dynamic content
  urls (`#webgis-sig=`) are HMAC-SHA256 with purpose-bound keys (`CryptoPurposes.VisFilterSignature`,
  `DynamicContentSignature`, via `ICryptoService.SignText`) instead of a hash of the default key encryption.
  - The vis filter signature now also covers the filter id (service and layer), so a signed filter can't be
    applied to another layer.
  - Legacy signatures (saved maps, MapBuilder html) are still accepted; dynamic content urls with a legacy
    signature are re-signed when a map is loaded. Maps saved with this version fail these checks on older API
    versions sharing the same storage.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-dynamic-content)
- Secure endpoints (`diagnostic`, `cache/list`, `cache/collect` of API and Portal) fail closed: if no `security:secure-endpoint-url-password` / `secure-endpoint-basicauth-*` is configured, access is denied (`401`) instead of accepting an empty password (no `pwd` parameter or Basic `Og==`). Credentials are compared in constant time, an invalid Basic header returns `401` instead of an error, and the Localhost check (`Setup`, security report) also rejects requests carrying `X-Forwarded-*`, `X-Real-IP` or `Forwarded` headers.
  **!! Breaking Change !!** Installations without configured secure-endpoint credentials can no longer use these endpoints until the keys are set. `cache/clear` stays open when nothing is configured.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-endpoints)
- API auth cookie (`ApiCookieAuthenticationService`) and CMS auth cookie (`ApplicationSecurityController`) are protected with
  purpose-bound AES-GCM (`EncryptAuthenticated`/`TryDecryptAuthenticated`, new `CryptoPurposes.ApiAuthCookie`/`CmsAuthCookie`)
  instead of unauthenticated AES-CBC (`EncryptCookieValue`; tampering/padding oracle). **!! Breaking Change !!**
  - Legacy cookies are rejected without fallback and without opt-out, so users (API subscribers, CMS users) have to log in once again;
    old API/CMS instances cannot read the new cookies (update all instances together).
  - `StaticEncrypt_Aes`/`StaticDecrypt_Aes` stay unchanged (deterministic by design); config values (`enc:`) and key files
    (`PseudoEncryptString`) still use AES-CBC (local access required to modify).
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-sessions)
- Removed the dead `ImpersonateUser` impersonation from API, Portal and caching (incl. `IBridge.Impersonator()`); the
  `api.config`/`portal.config` key `ImpersonateUser` is ignored. The security report shows a leftover value (plain text password)
  as a deviation in the new group *Altlasten*.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-legacy)
- Security report: entries are grouped by topic (`SecurityGroup`), each group shows the highest risk of its rules and the worst
  status; groups with findings are expanded.
  [Architecture](docs/architecture/security-report.md)
- Security report shows the webgis-Portal (`portal.config`) rules: new encrypted endpoint `securityreport/data` in the Portal.
  - Report model and evaluation moved to `E.Standard.WebApp/Security` (shared by API and Portal), Portal rules in
    `PortalSecurityReportRules` (incl. `security_allow_iframe_embedding`, `header-authentication:use`).
  - The API calls the endpoint (`portal-internal-url`/`portal-url`) with a 1-minute bearer token; the response is encrypted
    (`CryptoPurposes.SecurityReport`), so API and Portal need the same crypto keys. The endpoint is fail-closed (url password,
    Basic, bearer token; no localhost access).
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-report)
  [Architecture](docs/architecture/security-report.md)
- New key `security:instance-profile` (`internet`|`intranet`) in `api.config` and `portal.config`: the security report and the
  startup log only show the evaluation of this profile; without the key both columns are shown. The profile is part of the
  `securityreport/data` DTO.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-security)
  [Architecture](docs/architecture/security-report.md)
- New `api.config` key `security:report-instances` (comma separated `[Name|]url`): the security report also shows further API
  or Portal instances (e.g. staging, production) via their `securityreport/data` endpoint (new in the API as well; API rules only).
  - `RemoteSecurityReportClient` fetches all instances in parallel with a 10 s
    timeout; errors (keys, version, unreachable) are shown per instance. Instances need the same crypto keys.
  - The API sends a valid admin token to every configured URL: only trusted https instances.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-report)
  [Architecture](docs/architecture/security-report.md)
- Portal page (`Cloud.cshtml`): stable CSS hooks, so the page can be customized through the page's `portal.css`.
  - Body classes `webportal-view-home`, `webportal-user-anonymous`, `-map-author`, `-content-author`, `-owner`.
  - CSS variables in `webportal-layout.css` (`--webportal-header-height`, `-footer-height`, `-sidebar-width`,
    `-sidebar-collapsed-width`) replace the hardcoded sizes; the heading text is wrapped in `.webportal-heading-text`.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/css-styling/examples-portal-css.html#css-portal-examples)
- Portal page banner: the existing banner upload of the portal page (subscriber administration) works again.
  - Validated server-side (JPEG (incl. `.jfif`)/PNG/GIF/WebP via magic bytes, max. 2 MB) and can be removed. The banner is kept
    on page updates without a new upload.
  - Served by the Portal via `/{id}/Banner` (404 without banner, cache-busting version) and exposed as
    `--webportal-banner-image` on the portal page.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/css-styling/examples-portal-css.html#css-portal-example-banner)
- Portal page: new optional field *Heading* to replace the heading "Karten" (empty = "Karten").

### Fixed

- Portal: uploading content/map images larger than ~2.3 MB silently did nothing (API form value limit). Images
  are now limited to 2 MB with an error message; upload errors are shown instead of being written into the page script.

- ArcGIS Server authentication (e.g. MapServer WMTS services) against ArcGIS Server 12.1:
  without an `f` parameter, AGS 12.1 redirects unauthenticated requests to an HTML login page
  instead of returning error 499, so no token was requested. `AgsAuthenticationHandler` now appends
  `f=json` to requests that have no `f` parameter (URL or POST body).
  [Issue #533](https://github.com/e-netze/webgis-community/issues/533)

- Security: WHERE-clause injection in presentation filters (visfilter) could bypass locked (row-level) filters.
  **!! Breaking Change !!** Stricter validation, can be relaxed with `security:visfilter-value-validation` = `legacy`.
  - `[url-parameter:...]` values: inside `'...'` quotes are escaped (`'` -> `''`), control characters and `\` rejected;
    outside quotes only `[\p{L}\p{N}_.,:-]` is allowed (no `--`).
  - Final clause (TOC filter SQL and visfilter): no `;`, `--`, `/*`, `*/` outside strings; balanced quotes/parentheses.
    Violations throw `InputValidationException`.
  - `AppendWhereClause` always wraps as `(filter) and (append)`.
  - Checks live in `E.Standard.Security.Core.VisFilterInjection`; option `VisFilterSecurityOptions`
    (`strict`|`legacy`, default `strict`); `[username]`/`[role-param]` values are not validated.
  - Security report rates `legacy` as a deviation (`SecurityReportRules`).
  - The same validation now also applies to vis filter arguments (client `filters`) and TOC filters in
    query, identify and buffer (`RestQueryHelperService.LayerVisFilterClause`), not only to map rendering.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-visfilter)

- Security: Reflected XSS in the Portal map viewer, MapBuilder and AppBuilder. `category`, `map`, project, page and
  `gdischeme` values from the URL were written unescaped (`Html.Raw` / quoted `@Model`) into inline scripts and into
  `onclick` attributes.
  - New helper `Portal.Core.AppCode.Extensions.JsHtmlHelperExtensions` (`Html.JsString`, `Html.JsJson`, `Html.JsRawJson`)
    writes values as safe JS literals (`JavaScriptEncoder`, no `</script>` breakout); used in `Map/Index.cshtml`,
    `MapBuilder/Index.cshtml` and `AppBuilder/Index.cshtml` (incl. `initialParameters`, `supportedLanguages`,
    `loadCustomScripts`, `AppJson`/`AppMetadataJson`).
  - MapBuilder/AppBuilder `onclick` handlers pass their values via `data-*` attributes instead of inline string literals.
  - The `hObj` HMAC object is still generated by the server; a `clientid` from the query remains restricted by the
    signature check.
  - No configuration change, no breaking change.
- Security (Oracle edit workspace): Fixed SQL injection in `E.Standard.OracleWorkspace.Workspace`. Attribute values starting
  with `to_date(`, `to_timestamp(`, `to_timestamp_tz(` or `to_char(` and ending with `)` were appended unescaped to the
  INSERT statement.
  - `BuildValueExpression` replaces `IsOracleCommand`: only simple calls with literal arguments (quoted text or number,
    optional format string) are recognized; text and format are bound as `OracleParameter`s.
  - Any other value (nested expressions, subselects, concatenation) is bound as a plain string value.
  - INSERT and UPDATE use the same logic (UPDATE previously bound such values as plain text).
  - No configuration change; legitimate values like `to_date('01.01.2020','DD.MM.YYYY')` keep working.
- Security (CMS import): Fixed Zip Slip in the CMS import (`Cms.Controllers.IOController.ImportCms`). Entry paths of the
  uploaded zip were appended to the CMS root without validation, so `..` entries could write files outside the CMS
  repository (e.g. Razor views, configs).
  - New `ValidateImportArchive` checks all entries before anything is written; the whole import is rejected if an entry
    contains `..` segments, an absolute path, `:` or NUL, or resolves outside the CMS root (file system CMS).
  - Limits against zip bombs: max. 50,000 entries, 50 MB per entry, 500 MB uncompressed in total; entries larger than
    their declared size are rejected. The limits are constants (no configuration).
  - No configuration change; exports created by the CMS keep importing without changes.
- Security (CMS): The CMS ran without any authentication if `_config/application-security.config` was missing
  (`UseApplicationSecurity = false`, fail-open).
  - New `Cms.AppCode.Middleware.LocalOnlyWithoutSecurityMiddleware` (first in the pipeline): without the security config
    only direct loopback requests are served; others get `403`. Requests carrying `X-Forwarded-For`, `X-Forwarded-Host`,
    `Forwarded` or `X-Real-IP` are not considered local. A warning is logged at startup.
  - **!! Breaking Change !!** CMS installations (Docker, behind a reverse proxy) without `application-security.config` are
    no longer reachable remotely until the file is created (or `Username`/`Password` environment variables are set for the
    initial setup). There is no opt-out.
- Identify/Select: Features with Object ID `0` (e.g. PostGIS tables with an id column starting at 0) could not be
  identified or selected.
  - Default where clauses without a filter now use `{IdFieldName}>=0` instead of `>0` (ArcServer REST
    `FeatureLayer`/`AnnotationLayer`, `Bridge.QueryLayerAsync`/`QueryCountLayerAsync`).
  - `FeatureCollection.OrderByIds` and the `GML:ID` attribute of `Feature` accept Oid `0`; `OrderByIds` no longer throws
    for features without `GlobalOid`.
  - Fixed typo "Identifiziern" in the German tool name.
  [Issue #536](https://github.com/e-netze/webgis-community/issues/536)
- Portal: The `portal.css` of a portal page in `wwwroot/content/portals/{page-id}/` was never loaded when
  `portal-custom-content-rootpath` is not set (`CustomContentService.PagePortalCssVersion` looked in `content/companies`).
- Identify/Search: Legacy table field expressions starting with a number (e.g. `1:[Maßstab]`) were treated as
  structured expressions since 8.26.4104 and failed with `Unexpected character ':'`.
  `ExpressionClassifier` now only treats a leading number as structured if it is followed by an operator or the
  end (e.g. `42`, `1.5 * [X]`); otherwise the expression stays a legacy template.
  - Errors in structured table column expressions (`TableFieldExpression`, compile and evaluation) now name the
    column and the expression, e.g. `Table column 'Scale': error in expression "...": Unexpected character ':' at position 2`.
  [Issue #537](https://github.com/e-netze/webgis-community/issues/537)
- Sketch construction (arc intersection / `distance-distance`): The radius label of a circle was sometimes
  never shown, e.g. with point snapping, when the first circle point was identical to the center (radius 0).
  `L.CirclePro` now returns the label `0m` for radius 0, so the text label is always created.
  [Issue #529](https://github.com/e-netze/webgis-community/issues/529)
- Security: Print layouts - user values (`[HEADERID]`, `[TITLE]`, `[PURPOSE]`, `[SECTION]`, `[USER]`,
  user texts) are now bound as DB parameters in `<dbtext sql="...">` and SQL `<constraint>` queries
  instead of being inserted as text (SQL injection via `rest/print`, e.g. `LAYOUT_HEADER_ID`).
  `'[X]'` (incl. quotes) and `[X]` are replaced by a parameter, integer values are bound as numbers.
  **!! Breaking Change !!** Placeholders inside a text literal (e.g. `LIKE '%[TITLE]%'`) no longer work;
  use concatenation (`'%' || [TITLE] || '%'`).
  [Docs](https://docs.webgiscloud.com/en/webgis/extended_config/etc/print_layouts/index.html#print-layout-sql-placeholders)

## 8.26.4501

### Added

- Quick search: The CMS copyright info of a search service (e.g. DORIS SOLR search service) is
  now shown to the user, to comply with the terms of use of external search services.
  - Every autocomplete item carries the `copyright_info` of its search service.
  - The quick search result list shows a compact footer with logo, copyright text and link
    (link text defaults to the new l10n key `copyright-terms-of-use`).
  - The copyright of a selected quick search result is shown in the "Info & Copyright" tab
    (`copyright-search-result`) and removed together with the result.

### Fixed

- Security (VisFilter lookups): The search term of lookup/autocomplete queries is no longer inserted
  unchecked into SQL (SQL injection).
  - DB lookups: `{0}` inside string literals (`'{0}'`, `'{0}%'`, `'%{0}%'`) is bound as a
    database parameter (`+` for SQL Server, `||` for Oracle/PostgreSQL/SQLite). Other `{0}` and
    `{key}` placeholders are inserted with escaped quotes.
  - Distinct-layer lookups (`ConnectionString = "#"`): the term is escaped in the `like` expression.
  - Search terms and parameter values must match the new `api.config` setting
    `lookup:term-whitelist`; otherwise the lookup returns an empty list.
  - **!! Breaking Change !!** Search terms containing characters outside the default whitelist
    (e.g. `;`, `"`, `=`, `<`, `>`, `*`, `?`, `\`) or longer than 120 characters no longer return
    results. Adjust `term-whitelist` if required. An unquoted `{0}` in a configured lookup SQL is
    only escaped, not parameterized; quote it (`'{0}'`) to get a parameter.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-lookup)
- Security (Subscriber login): The redirect target of the subscriber login (`/subscribers/login`,
  `/authenticate?redirect=`) is validated before a credential token is appended (open redirect /
  token leak). Only `portal-url` (path `/auth/loginAsAdmin/...`) and hosts listed in the new
  `api.config` key `subscriber-login-allowed-redirect-hosts` are allowed; other targets return
  `400 Bad Request`.
  - Portal credential tokens are bound to the audience `webgis-portal-login`
    (`JwtAccessTokenService.GenerateToken/ValidateToken` with optional audience); `Portal`
    `AuthController.LoginAsAdmin` rejects tokens without it.
  - **!! Breaking Change !!** If the portal is reachable under a host other than `portal-url`, add
    that host to `subscriber-login-allowed-redirect-hosts`. API and Portal must be updated together.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html)
- Security (Portal CORS): The default CORS policy of the Portal (all pages except `/hmac`) no longer
  reflects the request `Origin` together with credentials (any website could call the portal with
  the visitor's cookies). Allowed origins are the portal url, the api url and the origins in the new
  `portal.config` key `add-cors-origins-for-default`.
  - New optional `portal.config` key `cors-default-allow-any-origin-without-credentials` (default
    `false`): other origins may read responses, but without credentials.
  - The `hmac` policy is unchanged. A warning is logged at startup if the test wildcard `~` is
    configured in `add-cors-origins-for-default` or `add-cors-origins-for-hmac`.
  - **!! Breaking Change !!** Third-party sites calling Portal pages (other than `/hmac`)
    cross-origin with credentials must be added to `add-cors-origins-for-default`.
  [Docs](https://docs.webgiscloud.com/en/webgis/annex/cors.html#annex-cors)
- Security (Dynamic content / SSRF): The `DynamicContentProxy` no longer downloads arbitrary urls
  from the server side, and the urls of dynamic content cannot be manipulated by the client.
  - New `DynamicContentFetcher` (`E.Standard.Api.App`): only `http`/`https` without user info,
    the resolved addresses must be public (loopback, private, link-local/metadata, CGNAT,
    multicast/reserved and IPv4-mapped IPv6 are rejected, checked at connect time), redirects are
    followed manually and validated per hop, timeout and maximum response size. Certificates are
    validated; `UrlInputRedirections` are not applied.
  - New `api.config` section `dynamic-content`: `allow-hosts`, `timeout-seconds`,
    `max-response-bytes`, `max-redirects`, `allow-unsigned`.
  - The urls of all dynamic content types (`georss`, `geojson`, `geojson-embedded`, `api-query`)
    are signed (`url#webgis-sig=...`, `DynamicContentSignature`) when a map is loaded
    (`ReplaceLegacyMapJsonItemsAndSignDynamicContent` in `LoadMap`/`Publish.MapJson`) and in tool
    event responses. Saving and sharing a map with unsigned dynamic content is rejected; publishing
    (`publish-map`, MapBuilder, trusted map authors) signs unsigned dynamic content instead; the proxy only processes signed urls unless `allow-unsigned` is `true`.
  - HTML snippets created by the MapBuilder (`CreateTemplate`) contain signed dynamic content urls:
    the MapBuilder client signs them beforehand with the new tool command
    `webgis-tools-portal-publish/sign-dynamic-content`.
  - TOC themes with display style `DynamicContentMarker` use the new type `toc-api-query` with the
    url `serviceId@queryId`; the server builds and authorizes the query itself.
  - **!! Breaking Change !!** Internal sources must be listed in `dynamic-content:allow-hosts`.
    Dynamic content with unsigned urls (static html created by the MapBuilder before this version, urls set
    in `custom.js`) is no longer loaded unless `dynamic-content:allow-unsigned` is `true`.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-dynamic-content)
  [Architecture](docs/architecture/dynamic-content-security.md)
- Security (Portal tool commands): Writing commands of the portal tools `Publish`, `PublishApp` and
  `Master` (e.g. `publish-map`, `sign-dynamic-content`, `delete-map`, `set-master`) are now
  restricted on the API side to map authors of the affected portal page (`MapAuthors` of the page,
  user name or role). Before, any authenticated user could call them via `proxy/toolmethod` /
  `rest/toolmethod`.
  - New attribute `[PortalMapAuthorRequired]` on server tool commands, enforced by
    `PortalMapAuthorAuthorizationService` in `RestController` (`ToolMethod` and `servertoolcommand`
    events) before the command is invoked. The page is taken from
    `IStorageInteractions.StoragePathFormatParameter(bridge, 0)` and loaded from the API storage;
    unknown pages are rejected.
  - The previous checks against the original author of a map/app (`IsMapAuthor`, `Metadata.Author`)
    are replaced: every map author of the page may overwrite/delete all maps and apps of the page.
  - The MapBuilder now passes `page-id` to `sign-dynamic-content`.
  - **!! Breaking Change !!** Users who are not listed in `MapAuthors` of the portal page can no
    longer publish, change or delete maps/apps, even their own.
  [Architecture](docs/architecture/dynamic-content-security.md)
- Security: DOM XSS in the query result table (`webgis_queryResults.js`) fixed. Links in feature properties were
  inserted as HTML and, for `target="dialog"`/`datalinq_pdf_report`, concatenated into inline `onclick` attributes.
  - New `webgis.buildSafeLink(html, options)` (`webgis.js`): parses the value inertly (`DOMParser`), takes only
    `href`, `target` and the text, allows only `http:`/`https:`/relative urls (`options.allowedSchemes`) and uses
    click listeners instead of inline handlers.
  - The `onclick` for `target="dialog"` links in the search result list is replaced by a click listener.
  - **!! Breaking Change !!** Additional markup inside the link, `onclick` attributes and `javascript:`/`mailto:`
    urls in feature property links are no longer supported; regular links open in a new tab.
- Security (Outbound TLS): Server certificates of outbound HTTPS connections are now validated; previously every
  certificate was accepted (man-in-the-middle). Affects the `default`/`default-proxy` `HttpClient`s of Api, Portal
  and Cms, `HttpService` and the `ServicePointManager` callback.
  - New central switch `E.Standard.Platform.TlsCertificateValidation.AllowUntrustedServerCertificates`
    (default `false`), set at startup of each app.
  - Opt-out for legacy internal services with self-signed certificates: `api.config` / `portal.config` section
    `security`, key `allow-untrusted-server-certificates` (`true`); Cms: `allow_untrusted_server_certificates`
    in `settings.config`.
  - **!! Breaking Change !!** Connections to services with self-signed or internal-CA certificates fail with a
    TLS error. Install the CA in the server's certificate store (recommended) or set the key to `true`.
  [Docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#api-config-security-untrusted-certificates)

## 8.26.4301

### Added
### Fixed

- AGS Query: Suppress pagination for layer without oid-field
  [Issue #520](https://github.com/e-netze/webgis-community/issues/520)
- Identify (Desktop): A failing layer query no longer discards the results of all other queries.
  Results of successful queries are shown; errors of individual queries (and identify tools) are
  returned as a warning (`response.ErrorMessage`). An error is only thrown if all queries fail and
  no results are found. `Task.WaitAll` replaced by `await Task.WhenAll`.
- Identify (Mobile): Layer queries (`HasFeaturesAsync`) are performed in parallel again (previously
  sequential); errors of individual queries are still collected and returned as a warning.

## 8.26.4104

- DataLinq Update: 8.26.4104

### Fixed

- Detailsearch: 0 Length Autocomplete not opens
  [Issure #518](https://github.com/e-netze/webgis-community/issues/518)

## 8.26.4103

### Fixed

- ArcGIS Server: queries against layers reporting `supportsPagination: false` failed with
  `ERROR 400: Pagination is not supported`. The flag is now read from `.../MapServer/layers`
  (`advancedQueryCapabilities.supportsPagination`, falling back to the top-level
  `supportsPagination`) during service initialization. Such layers always use the `Default` query
  strategy in single-request mode (no `resultOffset`/`resultRecordCount`, regardless of the
  service's `QueryStrategy`); results beyond the server's `maxRecordCount` are flagged as
  truncated (`exceededTransferLimit`).
  [Issue #517](https://github.com/e-netze/webgis-community/issues/517)

## 8.26.4102

### Added

- New Editing AutoValues: AutoValue calculation has been extracted from ``EditEnvironment`` into
  the dedicated ``EditAutoValueService`` and extended with new values:
  - geometry: ``shape_perimeter``, ``shape_centroid_x``, ``shape_centroid_y``,
    ``shape_vertex_count``, ``shape_part_count``, ``shape_type``, ``shape_srefid``;
  - UTC timestamps: ``create_datetime_utc``, ``change_datetime_utc``;
  - editing context: ``edit_operation``, ``map_srefid``, ``edit_service_id``,
    ``edit_layer_id``, ``edit_theme_id``.
  * Coordinate, length, area, perimeter and centroid values (``shape_len``, ``shape_area``,
    ``shape_minx``, ``shape_centroid_x``, ...) can optionally specify a target spatial reference,
    e.g. ``shape_area:31256`` or ``shape_minx:4326``. Calculations use a transformed copy and
    leave the edited geometry unchanged.
  * Existing AutoValues keep their behavior.

- Structured expressions for AutoValues (``=...``) and table columns (TableFieldExpression):
  a typed expression language with field references (``[FIELD]``), arithmetic, comparison and
  logical operators, ``if(...)``, string/number/date functions, null handling and geometry
  functions with optional target spatial reference (``shape_area()``, ``shape_len()``,
  ``shape_centroid_x(4326)``, ...), e.g. ``concat("Area: ", round([AREA], 2), " m2")``.
  * The syntax is detected automatically; existing ``[FIELD]`` text templates and legacy
    ``$eval``/``$round``/``$n`` expressions remain fully compatible.
  * Field values are never interpreted as expression code (no expression injection).
  * Performance: parser selection, syntax trees, feature placeholders and request-header
    placeholders of table expressions, image and hotlink columns are prepared once per request
    instead of for every result row; per-row HTML rendering allocates less.
  * Shape transformations now consistently set the target spatial reference (``SrsId``) on the
    resulting shape.

- ArcGIS Server (AGS) spatial query workaround: ArcGIS Server internally queries its underlying
  database using only the bounding box of a spatial query geometry (not the actual shape) and
  applies the requested result limit already at that stage, so the final (correctly clipped)
  result can end up with far fewer features than actually match - in the worst case 0, even
  though matching features exist. ESRI confirms this behavior but considers it "as designed".

  Since not every AGS instance/database is actually affected, this is opt-in per service via a
  new `QueryStrategy` property on the ArcGIS Server service definition (CMS): `Default` (regular
  query, unchanged behavior) or `BoundingBoxProblem` (enables the workaround below).

  When `BoundingBoxProblem` is selected, the actual strategy used per query is still decided
  dynamically, always preferring the cheaper `Default` behavior whenever it is safe:
  - queries without a spatial filter, or with an `Envelope`/`Point` query geometry, can never
    trigger the bug (bounding box == geometry) and always use `Default`;
  - otherwise, a cheap upfront `returnCountOnly` request against the bounding box of the query
    geometry checks whether the number of candidates ArcGIS Server would clip against even
    reaches the service's result limit; if not, `Default` already returns the full, correct
    result;
  - only if the bug could actually apply, WebGIS falls back to querying feature IDs first
    (`returnIdsOnly`, not affected by the bbox limitation) and then fetches the features in
    batches by ID. A further upfront `returnCountOnly` request against the *real* query
    geometry/where-clause decides whether the (comparatively small) result can be resolved via a
    single unbounded ID request, or whether keyset paging is required to safely handle very large
    result sets (with guards against non-progressing pages, excessive wall-clock time, and a
    configurable maximum result count to protect performance).

  New configurable settings in `api.config`, section `tool-identify`:
  - `ags-spatial-query-max-result-cap` (default 2000)
  - `ags-spatial-query-default-max-record-count-fallback` (default 1000)
  - `ags-spatial-query-max-parallel-batch-requests` (default 4)
  - `ags-spatial-query-ids-timeout-seconds` (default 20)
  - `ags-spatial-query-ids-paging-threshold` (default 50000)
  [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#werkzeug-identify)

- Query results table (`webgis_queryResultsTable`): client-side paging for large result sets to
  keep the table responsive when many features are loaded (e.g. via the AGS workaround above).
  Paging only kicks in once the result count exceeds a configurable threshold, so existing/smaller
  result sets keep their previous, unpaged behavior. Includes a jump-to-page input and an exact
  result counter (previously abbreviated, e.g. "3K...").

  New configurable options in `custom.js`, `webgis.usability.queryResultsTable`:
  - `pageSize` (default 100)
  - `pagingThreshold` (default 1000)
  [docs](https://docs.webgiscloud.com/de/webgis/apps/viewer/customjs/usability.html#ergebnisliste)

- Query results list (`webgis_queryResultsList`, used e.g. in the mobile view without paging):
  now renders at most a configurable number of entries. If more results are available, a static
  notice above the list informs the user how many of the total results are shown and that the
  table view can be opened to see all of them.

  New configurable option in `custom.js`, `webgis.usability.queryResultsList.maxItems`
  (default 1000).
  [docs](https://docs.webgiscloud.com/de/webgis/apps/viewer/customjs/usability.html#ergebnisliste)

- Query results table/list: when the AGS spatial-query workaround (or any other query) actually
  hits its configured result limit, a persistent, non-dismissible notification is now shown above
  the results, stating how many results were loaded and that the query should be narrowed down to
  retrieve all matching features.

- Query results table: each row now has a dedicated "..." (menu) button before the marker/bubble
  icon, opening the same tools menu previously only reachable via right-click.
  [Discussion #451](https://github.com/e-netze/webgis-community/discussions/451)

- Query results export (CSV, etc.): the export now includes all query results, not just the
  features of the currently displayed table page. A progress indicator is shown while exporting.

- CMS: the CMS app is now multilingual (German/English). Schema class ``DisplayName``/
  ``Category``/``Description`` attributes can reference ``#key`` markdown entries localized via
  ``l10n/de|en`` files; the navbar now has a language dropdown, persisted in ``localStorage``.


- API: localization texts can be overridden with Markdown files in ``etc/api/l10n/{language}``.
  [docs](https://docs.webgiscloud.com/de/webgis/extended_config/tool_texts.html)

- CMS DeployService: the ``services`` allow-list configured for a deployment is now also applied
  when scanning for warnings before a deploy. Only warnings belonging to services included in the
  list (or all services, if the list is empty/unset) are reported/block the deploy.

- ``IGeoServiceRequestLogger`` (raw GeoService request/response tracing, enabled via
  ``Api:trace``/``Api:logging-log-service-requests``) now has a ``Microsoft.Extensions.Logging``
  based implementation (``MicrosoftGeoServiceRequestLogger``, logged at ``LogLevel.Trace``), used
  automatically when ``Api:logging-type`` is ``microsoft``. Previously only the file based
  ``SimpleServiceRequestLogger`` was available.

- Performance logging (``webgis_performance.csv``): the ``GetPrint`` entry now also reports the
  map center (``X``/``Y``) and the requested print scale (``SCALE``), previously always ``0``.
  ``SERVICE`` now shows ``{LayoutName}-{Size}.{Orientation}-{Dpi}dpi`` (e.g.
  ``Standard-A4.Landscape-150dpi``) instead of embedding the scale that now has its own column.
  ``MAPNAME`` was also missing for all print-related entries (``GetPrint``, ``GetPrintImage`` and
  the ``GetMap`` requests issued internally while composing a print) because the print request
  never sent a map name to the server in the first place (only regular ``GetMap``/
  ``GetSelection``/``GetLegend`` requests did); the print request now includes it too, so it is
  populated the same way for all of these.
  [Issue #461](https://github.com/e-netze/webgis-community/issues/461)

- ``Api:logging-type: microsoft`` (``Microsoft.Extensions.Logging`` based performance logging, as
  an alternative to the CSV files, which remain fully supported/unchanged for existing setups)
  has been modernized further:
  - Every log line now carries a stable ``EventId`` (per ``GeoServiceCommand``, and one each for
    OGC/Usage/DataLinq/Warnings/Exceptions/GeoService-request-tracing), so log backends
    (Seq, Application Insights, ...) can filter/alert on a specific request kind independent of
    the free-text message.
  - A failed request (``ILog.Success == false``) is now logged at ``Warning`` instead of always
    ``Information``, so failures surface via plain log-level filters/alerts without having to
    parse message text - and are no longer silently dropped when only ``Warning``-and-above is
    configured.
  - New ``System.Diagnostics.Metrics``/``System.Diagnostics.ActivitySource`` instrumentation
    (``WebGIS.GeoServices``, see ``webgis.ServiceDefaults``) records request duration/count and a
    trace span for every GeoService/OGC/Usage/DataLinq performance-logged request, independent of
    the configured log level. A ``GetPrint`` request now shows up as a distributed trace with
    child spans for the individual services it fetched, and duration/error-rate dashboards can be
    built without parsing log lines at all.
  - Every request in the API pipeline now runs inside an ``ILogger`` scope (request id, path,
    method), so all log lines belonging to one request can be correlated (also exported via
    OpenTelemetry, since log scopes are included there).
  - ``IUsagePerformanceLogger``/``IDatalinqPerformanceLogger`` now build their message lazily
    (``IsEnabled`` short-circuit), matching ``IGeoServicePerformanceLogger``/
    ``IOgcPerformanceLogger`` - no more unnecessary string concatenation when disabled.
  - The simple, fixed-level loggers (``MicrosoftWarningsLogger``, ``MicrosoftExceptionLogger``,
    ``MicrosoftGeoServiceRequestLogger``) now use compile-time generated ``[LoggerMessage]``
    logging methods instead of hand-written ``IsEnabled`` checks.
  - ``MicrosoftExceptionLogger`` now passes the ``Exception`` itself to the logger (instead of
    ``ex.Message``/``ex.StackTrace`` as plain strings), so it is captured natively (full stack
    trace, exception grouping) by providers that support it.
  - Trace span names are more "speaking" now, making it possible to tell requests apart in a
    trace list without opening each one: the ASP.NET Core root span (previously named after the
    generic route template, e.g. ``POST rest/services/{id}/{request}``, identical for every
    request to that route) is now renamed to the actual resolved request path (e.g.
    ``POST rest/services/12345/GetMap``); the query string is deliberately left out to avoid
    leaking sensitive query parameters (e.g. HMAC tokens) into the tracing backend. This rename
    has to happen via ``EnrichWithHttpResponse`` (fired at request end) rather than
    ``EnrichWithHttpRequest`` (fired at request start), since the ASP.NET Core instrumentation
    itself renames the span from the resolved route pattern once routing has run - which happens
    in between the two and would otherwise overwrite an earlier rename. The nested
    ``WebGIS.GeoServices`` span (previously just the generic header, e.g. "WebGIS.API GeoService
    Performance", identical for every GeoService request) is now named
    ``{category}:{command} {service}`` (e.g. ``geoservice:GetMap MyMapService``).

- Logging sinks: ``Api``, ``Cms`` and ``Portal`` now export logs/metrics/traces via
  OpenTelemetry (OTLP) in Release builds too, not just local development - simply set the
  standard ``OTEL_EXPORTER_OTLP_ENDPOINT`` environment variable, no rebuild needed. This makes it
  straightforward to plug WebGIS into most modern observability backends (OpenTelemetry
  Collector, Grafana/Loki/Tempo, Elastic, Seq, Jaeger, Datadog, Azure Monitor, ...), since they
  all accept OTLP natively.

  Additionally, all three hosts now run [Serilog](https://serilog.net/) alongside the existing
  ``ILogger`` pipeline (augmenting rather than replacing it), purely config-driven via a new
  ``Serilog`` section in ``appsettings.json`` - with no such section, nothing changes. This
  allows writing log events directly into SQL Server or PostgreSQL without needing an
  OpenTelemetry Collector (``Serilog.Sinks.MSSqlServer``/``Serilog.Sinks.PostgreSQL``). There is
  currently no well-maintained Serilog sink for Oracle; Oracle-only setups should use the OTLP
  path instead.

  Both are also configurable purely via the `_config` directory (which is typically the only
  thing mounted/editable in a Kubernetes deployment, e.g. via a ConfigMap volume): an optional
  ``_config/logging.json`` is merged into the configuration the same way ``appsettings.json`` is
  (so the ``Serilog``/``Logging``/``OTEL_*`` keys shown in the docs can be placed there instead),
  and an optional ``_config/logging.env`` (simple ``KEY=VALUE`` lines, like a Docker
  ``--env-file``) is loaded as real process environment variables before the app starts, for the
  cases (like the standard OpenTelemetry ``OTEL_*`` variables) where an env var is more natural
  than nested JSON. Both are no-ops if the file doesn't exist. The shared loading logic
  (``ConfigDirectory``, ``EnvFileLoader``, ``AddConfigDirectoryJsonFile()``) lives in
  ``E.Standard.Configuration``, so all three hosts behave identically.

  See [docs/logging.md](docs/logging.md) for configuration examples.
  [Issue #461](https://github.com/e-netze/webgis-community/issues/461)

- ``Api:logging-type`` (GeoService performance/exception logging) is now a comma-separated list
  instead of a single value, so multiple backends run side by side, e.g. ``"files,microsoft"``
  logs both ``webgis_performance.csv``/``webgis_exceptions.csv`` *and* through
  ``Microsoft.Extensions.Logging`` at the same time (previously mutually exclusive). Three new
  types write into ``webgis_performance``/``webgis_exceptions`` **database** tables, auto-created
  on first use, no manual schema step: ``sqlserver``, ``postgres`` and ``oracle``, plus
  ``sqlite`` for a
  dependency-free local file DB - configured via the new
  ``logging-sqlserver-connectionstring``/``logging-postgres-connectionstring``/
  ``logging-oracle-connectionstring``/
  ``logging-sqlite-connectionstring``
  ``_api.config`` keys. Entries for these four types are buffered in memory and written to the
  database in batches (one connection/transaction per batch of up to 200 entries, flushed at
  least every 5 seconds, or immediately via the existing ``Instance/Logging?flush=true``
  endpoint) rather than opening a new DB connection per request, so logging itself does not
  become a bottleneck under many concurrent requests. GeoService code now starts
  performance/exception logging through two new injectable aggregator services,
  ``GeoServicePerformanceLogService``/``ExceptionLogService``
  (``E.Standard.WebMapping.Core.Logging``), which fan a single ``Start...()``/``LogException()``
  call out to every backend configured above - callers no longer need to know how many/which
  backends are active.
  [Issue #461](https://github.com/e-netze/webgis-community/issues/461)

- The ``sqlserver``/``postgres``/``sqlite``/``oracle`` ``webgis_performance``/``webgis_exceptions`` tables
  now also carry the same extra per-request columns the ``files`` CSV log already has:
  ``session_id``, ``map_request_id``, ``client_ip``, ``user``, ``center_x``, ``center_y``,
  ``scale``. How the ``user`` column/field is populated - for *all*
  ``IGeoServicePerformanceLogger``/``IExceptionLogger`` backends, not just the database ones -
  is controlled by the new ``logging-username-mode`` ``_api.config`` key: ``plaintext``
  (default), ``hash`` (one-way SHA-256 hash, so log rows can still be correlated to "the same
  user" without persisting personally identifiable information), or ``none`` (username never
  recorded). Since ``user`` is a reserved word in SQL Server/PostgreSQL/Oracle, it is always
  quoted (``"user"``, or ``"USER"`` for Oracle, which folds unquoted identifiers to uppercase) in
  generated SQL. Tables created by an earlier version of this feature get the
  missing columns added automatically (``ALTER TABLE ... ADD ...``) the next time the app
  starts - no manual migration needed.
  [Issue #461](https://github.com/e-netze/webgis-community/issues/461)

- Added ``oracle`` as a fourth database backend for ``Api:logging-type``, on par with
  ``sqlserver``/``postgres``/``sqlite`` (``logging-oracle-connectionstring`` ``_api.config``
  key). Since Oracle has no auto-increment column syntax compatible with every supported
  version, the ``id`` primary key of ``webgis_performance``/``webgis_exceptions`` is instead
  filled via a ``BEFORE INSERT`` trigger reading from a dedicated sequence, auto-created
  alongside the table - the same pattern already used elsewhere in WebGIS for Oracle "serial"
  columns.
  [Issue #461](https://github.com/e-netze/webgis-community/issues/461)


- ``MicrosoftWarningsLogger``/``MicrosoftExceptionLogger`` logged the ``service`` value twice
  instead of ``server``/``service`` (a copy-paste mistake in the message placeholders).

- ``Api:logging-type: microsoft`` GeoService performance logging always logged an empty username,
  regardless of ``logging-username-mode`` - ``MicrosoftGeoServicePerformanceLogger`` never passed
  a user identification to the underlying log entry in the first place. It now falls back to the
  username from the map's environment (the same source ``files``/DB logging already use for
  GeoService requests), so the ``{user}`` placeholder is populated as expected.
  [Issue #461](https://github.com/e-netze/webgis-community/issues/461)

- Metadata button: Group Metadata buttons ony shown when ``webgis.usability.show_metadata_i_button_toc`` is true
  [Issue #506](https://github.com/e-netze/webgis-community/issues/506)

- Burger menu (app menu): custom items (e.g. Login/Logout buttons) can now be added via ``custom.js``
  using ``webgis.custom.appMenuItems.add({ name, command, tooltip, image, command_target })``
  [Issue #505](https://github.com/e-netze/webgis-community/issues/505)
  [Docs](https://docs.webgiscloud.com/de/webgis/apps/viewer/customjs/appmenuitems.html)

- CMS Playground: added an Expressions tool to test AutoValue and table-column expressions
  against GeoJSON Features and FeatureCollections without publishing, including projected
  geometry functions. It now identifies the selected expression syntax, links to the expression
  documentation, lists available fields/functions, formats GeoJSON, and limits input to 5 MB and
  1,000 features. Added a local edit-form and AutoValue simulator that reads CMS field
  configuration and evaluates selected values against sample GeoJSON and a simulated edit context.
  ``db_select`` AutoValues (SQL or DataLinq endpoint) are executed, with CMS secrets resolved for a
  selectable deployment. Added a RegEx playground for testing patterns, options, capture groups, and
  replacement previews using .NET regular expression syntax.
  Input validation is the default mode, with per-line results and editable examples for usernames,
  email, numbers, Austrian cadastral/parcel numbers, and postcodes.
  Playground pages now follow the CMS UI language.
  [Expressions docs](https://docs.webgiscloud.com/de/webgis/annex/expressions.html)

### Fixed

- Editmask: press ``n`` on select2 combo opens snapping dialog
  [Issue #515](https://github.com/e-netze/webgis-community/issues/515)

- compamy default.css will be loaded in Apps
  [Issue #508](https://github.com/e-netze/webgis-community/issues/508)

- Detailsearch: reset dependent autocomplete values in ``input`` event
  [Issue #507](https://github.com/e-netze/webgis-community/issues/507)

## 8.26.3701

### Added

- Sketch-Info-Overlay: sketch/graphics tools that show a ``UISketchInfoContainer`` (e.g. measuring
  tools) no longer render it inline in the tool dialog. Instead it now floats as an overlay directly
  above the coordinate display, growing upward as more info (snapping, construction tool) is shown.
  It automatically hides when the mouse leaves the map area, is visually styled as an overlay
  (shadow), animates in/out, and can be temporarily dismissed with an "x" button. Its width now
  matches the width of the coordinate display/side frame.
- Sketch-Info-Overlay: also shown for the MapMarkup tool (Polyline/Polygon and, behaving the same
  way, Dimline/DimPolygon/Hectoline). All other MapMarkup geometry types now at least show their
  localized geometry type.
- Sketch-Info-Overlay: clicking the coordinate display while a sketch/graphics tool is active now
  opens the "Coordinates (absolute)" construction tool instead of the XYZ tool; clicking the segment
  area of the overlay opens the "Direction/Distance" construction tool.
- Sketch-Info-Overlay: also shown while editing features with the Edit tool (Desktop
  Insert/UpdateFeature, Mobile UpdateFeature) - without falling back to the inline rendering on
  layouts that don't support the overlay.
- New user preference "Sketch-Info Anzeige" (Burger menu -> Einstellungen -> Benutzer Einstellungen)
  to control how the Sketch-Info-Overlay behaves: ``Standard`` (as before), ``Nicht anzeigen``
  (never show it) or ``Nur Snapping/Konstruktion`` (only show snapping/construction tool info).
  Admins can set a default via
  ``webgis.defaults["user.preferences.sketch-info-display-mode"] = "minimal";`` (``default``/``hidden``/``minimal``).

### Fixed

- site.overlay.css: not loaded corretly in portal pages, when app is behind a reverse proxy.

## 8.26.3402

### Added

- CMS DeployService: deployments can now define an optional ``services`` allow-list to restrict
  which services (ArcGIS Server, ImageServer, WMS, WMTS, ...) are actually included in the
  exported target XML. Services are matched by their url-name (folder name) or, for the rare
  case of duplicate folder names across different service types, by their full relative path.
  Services not listed are skipped during export. Leaving the list empty/unset keeps the previous
  behavior of exporting all services.

### Fixed

- TileService: `CreateImageUrlTemplate` dropped non-standard ports (e.g. `http://localhost:5001/...`)
  when building the `{s}` domain template for tile Urls served from multiple servers/aliases,
  since only the host name was used. The port is now kept whenever it isn't the scheme's
  standard port (80/443); for scheme-relative Urls (`//host:port/...`), where the actual
  scheme is unknown, an explicitly given port is always kept as-is.
- Styling: (MapBuilder Sidebar)
- Coordinates Tool: CSV export ("Koordinaten herunterladen") showed "Rechtswert" twice as column
  header instead of "Rechtswert" and "Hochwert" (Easting/Northing).
  [Issue #499](https://github.com/e-netze/webgis-community/issues/499)

## 8.26.3202

### Fixed

- Styling Bugs: image and background-size corrections:
  [Issue #498](https://github.com/e-netze/webgis-community/issues/498)

## 8.26.3201

### Added

- CSS Custom WebGIS Brand Properties (Variables)
  [Issue #473](https://github.com/e-netze/webgis-community/issues/473)
  [docs](https://docs.webgiscloud.com/en/webgis/config/css-styling/index.html)

  **!! Braking Change !!**
  This change may cause changes in existing stylings of the viewer!

- custom.js: added usability constant ``expandBasemapsOnAddServices`` to control whether the
  basemap group in the TOC stays expanded/collapsed when services are added to the map
  [docs](https://docs.webgiscloud.com/en/webgis/apps/viewer/customjs/usability.html#hintergrundkarten-basemaps)

- CMS Editing Commit Action: new ``Success Message`` property. It is shown in the viewer after a
  commit action was executed successfully (Insert/Update/Delete, regardless of Before/After timing).
  The message text may contain ``[FIELDNAME]`` placeholders that are resolved with the values of the
  current feature. By default the message is shown as a toast notification; prefixing it with
  ``dialog:`` shows it in a dialog instead.

- DataLinq Configuration:
  Added ``datalinq:ImageRequestWhiteList:0`` array to ``api.config``
  [docs](https://docs.webgiscloud.com/en/webgis/config/api/index.html#datalinq)

### Fixed

- MapMarkup: draw rectangle with distance/direction Tool
  [Issue #497](https://github.com/e-netze/webgis-community/issues/497)

## 8.26.3101

### Added

- DataLinq Update: 8.26.3101
  fixed/solved:
  [DataLinq Issue #49](https://github.com/e-netze/datalinq-community/issues/49)
  [DataLinq Issue #47](https://github.com/e-netze/datalinq-community/issues/47)

- WebGIS Help: 
  * Admin Pages in english (with switch to german)
  * User Manuel in user selected language (with switch en/de)

## 8.26.2804

### Added

- Esri Map Service Query Results with Dates: consider time-zone
  [Issue #484](https://github.com/e-netze/webgis-community/issues/484)

- Show Service and Layer Metadatalinks in Copyright & Info Section
  - custom.js: ``show_presentation_metadata_in_copyright``: ``true``;

- custom.js: added usability constants:
  - ``show_metadata_i_button_toc``: ``true``
  - ``show_link_button_in_toc``: ``true``  // custom-recommendation => ``webgis.usability.show_metadata_i_button_toc = webgis.isMobileDevice() !== true;``

- Metadata: CMS configurable popup dialog size
  [Issue #459](https://github.com/e-netze/webgis-community/issues/459)

### Fixed

- TilingService Bug & Improovments:
  [Issue #480](https://github.com/e-netze/webgis-community/issues/480)

## 8.26.2401

### Added

- Quicksearch: make ``minLength`` and ``debounceDelay`` configurable
  [Issue #469](https://github.com/e-netze/webgis-community/issues/469)

- Editing: Before/After Commit Actions
  sending HTTP GET/POST Request to a service before and/or after an insert/update/delete

- SOLR Search: Added placehoders ``{{roles}}`` and ``{{namespace-roles}}`` (EXPERIMENTAL, NOT SUPPORTED!)
  [Issue #481](https://github.com/e-netze/webgis-community/issues/481)

### Fixed

- Tool Coordinates: Remove all vertices
  [Issue 471](https://github.com/e-netze/webgis-community/issues/471)

- Measuring Tools: Change tool => UI is not updating sketch values
  [Issue #465](https://github.com/e-netze/webgis-community/issues/465)

- Tool Identify: Line/Polyselection not always works in desktop/professional layout
  [discussion #399](https://github.com/e-netze/webgis-community/discussions/399)

- Editing: save-and-continue-sketch not worked with desktop/professional layout

## 8.26.2201

### Added

- MapSeriesPrint: Added "Create One per Feature" Method.
  Increased Usability with creation descrtion and preview.
  [Issue #464](https://github.com/e-netze/webgis-community/issues/464)

- Endpoint Security (cache/clear) etc, ``<section name="security">``
  api.config [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#security)
  portal.config [docs](https://docs.webgiscloud.com/de/webgis/config/portal/index.html#abschnitt-security)

### Fixed

- Tool Profile: Can't download print PDF document
  [Issue #479](https://github.com/e-netze/webgis-community/issues/479)

## 8.26.1801

### Added

- TileCache Rendering Mode: ScaleDependentLayers (for printing cached MapServices)
  [Issue #458](https://github.com/e-netze/webgis-community/issues/458)

- Map Series Print: api.config - allow increase max intersection iterations
  [Issue #464](https://github.com/e-netze/webgis-community/issues/464)

### Fixed

## 8.26.1702

### Added

- GeoCodes: allow GeoCodes (UTMRef, etc) in Coordinates-Tool and Quick Search 
  [discussion #449](https://github.com/e-netze/webgis-community/discussions/449)
  [docs GeoCodes](https://docs.webgiscloud.com/de/webgis/annex/geocodes.html)
  [docs CoordsTool](https://docs.webgiscloud.com/de/webgis/extended_config/etc/xz.html#default-xml)
  [docs api.config](https://docs.webgiscloud.com/de/webgis/config/api/index.html#abschnitt-proj4-database-geocodes)

- DataLinq Upgrade: 8.26.1502

- Basic Authentication for SOLR search services
  [Issue #456](https://github.com/e-netze/webgis-community/issues/456)

### Fixed

- Bug: API Crashes on start, if DataLinq is not included in api.config

- Print: Error ``Service with url #service not found``
  [Issue #453](https://github.com/e-netze/webgis-community/issues/453)

- MapMarkup: Snapping not works with MapMarkup before zoom/pan
  [Issue #455](https://github.com/e-netze/webgis-community/issues/455)

- MapSeriesPrint: Save/Load failed, if series only had one page

- Bug: can't open side-by-side app in AppBuilder
  [Issue #457](https://github.com/e-netze/webgis-community/issues/457)

- Tooltip mass attribution tool added:
  [Issue #446](https://github.com/e-netze/webgis-community/issues/446)

- Ignore wrong/error elevation-values in GPX files
  [Issue #430](https://github.com/e-netze/webgis-community/issues/430)

- UI (wrapping Buttongroups)
  [Issue #454](https://github.com/e-netze/webgis-community/issues/454)

## 8.26.1402

### Added

- ResultTable: new sorting algorithm ``number_de``
  [dicussion #440](https://github.com/e-netze/webgis-community/discussions/440)

- WMTS: adding more exotic services
  [dicussion #447](https://github.com/e-netze/webgis-community/discussions/447)

- DataLinq: parameters of 1:n links from resulttable can be posted to internal datalinq instance (experimental)
  **api.config** => ``use-cache-token-for-one-2-n-links`` 
  [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#datalinq)

- Layout for Tablets (``portal/viewerlayouts/w1024.html``): Usability improvments
  TOC/Tooldialog on the left side, etc

- DataLinq Upgrade: 8.26.1402

### Fixed

- Bug: Print Measure Polygon calculate wrong circumference value
  [Issue #452](https://github.com/e-netze/webgis-community/issues/452)

## 8.26.1301

### Added

- Logging: User information logs (like no query found in this area, etc) will only logged
  in ``webgis-exceptions.log`` if LogLevel is ``Information``

### Fixed

- Bug: TokenRequiredError 
  [Issue #422](https://github.com/e-netze/webgis-community/issues/442)

- Bug: QueryResults 1:n - Linktype ``dialog`` also opens a new browser tab
  [Issue #443](https://github.com/e-netze/webgis-community/issues/443)

## 8.26.1203

### Added

- TimeFilter UI:
  * Switcher: **Point in time** / **Span of Time**
  * Show **All time-dependent services** option only if there is more than one time-dependent service in map 

- DataLinq Upgrade: 8.26.1201

### Fixed

- Linux/ContainerImages: Fixed problem with localization (Localization/DefaultCulture)
  [Issue #422](https://github.com/e-netze/webgis-community/issues/422)

- Timefilter: not applyed to print
  [Issue #438](https://github.com/e-netze/webgis-community/issues/438)

- QueryResult: show ``showQueryLayerNotVisbleNotification`` only once
  [Issue #439](https://github.com/e-netze/webgis-community/issues/439)

- MapSeriesPrint: German messages
  [Issue #436](https://github.com/e-netze/webgis-community/issues/436)

- Typos 
  [Issue #441](https://github.com/e-netze/webgis-community/issues/441)

## 8.26.1201

### Added

- ``api.config``:
  **Security:** Disable Antiforgery by configuration (not recommeneded!)
  [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#security)
  **Middleware:** Add XForwarded Middleware explicitly (if needed)
  [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#middleware)

## 8.26.1101

### Added

- ``appsettings.json``: DefaultCulture and ``/instance/_culture`` Endpoints
  [Issue #422](https://github.com/e-netze/webgis-community/issues/422)

- Appearence of DimLines and DimPolygins (MapMarkup) on PDFs (not yellow box and no EPSG Code)
  [Issue #434](https://github.com/e-netze/webgis-community/issues/434)

- Better error message, when parsing GPX/GeoJson uploaded files failed
  [Issue #430](https://github.com/e-netze/webgis-community/issues/430)

- Links in result table: Added ``datalinq_pdf_report`` as type in WebGIS-CMS to directly download DataLinq PDF Reports 

### Fixed

- Language can not set by user, whenn running WebGIS in Containers
  [Issue #421](https://github.com/e-netze/webgis-community/issues/421)

## 8.26.1001

### Added

- custom.js: set visibility for tools: ``webgis.usability.toolProperties['webgis.tools.serialization.savemap'] = { visibility: 'hidden' };``
  [dicussion #408](https://github.com/e-netze/webgis-community/discussions/408)

- api.config: tool section ``<add key="allow-anoymous-access" value="false" />``
  [dicussion #408](https://github.com/e-netze/webgis-community/discussions/408)
  [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#werkzeug-konfiguration)

- api.config: Tool MapMarkup - added key ``save-name-maxlength``
  [dicussion #204](https://github.com/e-netze/webgis-community/discussions/204)
  [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#werkzeug-mapmarkup)

### Fixed

- Security: Avoid 3DES (use AES) Algorithm
  [Issue #423](https://github.com/e-netze/webgis-community/issues/423)

  **Breaking Change**
  CMS Upload only works if both (WebGIS API and WebGIS CMS) have a version >= 8.26.1001.
  So you have to update WebGIS CMS an WebCMS API in one step.

- Datalinq: Environment variable (test/dev/prod) not applyed to connectionstring in WebGIS Datalinq Engines
  [DataLinq Issue #41](https://github.com/e-netze/datalinq-community/issues/41)

- Remove Query Result Button not works on quick search results with service-query-theme
  [Issue #426](https://github.com/e-netze/webgis-community/issues/426)

## 8.26.901

### Fixed

- Download GPX from measure/edit sketch not worked correctly

## 8.26.901

### Added

- Health Checks: added ``/health`` and ``/alive`` endpionts 
  [Issue #414](https://github.com/e-netze/webgis-community/issues/414)

### Fixed

- MapSeries Print: Works with WebMercator (and different display spatial reference)
  [discusson #401]()https://github.com/e-netze/webgis-community/discussions/401

- Undo Button: not (always) works in Mobile-Editing mode
  [discusson #403]()https://github.com/e-netze/webgis-community/discussions/403

## 8.26.802

### Added

- Editing: Added field type ``Date_DateOnly`` to show a DatePicker without a time (hour/minute) selector
  [Issue #409](https://github.com/e-netze/webgis-community/issues/409)

### Fixed

- Map Series Print: Check max iteration when creating map servies from features (Raster, Intersection, Along polyline)
  This avoid heavy CPU usage
  [discussion #402](https://github.com/e-netze/webgis-community/discussions/402)

- Custom Authentication via database role extension: Fixed Role/Roleparameter confusion
  [discussion #394](https://github.com/e-netze/webgis-community/discussions/394)

## 8.26.801

### Added

- QueryResults: config selection/highlight color and fillcolor in api.config
  [docs](https://docs.webgiscloud.com/de/webgis/config/api/index.html#abschnitt-query-results)
  [discussion #353](https://github.com/e-netze/webgis-community/discussions/353)

### Fixed

- MapMarkup: Donat polygons produced incorrect map-markup polygons
  [Issue #413](https://github.com/e-netze/webgis-community/issues/413)

- Usabliby: Markerinfo dock window is collapsed
  [Issue #412](https://github.com/e-netze/webgis-community/issues/412)

- MapMarkup: Wrong unit calculation m² => ar, ha
  [Issue #407](https://github.com/e-netze/webgis-community/issues/407)

## 8.26.501

### Added

- Sketch/Markup upload: allow ``.geojson`` extension
  [discussion #369](https://github.com/e-netze/webgis-community/discussions/369)

## 8.26.401

### Added

- SecurityConfig: added ``roleClaimType`` and ``roleClaimValueSeparator`` for AzureAD and OpenID Connect Authentication
  [docs](https://docs.webgiscloud.com/de/webgis/config/authentication/openid.html)

- CMS Upload: Increased min secret length to 32. With this realease both ``api`` and ``cms`` must be updated to at least version 8.26.401, otherwise cms upload will not work.

## 8.26.303

### Fixed

- CMS-Dockerfile: fixed typo ``WORKDIR /app#`` => ``WORKDIR /app``

## 8.26.302

### Added

- custom.js: add ``modify_event`` to custom tools to e.g. calculate world coordinates in a different coordinate system
  [docs](https://docs.webgiscloud.com/de/webgis/apps/viewer/customjs/customtools.html)

### Fixed

- Bug: Timefilter - UI not refreshed after adding or removing service to map
  [discussion #390](https://github.com/e-netze/webgis-community/discussions/390)

## 8.26.202

### Fixed

- Show Layername in legend for AGS-Raster layers
  [discussion #376](https://github.com/e-netze/webgis-community/discussions/376)

## 8.26.201

### Fixed

- Bug: dont show queries in detail search with only invisible query items
- Bug: DataLinq: Keep changes in documents after changing tabs

## 8.25.5101

### Added

- DateTimeFields: Added the possibility to set sorting algorithm for DateTime fields in CMS configuration
  Possible values:
  - `default`: Default sorting behavior (string based)
  - `date_dd_mm_yyyy`: Sort as date with format dd.MM.yyyy
  [discussion #379](https://github.com/e-netze/webgis-community/discussions/379)

### Fixed

- Bug: Remove-Filter, etc tools will not be shown in quicktools bar,
       if not quicktools are selected in map builder
