# TP3 — Relations, Seed Data, deux DbContext et MongoDB

Suite du TP2 (dossier `tp2`, inchangé). Le TP3 est dans `tp3` et utilise ses **propres bases** :
`CinemaDbTP3`, `RentalDbTP3` (LocalDB) et `CinemaReviewsTP3` (MongoDB).

## Lancer le projet

```powershell
cd C:\Users\MSI\Desktop\tp3
dotnet tool restore
dotnet ef database update --context ApplicationDbContext --project AspCoreFirstApp
dotnet ef database update --context RentalDbContext --project AspCoreFirstApp
dotnet run --project AspCoreFirstApp
```

Avec deux contextes, `--context` est obligatoire pour toutes les commandes `dotnet ef`
(sinon : « More than one DbContext was found »).

## 1. Finalisation des bases

| Contexte | Base | Entités | Migrations |
|---|---|---|---|
| `ApplicationDbContext` (catalogue) | CinemaDbTP3 | Genre (clé `Guid`), Movie | `Migrations/Catalog` : CatalogV2, SeedCatalog |
| `RentalDbContext` (location, schéma `rental`) | RentalDbTP3 | MembershipType, Customer, Rental | `Migrations/Rental` : RentalV2, SeedRental |

- `Customer` n'a jamais été dans `ApplicationDbContext` dans notre TP2 : rien à supprimer côté catalogue.
- `MembershipType` ajouté ; `Customer` reçoit `Email`, `MembershipTypeId`, `MembershipType`, `Rentals`.
- `Rental.MovieId` est une **référence logique** vers une autre base : pas de navigation ni de clé étrangère.
- Le passage de `Genre.Id` de `int` (identity) à `Guid` ne peut pas se faire par `ALTER COLUMN` :
  l'historique de migrations repart donc de zéro (CatalogV2) dans une nouvelle base.

Relations (API Fluent) et `DeleteBehavior` choisis :

| Relation | DeleteBehavior | Pourquoi |
|---|---|---|
| Genre 1–N Movie | `Restrict` | on ne supprime pas un genre qui contient encore des films |
| MembershipType 1–N Customer | `Restrict` | un abonnement utilisé ne doit pas disparaître |
| Customer 1–N Rental | `Restrict` | supprimer un client ne doit pas effacer son historique de locations |

`Cascade` aurait supprimé silencieusement les lignes dépendantes ; `SetNull` est impossible car les clés
étrangères sont non nullables.

## 2. Clients : affichage et ajout (`CustomerController`, menu « Clients »)

`/Customer?mode=include` et `/Customer?mode=select` affichent nom, e-mail, abonnement et remise ; la page
affiche aussi le SQL des deux requêtes (`ToQueryString()`).

**Include** — charge les entités complètes :
```sql
SELECT [c].[Id], [c].[Email], [c].[MembershipTypeId], [c].[Name], [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

**Select vers `CustomerListItem`** — seulement les colonnes affichées :
```sql
SELECT [c].[Id], [c].[Name], [c].[Email], [m].[Name] AS [MembershipName], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

Ce qu'on remarque :
- les deux font **une seule requête** avec la même jointure (`INNER JOIN`, car `MembershipTypeId` est obligatoire) ;
- `Include` ramène **toutes** les colonnes des deux tables (dont `MembershipTypeId` et `m.Id`, inutiles ici) ;
  `Select` ne ramène que les 5 colonnes utiles : moins de données transférées et aucun objet entité construit.

Effet de `AsNoTracking()` : les entités lues ne sont pas enregistrées dans le *change tracker*
(la page affiche « 0 entité suivie »). Lecture plus rapide et moins de mémoire, mais un `SaveChanges()`
ne verrait aucune modification faite sur ces objets. C'est le bon choix pour une page en lecture seule.
Une projection `Select` vers un ViewModel n'est de toute façon jamais suivie, puisque ce n'est pas une entité.

**Ajout d'un client** (`/Customer/Create`) : liste déroulante des abonnements (`ViewBag.Memberships`,
`List<SelectListItem>`), `[Bind("Name,Email,MembershipTypeId")]` et `[ValidateAntiForgeryToken]`.

**ModelState et `ViewBag.Errors`** : `ModelState` collecte deux sortes d'erreurs.
- Les erreurs de **liaison** : texte saisi dans un champ numérique, par exemple « La valeur « abc »
  n'est pas valide pour Type d'abonnement ».
- Les erreurs de **validation** produites par les attributs `[Required]`, `[EmailAddress]` et `[StringLength]`.

Le code `ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)` aplatit toutes ces erreurs
en une liste de chaînes ; la vue les affiche dans un `<ul>` en haut du formulaire (même rôle que
`asp-validation-summary="All"`). Exemple obtenu en envoyant un nom vide, `pas-un-email` et `abc` :
- Le nom du client est obligatoire.
- L'adresse e-mail n'est pas valide.
- La valeur « abc » n'est pas valide pour Type d'abonnement.

