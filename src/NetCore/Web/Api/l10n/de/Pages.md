# layout: Layout
## home: Home
## login: Anmelden
## logout: Abmelden
## language: Sprache
## back: Zurück

# home: Startseite
## title: WebGIS API
## intro: Die Schnittstelle für interaktive WebGIS-Karten: REST-Dienste, JavaScript-API sowie die Verwaltung von API-Clients und Portalseiten.
## subscriber-title: Subscriber-Anmeldung
## subscriber-description: API-Clients und Portalseiten verwalten
## rest-title: REST API
## rest-description: Dienste, Karten und Abfragen über die REST-Schnittstelle erkunden
## jsapi-title: JavaScript API
## jsapi-description: Referenz der JavaScript-API (Dokumentation)

# forbidden: Zugriff verweigert
## title: Zugriff verweigert
## text: Der angemeldete Benutzer hat keine Berechtigung für diese Seite.
## username: Benutzername
## roles: Rollen
## claims: Claims
## logout: Abmelden

# unknown-subscriber: Unbekannter Subscriber
## title: Unbekannter Subscriber
## text: Die Subscriber-Id ist unbekannt. Bitte die Subscriber-Id in der application-security.json prüfen und einem bestehenden Subscriber zuordnen.

# rest-login: REST-Anmeldung
## title: REST-Anmeldung
## subtitle: Anmeldung mit den Zugangsdaten eines API-Clients
## client-id: Client-Id
## client-secret: Client-Secret
## submit: Anmelden

# error: Fehler
## title: WebGIS API Fehler
## subtitle: Bei der Anforderung ist ein Fehler aufgetreten:
## details: Details
## home: Zur Startseite

# list: Listen
## actions: Aktionen
## edit: Bearbeiten

# form: Formulare
## cancel: Abbrechen
## save: Speichern
## create: Erstellen
## update: Aktualisieren
## step-general: Allgemein
## step-security: Sicherheit
## step-creation: Erstellung
## created: Erstellt am (UTC)

# subscriber: Subscriber
## title: Subscriber
## greeting: Hallo, {0}
## section-admin: Administration
## admin-subscribers-title: Subscriber verwalten
## admin-subscribers-description: API-Subscriber anzeigen und bearbeiten
## section-database: Datenbank
## setup-title: Setup
## setup-description: Datenbank(en) einrichten oder Status prüfen
## migrate-title: Migration
## migrate-description: Datenbank(en) migrieren
## section-security: Sicherheit
## security-report-title: Security-Bericht
## security-report-description: Sicherheitsrelevante Einstellungen prüfen
## section-api-cache: API-Cache
## cache-clear-title: Cache leeren
## api-cache-clear-description: Den API-Cache leeren
## gc-title: Garbage Collection
## gc-description: Garbage Collector erzwingen
## section-portal-cache: Portal-Cache
## portal-cache-clear-description: Den Portal- und Benutzer-Cache leeren
## section-portal-diagnostics: Portal-Diagnose
## usercache-title: Benutzer-Cache
## usercache-description: Benutzer im Benutzer-Cache auflisten
## userkeys-title: Aktuelle Benutzerschlüssel
## userkeys-description: HMAC-Schlüssel und Rollen des aktuellen Benutzers anzeigen
## instance-info-title: Instanz-Info
## instance-info-description: Instanz-Informationen inklusive Request-Header
## section-tools: Werkzeuge
## clients-title: API-Clients
## clients-description: Eigene API-Clients verwalten
## portals-title: Portalseiten
## portals-description: Eigene Portalseiten verwalten

# admin-subscribers: Subscriber verwalten
## title: Subscriber verwalten
## username: Benutzername
## name: Name
## empty: Es sind keine Subscriber vorhanden.

# clients: API-Clients
## title: API-Clients
## name: Name
## referer: HTTP-Referer
## rest: REST
## mapbuilder: MapBuilder
## new: Neuer API-Client
## empty: Es sind noch keine API-Clients vorhanden.

# client-edit: API-Client bearbeiten
## title-new: Neuer API-Client
## title-update: API-Client bearbeiten
## client-name: Client-Name
## client-referer: Client-HTTP-Referer
## client-id: Client-Id
## client-secret: Client-Secret

# portals: Portalseiten
## title: Portalseiten
## id: Portal-Id
## name: Name
## open: Portal öffnen
## new: Neue Portalseite
## empty: Es sind noch keine Portalseiten vorhanden.

# portal-edit: Portalseite bearbeiten
## title-new: Neue Portalseite
## title-update: Portalseite bearbeiten
## id: Portal-Id
## name: Portal-Name
## description: Beschreibung
## heading: Überschrift
## heading-hint: Optional, wird auf der Portalseite statt "Karten" angezeigt.
## banner: Bannerbild
## banner-hint: jpg/jfif, png, gif oder webp, max. 2 MB. Verwendbar über die portal.css der Portalseite.
## banner-remove: Aktuelles Bannerbild entfernen
## users: Berechtigte Benutzer
## map-authors: Berechtigte Karten-Autoren
## content-authors: Berechtigte Inhalts-Autoren
## step-meta: Meta
## meta-tags: HTML-Meta-Tags
## owner: Besitzer

