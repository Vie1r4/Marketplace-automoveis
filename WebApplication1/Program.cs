using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using WebApplication1.Models; // <-- O namespace dos teus Models (gerado pelo scaffold)

var builder = WebApplication.CreateBuilder(args);

// --- 1. Ligar a Base de Dados ---
// Vamos ler a connection string que o comando scaffold DEVERIA ter
// colocado no appsettings.json.
// Se não estiver lá, temos de a adicionar.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Diz ao C# para usar o DbContext que o scaffold gerou
builder.Services.AddDbContext<MarketplaceVeiculosContext>(options =>
    options.UseSqlServer(connectionString));


// --- 2. Configurar a Autenticação por Cookies ---
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";     // Página para onde são enviados se não estiverem logados
        options.LogoutPath = "/Account/Logout";   // Página de logout
        options.AccessDeniedPath = "/Home/AccessDenied"; // Página para onde vão se não tiverem permissão
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true; // Renova o cookie a cada visita
    });

// --- 3. Configurar as Regras de Autorização ---
builder.Services.AddAuthorization(options =>
{
    // Define "Regras" (Policies) que podemos usar nos Controladores
    options.AddPolicy("ApenasVendedores", policy =>
        policy.RequireClaim("TipoUtilizador", "Vendedor"));

    options.AddPolicy("ApenasCompradores", policy =>
        policy.RequireClaim("TipoUtilizador", "Comprador"));

    options.AddPolicy("ApenasAdmin", policy =>
        policy.RequireClaim("TipoUtilizador", "Admin"));
});


builder.Services.AddControllersWithViews();

var app = builder.Build();

// --- Configurar o HTTP request pipeline ---
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// --- 4. Ligar a Autenticação ---
// A ordem é MUITO importante:
// 1. Routing
// 2. Authentication (Quem és tu?)
// 3. Authorization (O que podes fazer?)
// 4. MapControllers
app.UseAuthentication(); // <-- Ligar a autenticação
app.UseAuthorization();  // <-- Ligar a autorização

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();