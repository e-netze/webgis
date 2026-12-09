# Rotating Security Keys

## Overview

WebGIS encrypts and signs values that are visible on the client (cookies, access tokens, encrypted
parameters) with the `DefaultPassword` from `keys.config`. Some of these results are persisted (saved maps,
portal content), so that key can never change. An optional `keys.rotation.config` adds replaceable keys
that are used for all **short-lived** (purpose-based) crypto, while persistent purposes stay bound to the
default key. Without the file, behavior is unchanged.

## Affected projects

| Project | Role |
|---------|------|
| `E.Standard.Security.Cryptography` | File model, key ring, key selection per purpose in `CryptoImpl`, JWT key rotation, startup check |
| `webgis-api` | `/cache/reloadkeys` endpoint, message-queue propagation, `rk_hash` in instance info |
| `webgis-portal` | `/cache/reloadkeys[?reloadApi=true]`, message-queue propagation, key comparison with the API on the info page |
| `webgis-cms` | `/admin/reloadkeys`, `rk_hash` in instance info |
| `E.Standard.WebGIS.Core` | `rk_hash` / `rk_is_compatible` in `ApiInfoDTO` / `PortalInfoDTO` |
| `webgis.deploy` | Creates/edits the file (`--keys-rotation-*`) and copies it with every deployment |
| `E.Standard.WebApp.Test` | `RotatingKeysTests` |

## Key classes / files

| Class / file | Responsibility |
|--------------|----------------|
| `RotationKeysModel` (`src/NetStandard/E.Standard.Security.Cryptography/Models/RotationKeysModel.cs`) | JSON model of the file: `Keys` with `Id`, `Key`, `Status` (`active`/`accepted`), `Created` |
| `RotationKeysFile` (`.../Services/RotationKeysFile.cs`) | Read/write (pseudo-encrypted), validate, `CreateKey`, `Load(directory)`; `FileName = keys.rotation.config` |
| `RotatingKeySet` (`.../Services/RotatingKeySet.cs`) | Immutable snapshot: keys (active first), `Active`, `Fingerprint`, `Candidates()` |
| `IRotatingKeyRing` / `RotatingKeyRing` (`.../Abstractions/IRotatingKeyRing.cs`, `.../Services/RotatingKeyRing.cs`) | Singleton holding the current snapshot; `Reload()` swaps it atomically |
| `RotatingKeyRingStartupCheck` (`.../Services/RotatingKeyRingStartupCheck.cs`) | Hosted service that resolves the ring at startup, so an invalid file stops the app |
| `RotatingCryptoPurposes` (`.../RotatingCryptoPurposes.cs`) | Opt-out list of persistent purposes that never rotate |
| `CryptoImpl.KeyMaterials()` (`.../CryptoImpl.cs`) | Selects the input key materials per purpose (first encrypts/signs, all decrypt/verify) |
| `JwtAccessTokenService` (`.../Services/JwtAccessTokenService.cs`) | Signs with the first key, validates via `IssuerSigningKeyResolver` with all keys |
| `AddCrytpographyService` (`.../Extensions/DependencyInjection/ServiceCollectionExtensions.cs`) | Registers ring and startup check |
| `CacheController.ReloadKeys` (`src/NetCore/Web/Api/Controllers/CacheController.cs`, `src/NetCore/Web/Portal/Controllers/CacheController.cs`) | Reload endpoints, enqueue `reloadkeys:` |
| `AdminController.ReloadKeys` (`src/NetCore/Web/Cms/Controllers/AdminController.cs`) | CMS reload endpoint |
| `MessageQueueWorkerService` (`src/NetCore/Web/Api/AppCode/Services/Worker/`, `src/NetCore/Web/Portal/AppCode/Services/Worker/`) | Handles `reloadkeys:` on other cluster instances |
| `RotationKeysService` (`src/NetCore/Console/webgis.deploy/Services/RotationKeysService.cs`) | `Create`, `Add`, `Activate`, `Remove`, `List`, `CopyTo` |
| `RotatingKeysTests` (`src/NetStandard/E.Standard.WebApp.Test/Security/RotatingKeysTests.cs`) | Behavior with no file, accepted-only, active, removal, invalid file, JWT |

## Flow

Key selection for a crypto operation:

```mermaid
flowchart TD
    A[Encrypt/Sign or Decrypt/Verify with purpose] --> B{Purpose persistent?}
    B -- yes --> D[DefaultPassword only]
    B -- no --> C{keys.rotation.config has keys?}
    C -- no --> D
    C -- yes --> E{Active key?}
    E -- no --> F[DefaultPassword first, file keys accepted]
    E -- yes --> G[Active key first, other file keys accepted, no DefaultPassword]
```

