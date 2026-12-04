# WPFW Portfolio API

Backend voor een portfoliosite. De API gebruikt .NET 10, ASP.NET Core-controllers, Entity Framework Core, SQL Server en ASP.NET Core Identity.

## Starten

Vereisten zijn de .NET 10 SDK en SQL Server Express op `localhost\SQLEXPRESS`. De connectionstring `PortfolioDatabase` staat in `appsettings.json` en gebruikt geïntegreerde Windows-aanmelding. Een andere lokale verbinding kun je instellen met de omgevingsvariabele `ConnectionStrings__PortfolioDatabase`. Voer de backendopdrachten uit vanuit `backend`.

```powershell
dotnet dev-certs https --trust
dotnet tool restore
dotnet tool run dotnet-ef database update
dotnet run
```

Open [Swagger UI](https://localhost:7043/swagger). De eerste migratie maakt `Projects` en `BlogPosts` aan. De migratie `AddPortfolioIdentity` voegt de Identity-tabellen en de rollen Gast, Editor en Admin toe aan dezelfde database. Bestaande projecten en blogposts blijven beschikbaar.

## Registreren en inloggen

1. Voer in Swagger `POST /api/auth/register` uit met de JSON-velden `email` en `password`. Kies zelf een wachtwoord van minimaal twaalf tekens met een hoofdletter, kleine letter, cijfer en speciaal teken. De API antwoordt met 201 en kent de rol Gast toe.
2. Gebruik dezelfde gegevens bij `POST /api/auth/login`. Bij succes geeft de API 200 en zet Identity een sessiecookie. Swagger stuurt de cookie bij volgende verzoeken automatisch mee via dezelfde HTTPS-origin. Gebruik voor meerdere accounts aparte browserprofielen of privévensters.
3. Maak voor een lokale demonstratie via registratie drie verschillende accounts aan. Laat één account Gast. Voer vanuit `backend` eenmalig de volgende opdrachten uit met de e-mailadressen van de andere twee accounts.

```powershell
dotnet run --no-launch-profile -- --set-role editor@example.test Editor
dotnet run --no-launch-profile -- --set-role admin@example.test Admin
```

De opdracht wijzigt de rol van een bestaand account in de ingestelde database. De nieuwe rol vervangt de vorige. Gebruik `Gast` om schrijfrechten in te trekken. Na een rolwijziging is de bestaande sessie ongeldig en moet de gebruiker opnieuw inloggen. Voor roltoekenning is lokale toegang tot de applicatie en database nodig.

## Toegang

- `GET` op `/api/projects` en `/api/blogposts`, met of zonder id, is publiek.
- `POST`, `PUT` en `DELETE` vereisen Editor of Admin. Een ontbrekende of ongeldige sessie geeft 401. Een geldige sessie met de rol Gast geeft 403.
- De cookie is `Secure`, `HttpOnly` en `SameSite=Strict`. De latere SPA kan onder dezelfde HTTPS-origin de login met JSON aanroepen en de browser de cookie laten meesturen.

## Testen

```powershell
dotnet test
dotnet test --collect "XPlat Code Coverage"
```

Het xUnit-project staat in `backend/tests/WpfwApi.Tests`. De HTTP-tests starten de echte API met Identity en gebruiken tijdelijke databases op `localhost\SQLEXPRESS`. De SQL Server-gebruiker moet databases kunnen aanmaken en verwijderen. De coverage-opdracht schrijft `coverage.cobertura.xml` in de testresultatenmap. De HTTP-scenario's controleren de routecontracten, de rolgrenzen en het effect van de schrijfacties op de opgeslagen gegevens.
