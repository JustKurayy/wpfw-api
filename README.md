# WPFW Portfolio

React-portfoliosite met een ASP.NET Core API, Identity en SQL Server. De openbare site toont projecten en blogposts. Editors en Admins kunnen beide soorten inhoud beheren.

## Lokaal starten

Vereisten zijn de .NET 10 SDK, Node.js 22.12 of hoger binnen de 22-reeks (of Node.js 24 LTS), en SQL Server Express op `localhost\SQLEXPRESS`. De API gebruikt de connectionstring `PortfolioDatabase` uit `backend/appsettings.json` met geïntegreerde Windows-aanmelding. Stel `ConnectionStrings__PortfolioDatabase` in voor een afwijkende verbinding. De SQL Server-gebruiker moet voor de migraties en integratietests databases kunnen aanmaken.

Start vanuit de repository in een PowerShell-terminal:

```powershell
cd backend
$certDir = Join-Path $env:USERPROFILE '.aspnet/https'
New-Item -ItemType Directory -Force $certDir | Out-Null
dotnet dev-certs https --trust --export-path "$certDir/wpfw-localhost.pem" --format PEM --no-password
dotnet tool restore
dotnet tool run dotnet-ef database update
dotnet run --launch-profile https
```

De certificaatexport is eenmalig. De lokale privésleutel staat buiten de repository. De migraties maken de portfolio- en Identity-tabellen aan en voegen Gast, Editor en Admin toe. Bestaande inhoud blijft beschikbaar. Controleer de backend in [Swagger UI](https://localhost:7043/swagger).

Start in een tweede PowerShell-terminal vanuit de repository:

```powershell
cd frontend
npm ci
npm run dev
```

Open [WPFW Portfolio](https://localhost:5173). Laat beide terminals draaien. De database kan bij de eerste start leeg zijn. Voeg voor de demonstratie via een Editor- of Admin-account een project en een blogpost toe.

## Accounts en testrollen

Registreer drie verschillende lokale accounts via de website. Elk nieuw account begint als Gast. Ken daarna vanuit `backend` de gewenste rollen toe met de e-mailadressen van twee van die accounts:

```powershell
dotnet run --no-launch-profile -- --set-role editor@example.test Editor
dotnet run --no-launch-profile -- --set-role admin@example.test Admin
```

De rolopdracht gebruikt dezelfde database-instellingen als de API. Meld na een rolwijziging opnieuw aan. Voor verschillende sessies kun je aparte browserprofielen gebruiken. De Identity-wachtwoordregels vragen minimaal twaalf tekens, met een hoofdletter, kleine letter, cijfer en speciaal teken.

## Van React naar SQL Server

```text
React-pagina => fetch /api/... => Vite HTTPS-proxy
            => ASP.NET Core-controller => EF Core => SQL Server
```

- **Lezen.** De projectenpagina vraagt via `src/api/content.js` de lijst op met `GET /api/projects`. De projectencontroller leest met EF Core uit SQL Server. React zet het JSON-antwoord in state en toont de links naar de details.
- **Schrijven.** Het formulier stuurt bijvoorbeeld `POST /api/blogposts` met JSON. De browser stuurt de Identity-cookie mee. De API-authenticatie herkent de gebruiker, en de autorisatiepolicy controleert op Editor of Admin. ASP.NET Core valideert de invoer. EF Core bewaart de blogpost en de API stuurt 201 met het nieuwe item terug. React opent het detail en vraagt het opgeslagen item op.
- **Sessie.** `POST /api/auth/register` maakt een Gast-account aan. `POST /api/auth/login` zet de sessiecookie. Bij een paginaverversing leest React via `GET /api/auth/me` de huidige gebruiker en rollen of krijgt het 401. `POST /api/auth/logout` wist de sessiecookie. Bij schrijven betekent 401 dat aanmelding nodig is en 403 dat de rol onvoldoende rechten heeft.

## Cookies en deployment

In ontwikkeling vraagt de browser alles op via `https://localhost:5173`. Vite stuurt `/api` intern door naar `https://localhost:7043` en vertrouwt het geëxporteerde ontwikkelcertificaat. De browser houdt zo één origin. De Identity-cookie is `Secure`, `HttpOnly`, hostgebonden en `SameSite=Strict`. De frontend bewaart geen inloggegevens in browseropslag.

Serveer bij deployment de frontend en `/api` bij voorkeur via dezelfde HTTPS-origin en configureer de server om frontend-routes terug te laten vallen op `index.html`. Gebruik een geldig productiecertificaat en controleer cookie-instellingen, proxyheaders en Data Protection-sleutels. Voeg server-side CSRF-validatie toe voor cookiegebonden mutaties, bijvoorbeeld een antiforgerytoken dat React meestuurt als header. Bij afzonderlijke origins moeten de toegestane origins, credentials en het SameSite-beleid expliciet worden ingericht.

## Build en tests

Verkorte uitvoer van de lokale controle staat hieronder. Voer `npm run build` uit vanuit `frontend` en `dotnet test` vanuit `backend`. Het [xUnit-project](backend/tests/WpfwApi.Tests) gebruikt tijdelijke databases op `localhost\SQLEXPRESS` voor de HTTP-integratietests. De testgebruiker moet die databases kunnen aanmaken en verwijderen.

```text
npm run build
vite v8.4.1 building client environment for production...
✓ 28 modules transformed.
✓ built in 336ms

dotnet test
Passed!  - Failed:     0, Passed:    41, Skipped:     0, Total:    41
```
