# TP4 — Architecture en couches, LINQ & Identity

Prérequis : SDK .NET 10, SQL Server LocalDB, MongoDB (optionnel, pour les avis).

```powershell
dotnet tool restore
dotnet dotnet-ef database update --project AspCoreFirstApp --context CatalogDbContext
dotnet dotnet-ef database update --project AspCoreFirstApp --context RentalDbContext
dotnet dotnet-ef database update --project AspCoreFirstApp --context AppIdentityDbContext
cd AspCoreFirstApp
dotnet user-secrets set "Admin:Password" "<mot de passe>"
dotnet run
```

Compte admin : `admin@movierental.local` (mot de passe dans les User Secrets, jamais dans le code).