(Le formulaire a `novalidate` et pas de validation jQuery, pour que ces erreurs viennent bien du serveur.)

## 3. Seed data (`HasData`)

- `Data/Seed/genres.json` : 3 genres avec des `Guid` fixes, copié dans `bin/` grâce au `<None Update=...>` du `.csproj`.
- `ApplicationDbContext` : genres lus depuis le JSON, plus Inception, Gladiator et Interstellar
  (l'erreur `var Science-fiction` du sujet devient `scienceFiction`, car un nom de variable ne peut pas contenir `-`).
- `RentalDbContext` : abonnements Standard (0 %), Premium (10 %) et Gold (20 %) ; clients Amal Ben Salah et Youssef Trabelsi.

Règles respectées :
- clés primaires explicites ;
- seulement les clés étrangères, jamais les navigations ;
- identifiants stables (pas de `Guid.NewGuid()`) ;
- chaque contexte sème ses propres tables.

Les données sont figées dans les migrations `SeedCatalog` et `SeedRental` (`InsertData`) : modifier le seed
puis relancer `migrations add` produira un `UpdateData` ou un `DeleteData`.

## 4. Gestion d'un film

**Ajout** (`/Movie/Create`) :
- la liste des genres vient d'`ApplicationDbContext` ;
- `[Required]` et `[StringLength(100, MinimumLength = 2)]` portent des messages en français ;
- `IsAvailable = true` est forcé côté serveur et n'apparaît pas dans le formulaire ;
- l'action a `[ValidateAntiForgeryToken]` et redirige vers Index ;
- la liste des films affiche le **nom** du genre grâce à `Include`.

Les messages de liaison par défaut (anglais) sont traduits dans `Program.cs` (`ModelBindingMessageProvider`).

**Location** (`RentalService`, action `POST /Movie/Rent/{id}`, bouton « Louer » visible seulement si
`IsAvailable`) : l'opération modifie **deux bases**. `SaveChanges` n'est transactionnel qu'à l'intérieur
d'un contexte : deux contextes, c'est deux connexions et deux transactions, donc l'opération n'est plus atomique.
Elle est sécurisée en trois temps :
1. **Concurrence optimiste** : `IsAvailable` est un *concurrency token*. EF génère
   `UPDATE [Movies] SET [IsAvailable] = 0 ... WHERE [Id] = @p1 AND [IsAvailable] = 1`. Si quelqu'un a loué
   entre-temps, aucune ligne n'est modifiée et l'appel lève `DbUpdateConcurrencyException`, d'où le message
   « Ce film vient d'être loué par quelqu'un d'autre ». Test réalisé : 4 locations simultanées du même film,
   une seule réussit.
2. Insertion de la ligne `Rental` dans RentalDb.
3. **Compensation** : si l'étape 2 échoue, on remet `IsAvailable = true` (la transaction 1 est déjà validée,
   on ne peut pas la *rollback*). L'erreur est journalisée et le message du service s'affiche dans la vue Details.

L'ordre est choisi pour que l'état intermédiaire soit **sûr** : un film marqué loué sans ligne de location
est rattrapable, alors qu'une location sur un film resté « disponible » permettrait une double location.
`/Rental` (création, retour) passe aussi par `RentalService`.

## 5. MongoDB : avis des clients

`ReviewService` (collection `reviews`) :
- `GetByMovieAsync` : `Find({ movieId })` trié par date ;
- `CreateAsync` : `InsertOne`. L'écriture d'un seul document est atomique sans transaction ;
- `GetRatingStatsAsync` : pipeline d'agrégation `$match` puis `$group` (`$avg` des notes, `$sum: 1`).
  Le calcul est fait par le serveur MongoDB.

`MovieController.Details` charge le film (SQL Server), puis ses avis et sa note moyenne (MongoDB) dans un
`MovieDetailsViewModel`, et affiche le formulaire « Donner un avis » (`POST /Movie/AddReview/{id}`).
Si MongoDB est arrêté, la fiche du film reste affichée avec un message d'avertissement.

Ce qui change avec MongoDB :

| | SQL Server + EF Core | MongoDB |
|---|---|---|
| Schéma | fixe, imposé par les migrations | libre : un avis peut avoir `spoiler`, `langue`... (`[BsonExtraElements]`) |
| Relations | clés étrangères, jointures, `Include` | aucune : `movieId` est une simple valeur, pas de jointure avec SQL |
| Transactions | `SaveChanges` transactionnel | atomicité par document ; multi-documents seulement en replica set |
| Migrations | `dotnet ef migrations` | aucune : base et collection créées au premier `InsertOne` |
| Outillage | SSMS / `sqlcmd`, `ToQueryString()` | `mongosh`, Compass, pipelines d'agrégation |
