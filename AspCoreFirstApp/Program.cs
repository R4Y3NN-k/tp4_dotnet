using AspCoreFirstApp.Data;
using AspCoreFirstApp.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Messages de liaison en français (ex. liste « Choisir un genre » laissée vide pour un Guid).
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"La valeur « {value} » n'est pas valide pour {field}.");
    messages.SetValueIsInvalidAccessor(value => $"La valeur « {value} » n'est pas valide.");
    messages.SetValueMustBeANumberAccessor(field => $"Le champ {field} doit être un nombre.");
    messages.SetMissingBindRequiredValueAccessor(field => $"Le champ {field} est obligatoire.");
});

// I.4 : contexte du catalogue (Movie, Genre) -> base CinemaDb.
// Durée de vie "scoped" : une instance de contexte par requête HTTP.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
    // En développement, affiche aussi la valeur des paramètres dans le SQL journalisé
    // (catégorie "Microsoft.EntityFrameworkCore.Database.Command" dans appsettings.Development.json).
    if (builder.Environment.IsDevelopment())
        options.EnableSensitiveDataLogging();
});

// Partie avancée 1 : second contexte (Customer, Rental) -> autre base, RentalDb.
builder.Services.AddDbContext<RentalDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection2"));
    if (builder.Environment.IsDevelopment())
        options.EnableSensitiveDataLogging();
});

// Partie avancée 2 : MongoDB pour les avis clients.
// Pas de DbContext ni de migrations : un client MongoDB (thread-safe, donc singleton)
// et une collection de documents.
ConventionRegistry.Register("camelCase",
    new ConventionPack { new CamelCaseElementNameConvention() }, _ => true);
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
    // Échoue vite (au lieu de 30 s) si le serveur MongoDB n'est pas démarré.
    clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
    return new MongoClient(clientSettings);
});
builder.Services.AddSingleton<ReviewService>();

// TP3 : service de location (deux DbContext scoped -> service scoped).
builder.Services.AddScoped<RentalService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

// Routage conventionnel : HomeController, GenreController, RentalController,
// ReviewController et MovieCustomerController.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Routage par attributs ([Route], [HttpGet]...) utilisé par MovieController (TP1, Q4).
app.MapControllers();


app.Run();
