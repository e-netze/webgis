# Security Report

## Overview

The security report is a page in the WebGIS API (`/SecurityReport`) that lists the security-relevant config keys of the API,
of the own webgis-portal and of further configured API/portal instances. Per key it shows the current value, default,
category, risk and a traffic light for an **internet** and an **intranet** installation; keys are grouped by topic and every
group gets an aggregated risk/status. Each instance may declare its installation profile, then only that column is shown.
The report is deliberately **independent of the subscriber login**, because the login is disabled on hardened internet
instances (`allow-subscriber-login=false`) - other instances are read remotely via an encrypted endpoint instead.

## Affected projects

| Project | Role |
|---------|------|
| `E.Standard.WebApp` | Shared report model and evaluation (rules, groups, profile, DTO, remote instance list); `EndpointAuthorizationAttribute` / middleware |
| `E.Standard.Security.Cryptography` | `CryptoPurposes.SecurityReport` for the encrypted data endpoint |
| `E.Standard.Api.App` | `ApiConfigKeys.SecurityReportInstances` |
| `webgis-api` | API rules, report page, data endpoint, remote client, startup log, subscriber 2FA overview |
| `webgis-portal` | Portal rules and its own data endpoint |
| `E.Standard.WebApp.Test` | `SecurityReportTests` (evaluation, grouping, profile, instance list, JSON roundtrip) |

## Key classes / files

| Class / file | Responsibility |
|--------------|----------------|
| `src/NetStandard/E.Standard.WebApp/Security/SecurityReportModels.cs` | Enums (`SecurityCategory`, `SecurityGroup`, `SecurityRisk`, `SecurityVerdict`, `SecurityStatus`, `SecurityProfile`), `SecurityProfileExtensions` (`security:instance-profile`), `SecurityRule`, `SecurityRuleContext`, `SecurityReportRow`, `SecurityReportGroup` |
| `.../Security/SecurityReportEvaluator.cs` | `SecurityReportEvaluator` (`Evaluate`, `BuildGroups`, `GroupRisk`) and `SecurityRuleChecks` (shared verdict helpers, secure-endpoint credential rule) |
| `.../Security/SecurityReportData.cs` | Transport DTO of the `securityreport/data` endpoint (instance type/name, version, login, profile, rows); System.Text.Json with enum names |
| `.../Security/SecurityReportRemoteInstance.cs` | Parses `security:report-instances` (`[name\|]url`, comma separated) |
| `src/NetCore/Web/Api/AppCode/Services/Security/SecurityReportRules.cs` | **Single place** for the API rules (key, default, category, group, risk, annex anchor, evaluator per profile) |
| `src/NetCore/Web/Portal/AppCode/Services/Security/PortalSecurityReportRules.cs` | Same for `portal.config` |
| `.../Api/AppCode/Services/Security/SecurityReportService.cs` | Evaluates the API rules (`CreateReport`), builds the DTO (`CreateData`), reads the remote instance list; secrets are never copied |
| `.../Api/AppCode/Services/Security/SecurityReport.cs` | View model: `SecurityReport` (API + remote instances + subscribers), `SecurityReportInstance` (rows, groups, profile, error) |
| `.../Api/AppCode/Services/Security/RemoteSecurityReportClient.cs` | Fetches own portal and remote instances: token, 10 s timeout, decrypt, error texts |
| `.../Api/AppCode/Services/Security/SecurityReportStartupService.cs` | `IHostedService`; logs high/medium findings of the shown profile(s) (category `WebGIS.Security.Audit`) |
| `.../Api/AppCode/Services/Security/SecurityReportTexts.cs` | German UI texts for enums/groups |
| `.../Api/AppCode/Services/Security/SubscriberSecurityOverviewService.cs` | Subscribers with 2FA status |
| `src/NetCore/Web/Api/Controllers/SecurityReportController.cs` | `Index` (page, parallel remote fetch), `Data` (encrypted DTO), access control |
| `src/NetCore/Web/Portal/Controllers/SecurityReportController.cs` | Portal `Data` endpoint (fail-closed, encrypted) |
| `.../Api/Views/SecurityReport/Index.cshtml`, `_Groups.cshtml` | Summary cards, one section per instance, grouped tables, columns per profile |
| `.../Api/Views/Subscribers/index.cshtml` | Admin tile with a bearer token linking to the report |

## Flow

Access to the page:

```mermaid
flowchart TD
    R[Request /SecurityReport] --> M{EndpointAuthorization: pwd / Basic / token / localhost}
    M -- denied --> X[401/403]
    M -- passed --> C{Credentials configured?}
    C -- yes --> V[Report]
    C -- no --> L{Direct local request without forwarded headers?}
    L -- yes --> V
    L -- no --> F[403 hint: configure secure-endpoint credentials]
```

Building the report with remote instances:

