using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

// Garante que este namespace é o do teu projeto (ex: WebApplication1.Models)
namespace WebApplication1.Models;

public partial class MarketplaceVeiculosContext : DbContext
{
    public MarketplaceVeiculosContext(DbContextOptions<MarketplaceVeiculosContext> options)
        : base(options)
    {
    }

    // --- DBSETS (Nomes que o scaffold gerou) ---
    // Isto corrige os erros CS0246
    public virtual DbSet<Admin> Admins { get; set; }
    public virtual DbSet<Anuncio> Anuncios { get; set; }
    public virtual DbSet<Autenticado> Autenticados { get; set; }
    public virtual DbSet<AvaliacaoVendedor> AvaliacaoVendedors { get; set; }
    public virtual DbSet<Comprador> Compradors { get; set; }
    public virtual DbSet<Conversa> Conversas { get; set; }
    public virtual DbSet<Extra> Extras { get; set; }
    public virtual DbSet<Favorito> Favoritos { get; set; }
    public virtual DbSet<ImagemAnuncio> ImagemAnuncios { get; set; }
    public virtual DbSet<Marca> Marcas { get; set; }
    public virtual DbSet<Mensagem> Mensagems { get; set; }
    public virtual DbSet<Modelo> Modelos { get; set; }
    public virtual DbSet<TipoCaixa> TipoCaixas { get; set; }
    public virtual DbSet<TipoCombustivel> TipoCombustivels { get; set; }
    public virtual DbSet<Vendedor> Vendedors { get; set; }

    // --- ADIÇÕES MANUAIS PARA CORRIGIR OS ERROS ---
    // O scaffold falhou ao adicionar estes, por isso adicionamos manualmente
    // (Desde que tenhas os ficheiros AnuncioExtra.cs e LogAcoe.cs na pasta Models)
    public virtual DbSet<AnuncioExtra> AnuncioExtras { get; set; }
    public virtual DbSet<LogAcoe> LogAcoes { get; set; }
    public virtual DbSet<Propostum> Proposta { get; set; } // O teu erro de 'Proposta' desapareceu, mas garantimos que está cá


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Esta parte é gerada automaticamente pelo scaffold.
        // O teu ficheiro gerado pelo scaffold DEVE ter dezenas de linhas aqui.
        // Não apagues o que o scaffold gerou, apenas garante que os DbSets (acima)
        // estão todos declarados.

        // Se o teu OnModelCreating estiver vazio, cola as configurações que o scaffold gerou
        // (ou re-executa o comando scaffold e aplica apenas os DbSets acima).

        // Vamos garantir que as tabelas têm o nome correto
        modelBuilder.Entity<AnuncioExtra>(entity =>
        {
            entity.HasKey(e => new { e.AnuncioId, e.ExtraId });
            entity.ToTable("Anuncio_Extra");
        });

        modelBuilder.Entity<LogAcoe>(entity =>
        {
            entity.ToTable("LogAcoes");
        });

        modelBuilder.Entity<Propostum>(entity =>
        {
            entity.ToTable("Proposta");
        });

        // ... (Deixa o resto da configuração do scaffold que já cá estava) ...

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}