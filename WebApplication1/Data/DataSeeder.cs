using System.Text.Json;
using WebApplication1.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace WebApplication1.Data
{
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

    public class DataSeeder
    {
        public static async Task SeedMarcasEModelosAsync(ApplicationDbContext context, IWebHostEnvironment env)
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

                    bool isGroupHeader = rawTitle.Contains(" Models(") || rawTitle.Contains(" Models (");
                    if (isGroupHeader)
                        continue;

                    if (rawTitle.StartsWith("-"))
                        rawTitle = rawTitle.TrimStart('-').Trim();
                    if (rawTitle.StartsWith("–"))
                        rawTitle = rawTitle.TrimStart('–').Trim();

                    if (rawTitle.StartsWith("Other ", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (!marcaDb.Modelos.Any(m => m.Nome.Equals(rawTitle, StringComparison.OrdinalIgnoreCase)))
                    {
                        marcaDb.Modelos.Add(new Modelo { Nome = rawTitle });
                    }
                }

                if (marcaDb.Modelos.Count > 0)
                {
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

        public static async Task SeedTiposComunsAsync(ApplicationDbContext context)
        {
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

            await context.SaveChangesAsync();
        }
    }
}