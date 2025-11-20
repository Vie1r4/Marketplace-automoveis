using System.Text.Json;
using WebApplication1.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace WebApplication1.Data
{
    // --- Moldes para ler o cars.json ---
    public class CarJsonModel
    {
        [JsonPropertyName("title")]
        public string BrandName { get; set; } = string.Empty;
        [JsonPropertyName("models")]
        public List<CarModelJson> Models { get; set; } = new List<CarModelJson>();
    }
    public class CarModelJson
    {
        [JsonPropertyName("title")]
        public string ModelName { get; set; } = string.Empty;
    }

    // --- O Semeador ---
    public class DataSeeder
    {
        // --- MÉTODO 1 (O que já tínhamos, para Marcas/Modelos) ---
        public static async Task SeedMarcasEModelosAsync(MarketplaceVeiculosContext context, IWebHostEnvironment env)
        {
            var jsonFilePath = Path.Combine(env.WebRootPath, "cars.json");
            if (!File.Exists(jsonFilePath))
            {
                Console.WriteLine("ERRO: Ficheiro wwwroot/cars.json não encontrado.");
                return;
            }

            var jsonText = await File.ReadAllTextAsync(jsonFilePath);
            var carList = JsonSerializer.Deserialize<List<CarJsonModel>>(jsonText);
            if (carList == null || carList.Count == 0)
            {
                Console.WriteLine("ERRO: Não foi possível ler os dados do cars.json.");
                return;
            }

            // Carregar marcas já existentes (com modelos) para evitar duplicados
            var marcasExistentes = await context.Marcas
                .Include(m => m.Modelos)
                .ToListAsync();

            var lookupMarcas = marcasExistentes
                .ToDictionary(m => m.Nome.Trim(), m => m, StringComparer.OrdinalIgnoreCase);

            var novasMarcas = new List<Marca>();
            foreach (var brand in carList)
            {
                var nomeMarca = (brand.BrandName ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(nomeMarca))
                    continue;

                // Verificar se a marca já existe na BD
                Marca? marcaDb;
                if (!lookupMarcas.TryGetValue(nomeMarca, out marcaDb))
                {
                    marcaDb = new Marca { Nome = nomeMarca };
                    lookupMarcas[nomeMarca] = marcaDb;
                    novasMarcas.Add(marcaDb);
                }


                foreach (var model in brand.Models)
                {
                    var rawTitle = model.ModelName?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(rawTitle))
                        continue;

                    // Ignorar apenas cabeçalhos de grupo (ex: "TL Models (3)")
                    bool isGroupHeader = rawTitle.Contains(" Models(") || rawTitle.Contains(" Models (");
                    if (isGroupHeader)
                        continue;

                    // Alguns títulos vêm como " - 3.2TL" -> remover o prefixo
                    if (rawTitle.StartsWith("-"))
                        rawTitle = rawTitle.TrimStart('-').Trim();
                    if (rawTitle.StartsWith("–")) // traço diferente, por segurança
                        rawTitle = rawTitle.TrimStart('–').Trim();

                    // Ignorar entradas muito genéricas como "Other Acura Models"
                    if (rawTitle.StartsWith("Other ", StringComparison.OrdinalIgnoreCase))
                        continue;

                    // Evitar duplicados dentro da mesma marca
                    if (!marcaDb.Modelos.Any(m => m.Nome.Equals(rawTitle, StringComparison.OrdinalIgnoreCase)))
                    {
                        marcaDb.Modelos.Add(new Modelo { Nome = rawTitle });
                    }
                }

                if (marcaDb.Modelos.Count > 0)
                {
                    // Ordenar modelos alfabeticamente para melhor UX
                    marcaDb.Modelos = marcaDb.Modelos
                        .OrderBy(m => m.Nome)
                        .ToList();
                }
            }

            if (novasMarcas.Count > 0)
            {
                await context.Marcas.AddRangeAsync(novasMarcas);
                await context.SaveChangesAsync();
                Console.WriteLine($"SUCESSO: {novasMarcas.Count} marcas e os seus modelos foram importados.");
            }
        }

        // --- MÉTODO 2 (NOVO! Para Combustíveis e Caixas) ---
        public static async Task SeedTiposComunsAsync(MarketplaceVeiculosContext context)
        {
            // 1. Semear Tipos de Caixa
            if (!await context.TipoCaixas.AnyAsync())
            {
                var tiposCaixa = new List<TipoCaixa>
                {
                    new TipoCaixa { Nome = "Manual" },
                    new TipoCaixa { Nome = "Automática" }
                };
                await context.TipoCaixas.AddRangeAsync(tiposCaixa);
                Console.WriteLine("SUCESSO: Tipos de Caixa importados.");
            }

            // 2. Semear Tipos de Combustível
            if (!await context.TipoCombustivels.AnyAsync())
            {
                var tiposCombustivel = new List<TipoCombustivel>
                {
                    new TipoCombustivel { Nome = "Gasolina" },
                    new TipoCombustivel { Nome = "Diesel" },
                    new TipoCombustivel { Nome = "Elétrico" },
                    new TipoCombustivel { Nome = "Híbrido (Gasolina)" },
                    new TipoCombustivel { Nome = "Híbrido (Diesel)" },
                    new TipoCombustivel { Nome = "GPL" }
                };
                await context.TipoCombustivels.AddRangeAsync(tiposCombustivel);
                Console.WriteLine("SUCESSO: Tipos de Combustível importados.");
            }

            // 3. Guardar as alterações (se houver alguma)
            await context.SaveChangesAsync();
        }
    }
}