# subscriber-form: Subscriber-Formular
## username: Benutzername
## first-name: Vorname
## last-name: Nachname
## email: E-Mail
## current-password: Aktuelles Passwort
## password: Neues Passwort
## password-repeat: Passwort wiederholen

# register: Registrieren
## title: Neuen Subscriber registrieren
## step: Subscriber
## submit: Registrieren
## password-hint: Mindestens {0} Zeichen

# subscriber-edit: Subscriber bearbeiten
## title: Subscriber bearbeiten
## settings: Einstellungen
## save-settings: Einstellungen speichern
## password: Passwort ändern
## save-password: Passwort ändern
## mfa-reset: Zwei-Faktor-Authentifizierung zurücksetzen
## mfa-reset-confirm: Zwei-Faktor-Authentifizierung für diesen Subscriber zurücksetzen? Alle Sitzungen des Subscribers werden beendet.

# security-report: Security-Bericht
## title: Security-Bericht
## intro: Zeigt die sicherheitsrelevanten Einstellungen der api.config und der portal.config, nach Themen gruppiert, ihr Risiko und eine Bewertung für Internet- und Intranet-Installationen. Weitere Instanzen (z. B. Staging, Produktion) können über security:report-instances in der api.config eingebunden werden. Ist für eine Instanz ein Installationsprofil festgelegt ({0} = internet | intranet), wird nur die Bewertung für dieses Profil angezeigt. Die Einstellungen des Portals und weiterer Instanzen werden über einen geschützten, verschlüsselten Endpoint der jeweiligen Instanz gelesen (alle Instanzen müssen dieselben Crypto-Keys verwenden). Die Empfehlungen entsprechen der Tabelle "Übersicht aller sicherheitsrelevanten Schlüssel" im Security-Anhang der Admin-Dokumentation. Geheimnisse und Connection-Strings werden nur als gesetzt / nicht gesetzt angezeigt.
## docs-link: Security-Anhang öffnen
## docs-url: https://docs.webgiscloud.com/de/webgis/annex/security.html
## login-disabled: Der Subscriber-Login ist deaktiviert (allow-subscriber-login). Einstellungen, die nur den Login betreffen, werden als nicht relevant angezeigt.
## no-credentials: Es sind keine Secure-Endpoint-Zugangsdaten konfiguriert (security:secure-endpoint-url-password oder security:secure-endpoint-basicauth-*). Diese Seite ist daher nur direkt am Server (localhost) erreichbar.
## internet: Internet
## intranet: Intranet
## status-ok: OK
## status-warning: Abweichung (mittel)
## status-critical: Abweichung (hoch)
## status-hint: Hinweis
## status-na: Nicht relevant
## category-optout: Kompatibilitäts-Opt-out
## category-feature: Feature-Freischaltung
## category-tuning: Feinjustierung
## risk-high: Hoch
## risk-medium: Mittel
## risk-low: Niedrig
## risk-info: Info
## only-findings: Nur Abweichungen anzeigen
## settings: Einstellungen
## col-key: Schlüssel
## col-value: Aktueller Wert
## col-default: Standard
## col-category: Kategorie
## col-risk: Risiko
## col-docs: Doku
## set: gesetzt
## not-set: nicht gesetzt
## default: Standard
## annex: Anhang
## subscribers: Subscriber
## subscribers-error: Die Subscriber-Liste konnte nicht gelesen werden (siehe Log).
## subscribers-summary: {0} Subscriber, davon {1} mit Zwei-Faktor-Authentifizierung (2FA). Es werden nur Benutzernamen angezeigt.
## col-user: Benutzer
## col-role: Rolle
## col-mfa: 2FA
## col-mfa-required: 2FA erforderlich
## col-recovery: Verbleibende Recovery-Codes
## role-admin: Administrator
## role-subscriber: Subscriber
## mfa-enabled: Aktiv
## mfa-disabled: Nicht aktiv
## mfa-na: Nicht verfügbar
## yes: ja
## no: nein
## unavailable: Nicht verfügbar
## profile: Profil
## no-profile-short: Kein Installationsprofil festgelegt
## no-profile: Kein Installationsprofil festgelegt ({0} in der {1}). Es werden die Bewertungen für Internet und Intranet angezeigt.
## group-risk: Risiko des Themas
## keys-count: {0} Schlüssel
## group-authentication: Anmeldung & Registrierung
## group-sessions-cookies: Sitzungen & Cookies
## group-password-policy: Passwort-Richtlinie
## group-brute-force: Brute-Force-Schutz (Captcha/Lockout)
## group-admin-endpoints: Admin-Endpoints
## group-tls-csrf: TLS & CSRF
## group-embedding-header-auth: Einbettung & Header-Auth
## group-external-content: Externe Inhalte
## group-data-queries: Daten & Abfragen
## group-reverse-proxy: Reverse Proxy
## group-legacy: Altlasten