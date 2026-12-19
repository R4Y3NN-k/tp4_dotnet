# TP4 — Architecture en couches, LINQ & Identity

Suite du TP3. Projet ASP.NET Core MVC (.NET 10, EF Core 10) organisé en couches :
**Controller → Service → Repository → DbContext** (aucun contrôleur ne touche un DbContext).

Réponses aux questions 1 à 11 : [`Reponses_TP4.docx`](Reponses_TP4.docx).

## Bases utilisées

| Contexte | Base | Contenu |
|---|---|---|
| `CatalogDbContext` | `CinemaDbTP4` (LocalDB) | Genres, films |
| `RentalDbContext` | `RentalDbTP4` (LocalDB) | Abonnements, clients, locations |
| `AppIdentityDbContext` | `IdentityDbTP4` (LocalDB) | Tables `AspNet*` (utilisateurs, rôles) |
| MongoDB | `CinemaReviewsTP4` | Avis sur les films |

## Lancer le projet

```powershell
dotnet tool restore
dotnet dotnet-ef database update --project AspCoreFirstApp --context CatalogDbContext
dotnet dotnet-ef database update --project AspCoreFirstApp --context RentalDbContext
dotnet dotnet-ef database update --project AspCoreFirstApp --context AppIdentityDbContext
```

Mot de passe du compte admin (`admin@movierental.local`) : jamais dans le code ni dans `appsettings.json`.

```powershell
cd AspCoreFirstApp
dotnet user-secrets set "Admin:Password" "UnMotDePasse123"
dotnet run
```

(ou variable d'environnement `Admin__Password`). Les rôles `Admin` et `Customer` et le compte admin sont créés au démarrage.

## Organisation

- `Repositories/` : `IGenericRepository<T>` / `GenericRepository<T>` (choisit le contexte qui contient `T`), `MovieRepository`, `ReviewRepository` (MongoDB, hors générique).
- `Services/` : règles métier et requêtes LINQ (`MovieService`, `GenreService`, `RentalService`, `CustomerService`, `ReviewService`, `UserManagementService`).
- `Controllers/` : `Movie`, `Genre`, `Rental` (Louer, Mes locations), `Customer`, `UserManagement`, `LinqDemo` (requêtes 1 à 12 et SQL généré).
- `Areas/Identity/Pages/Account/Register` : inscription avec ville et création du client.

## Autorisations

- Liste et détail des films, liste des genres : anonymes.
- Créer / modifier / supprimer films et genres, clients, toutes les locations, utilisateurs, page LINQ : rôle **Admin**.
- Louer, Mes locations, détail d'une location (propriétaire uniquement), avis : utilisateur connecté.
