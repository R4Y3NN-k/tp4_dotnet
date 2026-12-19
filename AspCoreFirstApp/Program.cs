using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"La valeur « {value} » n'est pas valide pour {field}.");
    messages.SetValueIsInvalidAccessor(value => $"La valeur « {value} » n'est pas valide.");
    messages.SetValueMustBeANumberAccessor(field => $"Le champ {field} doit être un nombre.");
    messages.SetMissingBindRequiredValueAccessor(field => $"Le champ {field} est obligatoire.");
});
builder.Services.AddRazorPages();

// ---- Trois DbContext, trois bases ----
void Sql(DbContextOptionsBuilder options, string name)
{
    options.UseSqlServer(builder.Configuration.GetConnectionString(name));
    if (builder.Environment.IsDevelopment())
        options.EnableSensitiveDataLogging();
}
builder.Services.AddDbContext<CatalogDbContext>(o => Sql(o, "CatalogConnection"));
builder.Services.AddDbContext<RentalDbContext>(o => Sql(o, "RentalConnection"));
builder.Services.AddDbContext<AppIdentityDbContext>(o => Sql(o, "IdentityConnection"));

// ---- Repositories ----
// Q1 : GenericRepository<T> demande des DbContext. Les deux contextes métier sont exposés
// aussi sous le type de base DbContext ; le repository choisit celui qui contient T.
builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<CatalogDbContext>());
builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<RentalDbContext>());
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddSingleton<IReviewRepository, ReviewRepository>();   // client MongoDB thread-safe

// ---- Services ----
// Q5 : scoped, comme les DbContext dont ils dépendent (un singleton capturerait un contexte).
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();

// ---- Identity ----
builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();

builder.Services.Configure<IdentityOptions>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = false;
    o.User.RequireUniqueEmail = true;
});

// ---- MongoDB (avis) ----
ConventionRegistry.Register("camelCase", new ConventionPack { new CamelCaseElementNameConvention() }, _ => true);
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
    clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
    return new MongoClient(clientSettings);
});

var app = builder.Build();

// II.3 : rôles + compte admin (mot de passe lu dans User Secrets / variable d'environnement).
await IdentitySeeder.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Q7 : l'authentification (qui lit le cookie et remplit User) doit précéder l'autorisation.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.MapControllers();
app.MapRazorPages().WithStaticAssets();

app.Run();
