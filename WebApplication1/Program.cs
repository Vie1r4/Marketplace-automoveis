using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using WebApplication1.Models;
using WebApplication1.Data; // Importar o Seeder
using WebApplication1.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Configura��o da Base de Dados ---
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<MarketplaceVeiculosContext>(options =>
    options.UseSqlServer(connectionString));

// --- Configurao do Serviço de Email ---
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

// --- Configura��o da Autentica��o ---
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Home/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

// --- Configura��o da Autoriza��o (Regras) ---
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApenasVendedores", policy =>
        policy.RequireClaim("TipoUtilizador", "Vendedor"));
    options.AddPolicy("ApenasCompradores", policy =>
        policy.RequireClaim("TipoUtilizador", "Comprador"));
    options.AddPolicy("ApenasAdmin", policy =>
        policy.RequireClaim("TipoUtilizador", "Admin"));
});


builder.Services.AddControllersWithViews();

var app = builder.Build();

// --- EXECUTAR O SEEDER ---
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<MarketplaceVeiculosContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();

        // --- ALTERA��O AQUI ---
        // 1. Chama o Seeder de Tipos Comuns
        await DataSeeder.SeedTiposComunsAsync(context);

        // 2. Chama o Seeder de Marcas/Modelos (que usa o JSON)
        await DataSeeder.SeedMarcasEModelosAsync(context, env);
        // --- FIM DA ALTERA��O ---
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocorreu um erro ao 'semear' (seed) a Base de Dados.");
    }
}
// --- FIM DO SEEDER ---


// --- Configurar o HTTP request pipeline ---
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();