Distribution and reload:

```mermaid
sequenceDiagram
    participant Admin
    participant Deploy as webgis.deploy
    participant Portal
    participant API
    participant MQ as Message queue
    Admin->>Deploy: --keys-rotation-add / -activate / -remove
    Deploy->>Deploy: write _deploy_repository/keys.rotation.config
    Deploy-->>Portal: copy to security/keys (deploy or --target)
    Admin->>Portal: /cache/reloadkeys?reloadApi=true
    Portal->>API: /cache/reloadkeys (token signed with old keys)
    API->>API: Reload()
    API->>MQ: reloadkeys:
    API-->>Portal: success, rk_hash
    Portal->>Portal: Reload()
    Portal->>MQ: reloadkeys:
    MQ-->>API: other instances Reload()
```

## Configuration

| Setting | Where | Default | Description |
|---------|-------|---------|-------------|
| `keys.rotation.config` | Keys directory (`webgis-repository/security/keys` or `shared-crypto-keys-path`) | absent | Rotating keys; absent = previous behavior |
| `secure-endpoint-url-password`, `secure-endpoint-basicauth-*` | `api.config` / `portal.config`, section `security` | none | Required for `/cache/reloadkeys`; without credentials the endpoint is blocked |

User docs: https://docs.webgiscloud.com/en/webgis/config/hardening/index.html#hardening-rotation-keys,
step-by-step guide for operators: https://docs.webgiscloud.com/en/webgis/annex/rotating-keys.html#annex-rotating-keys

## Design decisions

- **Opt-out list of persistent purposes** instead of opt-in: new purposes rotate by default; only
  `CustomServiceConnection`, `PortalContentImage`, `VisFilterSignature`, `DynamicContentSignature` stay on the default key.
- **Two states (`accepted`/`active`)** so new keys can be distributed to all instances before anyone encrypts with them
  (no downtime). Removing an old key is an explicit admin step (e.g. one week later).
- **No DefaultPassword fallback once a key is active**: rotation exists because the default key may be known;
  a fallback would keep it usable. Losing existing cookies when activating is accepted.
- **Try all keys on decrypt, no key id prefix** in ciphertext/signatures: no format change, no breaking change.
- **Separate file** instead of extending `keys.config`: `keys.config` stays untouched; the file is generated by
  `webgis.deploy` (pseudo-encrypted, not for hand edits).
- **Explicit reload endpoints** (plus restart) instead of a file watcher; the Portal can reload the API first,
  creating its token before its own reload so the API still accepts it.
- **Fingerprint** is a hash of ids/status only, never of key material, so it can be shown in instance info.
- Not touched: `*Default*` methods, static helpers, cookie password, custom passwords, DataLinq passwords.

## Pitfalls / things to watch

- All instances that exchange encrypted data (API, Portal, CMS, other instances of the organization for CMS upload)
  need the **same** file; compare `rk_hash` via `/instance/info` (hashes are only returned with a valid
  `token`, e.g. via the "Portal Info" tile on the API subscriber page; anonymous callers only get `rk_is_compatible`).
- An invalid file throws at startup; `Reload()` throws and keeps the old snapshot. `RotationKeysFile.Read` wraps
  decrypt/parse errors in an `InvalidOperationException` naming the file, so admins see what is broken.
- A leaked `DefaultPassword` still exposes persisted values - rotation only protects short-lived ones.
- Adding a purpose whose result is persisted requires adding it to `RotatingCryptoPurposes`, otherwise stored
  values break after the next rotation.
- JWT HS256 needs keys of at least 32 bytes; file keys are derived via HKDF (`webgis-jwt`), the default key is used raw.
- `CryptoServiceOptions.LoadOrCreate` loads only the first existing `keys.config` (configured shared path first, then
  `<app>/_config` on Windows, see `PrependToDefaultConfigPaths`); its directory is the keys directory, and there
  `keys.rotation.config` is searched. Differing further `keys.config` files are ignored with a startup warning.
- Test with `dotnet test --filter "FullyQualifiedName~RotatingKeysTests|FullyQualifiedName~KeysConfigLoadTests"`.

## Extension points (optional)

- New persistent purpose: add it to `RotatingCryptoPurposes`.

## History

| Version | Change | Reference |
|---------|--------|-----------|
| `8.26.4904` | Introduced rotating security keys (`keys.rotation.config`), reload endpoints, `webgis.deploy` commands | `3d600b6d` |
