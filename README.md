# WPFW Portfolio

React-portfoliosite met een ASP.NET Core API, Identity en SQL Server. Projecten en blogposts zijn publiek leesbaar. Editors en Admins kunnen beide soorten inhoud beheren.

## Lokaal met Docker Compose

Vereisten zijn Docker Desktop met Linux-containers en de .NET 10 SDK voor het ontwikkelcertificaat. Voer vanuit de repository uit:

```powershell
$certDir = Join-Path $env:USERPROFILE '.aspnet/https'
New-Item -ItemType Directory -Force $certDir | Out-Null
dotnet dev-certs https --trust --export-path "$certDir/wpfw-localhost.pem" --format PEM --no-password
Copy-Item .env.example .env
```

Vul in `.env` een sterk lokaal SQL-wachtwoord zonder dubbele aanhalingstekens in. Vul bij `WPFW_TLS_DIR` het absolute certificaatpad in met schuine strepen. De privésleutel blijft in je gebruikersmap. `.env` staat in `.gitignore`.

```powershell
docker compose up -d --wait db
docker compose build
docker compose run --rm api --migrate
docker compose up -d --wait
docker compose ps
```

Open [het portfolio](https://localhost:8443). Registreer een account via de website. Wijzig daarna de rol en meld opnieuw aan.

```powershell
docker compose exec api dotnet WpfwApi.dll --set-role editor@example.test Editor
docker compose exec api dotnet WpfwApi.dll --set-role admin@example.test Admin
```

Maak als Editor een project aan en bewaar de detail-URL. Gebruik `docker compose up -d --force-recreate --wait` en open opnieuw dezelfde URL. Het benoemde volume `portfolio-sql` bewaart de data. Bij `docker compose down` blijft het volume behouden.

## Zonder containers ontwikkelen

De API gebruikt standaard `localhost\SQLEXPRESS` met geïntegreerde Windows-aanmelding. Gebruik `ConnectionStrings__PortfolioDatabase` voor een afwijkende verbinding. Genereer voor Vite hetzelfde ontwikkelcertificaat als hierboven.

```powershell
cd backend
dotnet tool restore
dotnet tool run dotnet-ef database update
dotnet run --launch-profile https
```

De [Swagger UI](https://localhost:7043/swagger) beschrijft de API. Schrijfacties hebben een geldig antiforgery-token en de bijbehorende cookie nodig. Gebruik de React-frontend om deze acties uit te proberen. Start in een tweede terminal vanuit de repository:

```powershell
cd frontend
npm ci
npm run dev
```

Open [Vite](https://localhost:5173). Om testrollen te wijzigen gebruik je vanuit `backend` bijvoorbeeld `dotnet run --no-launch-profile -- --set-role editor@example.test Editor`.

## Architectuur en beveiliging

```text
Lokaal
Browser == HTTPS ==> web (Nginx + React)
                       | /api
                       v
                     api (ASP.NET Core + Identity) --> db (SQL Server) --> portfolio-sql

Azure
GitHub Actions -- tests en build --> ACR (portfolio-web en portfolio-api, tag = commit)
                                      | beide images
                                      v
Browser == HTTPS ==> web (publieke Container App)
                       | /api via het versleutelde interne netwerk
                       v
                     api (interne Container App) == SQL via TLS ==> Azure SQL Database
```

- **Eén publieke origin.** Nginx serveert de React-productiebuild, stuurt `/api` door en zorgt dat rechtstreeks openen van een detailpagina bij React Router uitkomt. De publieke ingress dwingt HTTPS af. Nginx gebruikt de interne servicenaam van de API. Azure Container Apps versleutelt het verkeer tussen de apps met peer-to-peer TLS.
- **Opslag buiten de applicatiecontainers.** Dezelfde SQL Server-provider en EF Core-migraties werken lokaal en op Azure SQL. Nieuwe revisies gebruiken dezelfde database. Lokaal bewaart het Compose-volume de data buiten de SQL Server-container.
- **Identity en CSRF.** Identity kent nieuw geregistreerde accounts de rol Gast toe en gebruikt een cookie met `Secure`, `HttpOnly` en `SameSite=Strict`. De API-client haalt bij schrijfacties een token op via `GET /api/security/csrf` en voegt `X-CSRF-TOKEN` toe. De API controleert het token en de antiforgery-cookie. De autorisatiepolicy geeft 401 zonder sessie of 403 bij onvoldoende rechten. Na een revisiewissel kan opnieuw aanmelden nodig zijn.

## Eerste Azure-inrichting

Gebruik één resource group. Controleer in je studentenabonnement vooraf de regio, rechten en het tegoed. Kies waar beschikbaar de [gratis Azure SQL-optie](https://learn.microsoft.com/azure/azure-sql/database/free-offer) en automatische pauze zodra het gratis tegoed is verbruikt. Een ACR Basic-registry kan kosten maken. Container Apps kan met een minimum van nul replica's terugschalen.

1. Maak een Azure Container Registry met Basic en RBAC-registrymachtigingen. Maak een Container Apps-omgeving van het type Workload Profiles. Gebruik het Consumption-profiel met per app minimaal 0 en maximaal 1 replica.
2. Schakel [peer-to-peer-encryptie](https://learn.microsoft.com/azure/container-apps/ingress-environment-configuration#peer-to-peer-encryption-in-the-azure-container-apps-environment) in op de omgeving. Maak twee Container Apps met een tijdelijke image op poort 8080, bijvoorbeeld `mcr.microsoft.com/dotnet/samples:aspnetapp`. Geef de API interne ingress op 8080 en de frontend externe ingress op 8080. Houd onveilig publiek HTTP-verkeer uitgeschakeld. Stel voor de frontend `API_UPSTREAM=http://<naam-van-de-api-app>` in. Stel voor de API `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` in.
3. Maak een beheerde Azure SQL Database. Voeg voor de migratie tijdelijk je publieke IP toe aan de SQL-firewall. De gekozen Consumption-omgeving geeft geen vaste uitgaande IP-lijst terug. Voor de demo staat toegang vanuit Azure-services aan. De API gebruikt een afzonderlijke databasegebruiker met `db_datareader` en `db_datawriter`. Stel in de API-app het secret `portfolio-db` in met de Azure SQL-connectionstring, inclusief `Encrypt=True;TrustServerCertificate=False`. Verwijs ernaar via de omgevingsvariabele `ConnectionStrings__PortfolioDatabase` met waarde `secretref:portfolio-db`.
4. Geef de apps via een managed identity de rol `AcrPull` op de registry. Selecteer de identiteit bij de registryconfiguratie van beide apps. Zie [managed identity voor image pull](https://learn.microsoft.com/azure/container-apps/managed-identity-image-pull).
5. Maak een tweede user-assigned managed identity voor GitHub Actions. Maak een federated credential met issuer `https://token.actions.githubusercontent.com` en audience `api://AzureADTokenExchange`. Het subject moet overeenkomen met de claim uit de Azure-loginlog van GitHub Actions. Voor deze repository is dat `repo:JustKurayy@113607093/wpfw-api@1434189238:ref:refs/heads/main`. Geef die identiteit `AcrPush` op ACR en `Container Apps Contributor` op de twee apps of op de resource group. Stel de repositoryvariabelen hieronder in.

| GitHub Actions-variabele | Waarde |
| --- | --- |
| `AZURE_CLIENT_ID` | Client-id van de GitHub managed identity |
| `AZURE_TENANT_ID` | Tenant-id van het Azure-abonnement |
| `AZURE_SUBSCRIPTION_ID` | Abonnements-id |
| `AZURE_RESOURCE_GROUP` | Resource group met de Container Apps |
| `AZURE_API_APP`, `AZURE_WEB_APP` | Namen van de twee Container Apps |
| `ACR_NAME`, `ACR_LOGIN_SERVER` | Registrynaam en loginserver uit het ACR-overzicht |

### Schema en testrollen

Voer de migraties uit vóór de eerste publicatie en bij schemawijzigingen vóór de bijbehorende appversie. Start lokaal een PowerShell-terminal met toegang tot Azure SQL:

```powershell
cd backend
$env:ConnectionStrings__PortfolioDatabase = Read-Host -MaskInput 'Azure SQL-connectionstring'
try {
    dotnet tool restore
    dotnet tool run dotnet-ef database update
} finally {
    $env:ConnectionStrings__PortfolioDatabase = $null
}
```

Verwijder na afloop de tijdelijke firewallregel voor je eigen IP. Registreer voor de live demonstratie accounts via de website. Wijzig daarna de testrollen via de console van de actieve API-revisie:

```text
dotnet WpfwApi.dll --set-role editor@example.test Editor
dotnet WpfwApi.dll --set-role admin@example.test Admin
```

### Publiceren en opnieuw publiceren

Open GitHub Actions en voer **Portfolio CI en publicatie** handmatig uit op `main` met `deploy` aangevinkt. `verify` draait de backendtests met tijdelijke SQL Server-databases en voert de React-build uit. `publish` bouwt pas daarna beide images en pusht ze naar ACR met de commit-SHA als tag. `deploy` wijzigt de Container Apps en controleert de website en publieke lijsten via HTTPS.

Controleer na de eerste publicatie registratie, login, logout en rollen. Probeer beide lijsten, detailpagina's en CRUD. Bewaar de runlink en de URL en titel van een project of blogpost. Commit en push daarna een kleine zichtbare tekstwijziging. Start dezelfde workflow opnieuw met `deploy` aangevinkt. Bewaar de link naar die tweede run en controleer live de aangepaste tekst en de bewaarde detail-URL.

## Tests

Voer `dotnet test backend/WpfwApi.slnx` uit vanuit de repository. De integratietests gebruiken standaard SQL Server Express. Stel `WPFW_TEST_SQL` in om een andere SQL Server te gebruiken. Het testaccount moet tijdelijke databases kunnen maken en verwijderen. Voer voor de frontend `npm run build` uit vanuit `frontend`.