```mermaid
sequenceDiagram
    participant B as Browser
    participant A as API SecurityReportController
    participant S as SecurityReportService
    participant C as RemoteSecurityReportClient
    participant P as Portal / remote API
    B->>A: GET /SecurityReport
    A->>S: CreateReport (API rules, profile)
    par own portal and every report-instance
        A->>C: GetPortalReportAsync / GetReportAsync
        C->>P: GET {url}/securityreport/data?token=JWT (1 min, 10 s timeout)
        P->>P: EndpointAuthorization (pwd / Basic / token), fail-closed
        P-->>C: encrypted SecurityReportData (CryptoPurposes.SecurityReport)
        C->>C: decrypt, deserialize, BuildGroups
    end
    A-->>B: page: API section + one section per instance (or error)
```

Evaluation: each rule returns a verdict per profile (`Ok`, `Deviation`, `Hint`, `NotApplicable`). A `Deviation` becomes
**red** for risk *High*, **yellow** for *Medium* and a grey hint for *Low/Info*. Rules with `requiresLogin` are *not applicable*
when `allow-subscriber-login` is not `true`. A group's risk is the highest risk of its rules (`GroupRisk`, optional override per
group), its status the worst row status. With a profile set, only that column, its finding/open state and its log entries are used.

## Configuration

| Setting | Where | Default | Description |
|---------|-------|---------|-------------|
| `security:instance-profile` | `api.config`, `portal.config` | empty (both columns) | `internet` or `intranet`; unknown values count as empty |
| `security:report-instances` | `api.config` | empty | Further API/portal instances, comma separated `[Name\|]url` |
| `security:secure-endpoint-url-password` / `secure-endpoint-basicauth-*` | `api.config`, `portal.config` | empty | Access to the page and to `securityreport/data`; without them `data` is closed |
| `shared-crypto-keys-path` / `key.config` | all instances | - | Must be shared, otherwise token validation and decryption fail |

All other keys are the evaluated ones (see the annex table).

Admin docs: <https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-report>,
<https://docs.webgiscloud.com/en/webgis/annex/security.html#annex-security-keys>

## Design decisions

- **Profile per instance** (`security:instance-profile`) instead of a selector in the UI: each instance knows how it is
  operated, so the combined report of several instances stays compact. Without the key both columns are shown (no wrong profile).
  The DTO carries the profile, filtering happens in the view.
- **Own endpoint instead of the subscriber admin**, because the login may be disabled. Remote instances are read via
  `securityreport/data` instead of a login: request with a 1-minute bearer token for `EndpointAuthorizationBearerUsername`,
  response encrypted with the shared crypto keys - only instances with the same keys can read it.
- **Same rule engine everywhere**: models and evaluation live in `E.Standard.WebApp`, so API and portal produce the same DTO.
  The remote API sends only its API rules (no subscribers, no further instances - no recursion).
- **Fail-closed:** `EndpointAuthorizationMiddleware` lets `UrlPassword`/`Basic` pass when no credentials are configured
  (`"" == ""`). The page controller therefore rejects remote requests itself; the `Data` actions use their own attribute
  (action attribute wins over the controller attribute) without localhost access and deny if nothing is configured.
- Localhost means loopback/own address **and** no `X-Forwarded-*`/`Forwarded`/`X-Real-IP` header (reverse proxy on the same host).
- Rules in code, not in config: kept in sync with the docs table **manually**.
- Remote instances are fetched in parallel (portal first in the page), each with a 10 s timeout; a failing instance is shown as an error section, never breaks the page.

## Pitfalls / things to watch

- Changing a recommendation, risk, category or group in the annex table requires the same change in `SecurityReportRules` /
  `PortalSecurityReportRules` (and vice versa).
- The API sends a valid admin token to **every** URL in `security:report-instances`: only trusted (https) URLs.
- Version skew: an instance without `securityreport/data` answers `404` (shown as "version too old"); an unknown enum member from
  a newer version fails deserialization (shown as format error); a missing `Profile` shows both columns.
- A reverse proxy on the same host that sends **no** forwarded headers looks like loopback and would grant localhost access.
- Secrets/connection strings must stay `Secret = true` (shown as set / not set only, never part of the DTO value).
- The subscriber-admin tile creates a bearer token; without configured credentials a remote admin still gets the 403 hint.

## Extension points

- New key: add a rule in `SecurityReportRules` or `PortalSecurityReportRules` (with its `SecurityGroup`) and the matching row to
  the annex table. A new group needs a `SecurityGroup` member (order = display order) and a text in `SecurityReportTexts`;
  older instances then fail to deserialize reports containing it.
- UI text is hardcoded German (admin page, no l10n in v8); the audit log (`WebGIS.Security.Audit`) stays English.

## History

| Version | Change | Reference |
|---------|--------|-----------|
| 8.x | Security report page introduced | - |
| 8.26.4901 | Removed `ImpersonateUser`; leftover values are reported as legacy deviation | ebd661bf |
| 8.26.4901 | Entries grouped by topic with aggregated group risk/status | 8e3a6448 |
| 8.26.4901 | Portal rules, shared `E.Standard.WebApp` model, encrypted `securityreport/data` endpoint | c7c84ddb |
| 8.26.4901 | `security:instance-profile` shows only the relevant evaluation | 0a33115f |
| 8.26.4901 | Further API/portal instances via `security:report-instances`, API `data` endpoint | 112d7f89 |