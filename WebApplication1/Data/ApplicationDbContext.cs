using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data
{
    /// <summary>
    /// Contexto único de base de dados - inclui Identity e todas as tabelas do marketplace
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Tabelas do Marketplace
        public virtual DbSet<Admin> Admins { get; set; }
        public virtual DbSet<Anuncio> Anuncios { get; set; }
        public virtual DbSet<Autenticado> Autenticados { get; set; }
        public virtual DbSet<AvaliacaoVendedor> AvaliacaoVendedors { get; set; }
        public virtual DbSet<Comprador> Compradors { get; set; }
        public virtual DbSet<Conversa> Conversas { get; set; }
        public virtual DbSet<Extra> Extras { get; set; }
        public virtual DbSet<Favorito> Favoritos { get; set; }
        public virtual DbSet<ImagemAnuncio> ImagemAnuncios { get; set; }
        public virtual DbSet<LogAco> LogAcoes { get; set; }
        public virtual DbSet<Marca> Marcas { get; set; }
        public virtual DbSet<Mensagem> Mensagems { get; set; }
        public virtual DbSet<Modelo> Modelos { get; set; }
        public virtual DbSet<Propostum> Proposta { get; set; }
        public virtual DbSet<TipoCaixa> TipoCaixas { get; set; }
        public virtual DbSet<TipoCombustivel> TipoCombustivels { get; set; }
        public virtual DbSet<Vendedor> Vendedors { get; set; }
        public virtual DbSet<UserMapping> UserMappings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Usar QuerySplittingBehavior para evitar queries gigantes
            modelBuilder.Entity<Anuncio>()
                .Navigation(a => a.ImagemAnuncios)
                .EnableLazyLoading();
            
            // Configurações das entidades do Marketplace
            modelBuilder.Entity<Admin>(entity =>
            {
                entity.HasKey(e => e.AdminId).HasName("PK__Admin__719FE4E8104A6A5C");
                entity.Property(e => e.AdminId).ValueGeneratedNever();
                entity.Property(e => e.NivelAcesso).HasDefaultValue(1);
                entity.HasOne(d => d.AdminNavigation).WithOne(p => p.Admin).HasConstraintName("FK__Admin__AdminID__4AB81AF0");
            });

            modelBuilder.Entity<Anuncio>(entity =>
            {
                entity.HasKey(e => e.AnuncioId).HasName("PK__Anuncio__155DE72CA3601F15");
                entity.Property(e => e.AceitaRetoma).HasDefaultValue(false);
                entity.Property(e => e.ContadorVisitas).HasDefaultValue(0);
                entity.Property(e => e.DataPublicacao).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.EstadoAnuncio).HasDefaultValue("Pendente");
                entity.Property(e => e.GarantiaMeses).HasDefaultValue(0);
                entity.Property(e => e.Visibilidade).HasDefaultValue(true);

                entity.HasOne(d => d.Modelo).WithMany(p => p.Anuncios)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Anuncio__ModeloI__5DCAEF64");

                entity.HasOne(d => d.TipoCaixa).WithMany(p => p.Anuncios).HasConstraintName("FK__Anuncio__TipoCai__5FB337D6");

                entity.HasOne(d => d.TipoCombustivel).WithMany(p => p.Anuncios)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Anuncio__TipoCom__5EBF139D");

                entity.HasOne(d => d.Vendedor).WithMany(p => p.Anuncios)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Anuncio__Vendedo__5CD6CB2B");

                entity.HasMany(d => d.Extras).WithMany(p => p.Anuncios)
                    .UsingEntity<Dictionary<string, object>>(
                        "AnuncioExtra",
                        r => r.HasOne<Extra>().WithMany()
                            .HasForeignKey("ExtraId")
                            .HasConstraintName("FK__Anuncio_E__Extra__6A30C649"),
                        l => l.HasOne<Anuncio>().WithMany()
                            .HasForeignKey("AnuncioId")
                            .HasConstraintName("FK__Anuncio_E__Anunc__693CA210"),
                        j =>
                        {
                            j.HasKey("AnuncioId", "ExtraId").HasName("PK__Anuncio___7842DDACB72B953B");
                            j.ToTable("Anuncio_Extra");
                            j.IndexerProperty<int>("AnuncioId").HasColumnName("AnuncioID");
                            j.IndexerProperty<int>("ExtraId").HasColumnName("ExtraID");
                        });
            });

            modelBuilder.Entity<Autenticado>(entity =>
            {
                entity.HasKey(e => e.AuthId).HasName("PK__Autentic__12C15D338C1811F0");
                entity.Property(e => e.DataRegisto).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.EstadoConta).HasDefaultValue("Ativo");
            });

            modelBuilder.Entity<AvaliacaoVendedor>(entity =>
            {
                entity.HasKey(e => e.AvaliacaoId).HasName("PK__Avaliaca__FC95FF3878D1B1B8");
                entity.Property(e => e.DataAvaliacao).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.Anuncio).WithMany(p => p.AvaliacaoVendedors)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FK__Avaliacao__Anunc__7D439ABD");

                entity.HasOne(d => d.Comprador).WithMany(p => p.AvaliacaoVendedors)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Avaliacao__Compr__7C4F7684");

                entity.HasOne(d => d.Vendedor).WithMany(p => p.AvaliacaoVendedors).HasConstraintName("FK__Avaliacao__Vende__7B5B524B");
            });

            modelBuilder.Entity<Comprador>(entity =>
            {
                entity.HasKey(e => e.CompradorId).HasName("PK__Comprado__E521A8ADDA3564F6");
                entity.HasIndex(e => e.Nif, "UQ_Comprador_NIF_NaoNulo")
                    .IsUnique()
                    .HasFilter("([NIF] IS NOT NULL)");
                entity.Property(e => e.CompradorId).ValueGeneratedNever();
                entity.HasOne(d => d.CompradorNavigation).WithOne(p => p.Comprador).HasConstraintName("FK__Comprador__Compr__52593CB8");
            });

            modelBuilder.Entity<Conversa>(entity =>
            {
                entity.HasKey(e => e.ConversaId).HasName("PK__Conversa__2AAA352477674DC3");
                entity.Property(e => e.DataInicio).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.Anuncio).WithMany(p => p.Conversas)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Conversa__Anunci__01142BA1");

                entity.HasOne(d => d.Comprador).WithMany(p => p.Conversas)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Conversa__Compra__02084FDA");

                entity.HasOne(d => d.Vendedor).WithMany(p => p.Conversas)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Conversa__Vended__02FC7413");
            });

            modelBuilder.Entity<Extra>(entity =>
            {
                entity.HasKey(e => e.ExtraId).HasName("PK__Extra__D1F3A8071D251F0E");
            });

            modelBuilder.Entity<Favorito>(entity =>
            {
                entity.HasKey(e => e.FavoritoId).HasName("PK__Favorito__CFF71185EC363FB1");
                entity.Property(e => e.DataAdicionado).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.Anuncio).WithMany(p => p.Favoritos).HasConstraintName("FK__Favorito__Anunci__76969D2E");
                entity.HasOne(d => d.Comprador).WithMany(p => p.Favoritos).HasConstraintName("FK__Favorito__Compra__75A278F5");
            });

            modelBuilder.Entity<ImagemAnuncio>(entity =>
            {
                entity.HasKey(e => e.ImagemId).HasName("PK__ImagemAn__0CBF2ACEF63EB314");
                entity.Property(e => e.Ordem).HasDefaultValue(0);
                entity.HasOne(d => d.Anuncio).WithMany(p => p.ImagemAnuncios).HasConstraintName("FK__ImagemAnu__Anunc__6383C8BA");
            });

            modelBuilder.Entity<LogAco>(entity =>
            {
                entity.HasKey(e => e.LogId).HasName("PK__LogAcoes__5E5499A89A0A960A");
                entity.Property(e => e.Timestamp).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.Auth).WithMany(p => p.LogAcos)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FK__LogAcoes__AuthID__0D7A0286");
            });

            modelBuilder.Entity<Marca>(entity =>
            {
                entity.HasKey(e => e.MarcaId).HasName("PK__Marca__D5B1CDEB01257229");
            });

            modelBuilder.Entity<Mensagem>(entity =>
            {
                entity.HasKey(e => e.MensagemId).HasName("PK__Mensagem__7C0322E6EDA04538");
                entity.Property(e => e.DataEnvio).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.Lida).HasDefaultValue(false);
                entity.HasOne(d => d.Conversa).WithMany(p => p.Mensagems).HasConstraintName("FK__Mensagem__Conver__07C12930");
                entity.HasOne(d => d.Destinatario).WithMany(p => p.MensagemDestinatarios)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Mensagem__Destin__09A971A2");
                entity.HasOne(d => d.Remetente).WithMany(p => p.MensagemRemetentes)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Mensagem__Remete__08B54D69");
            });

            modelBuilder.Entity<Modelo>(entity =>
            {
                entity.HasKey(e => e.ModeloId).HasName("PK__Modelo__FA6052BA224D9132");
                entity.HasOne(d => d.Marca).WithMany(p => p.Modelos).HasConstraintName("FK__Modelo__MarcaID__3A81B327");
            });

            modelBuilder.Entity<Propostum>(entity =>
            {
                entity.HasKey(e => e.PropostaId).HasName("PK__Proposta__3851A0535AB18FA1");
                entity.Property(e => e.DataProposta).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.EstadoProposta).HasDefaultValue("Pendente");
                entity.HasOne(d => d.Anuncio).WithMany(p => p.Proposta)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Proposta__Anunci__6FE99F9F");
                entity.HasOne(d => d.Comprador).WithMany(p => p.Proposta)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Proposta__Compra__70DDC3D8");
            });

            modelBuilder.Entity<TipoCaixa>(entity =>
            {
                entity.HasKey(e => e.TipoCaixaId).HasName("PK__TipoCaix__C0CF5B9DAA6EEDD6");
            });

            modelBuilder.Entity<TipoCombustivel>(entity =>
            {
                entity.HasKey(e => e.TipoCombustivelId).HasName("PK__TipoComb__61B0A8634F780548");
            });

            modelBuilder.Entity<Vendedor>(entity =>
            {
                entity.HasKey(e => e.VendedorId).HasName("PK__Vendedor__2033EECC6B22A9B1");
                entity.HasIndex(e => e.Nif, "UQ_Vendedor_NIF_NaoNulo")
                    .IsUnique()
                    .HasFilter("([NIF] IS NOT NULL)");
                entity.Property(e => e.VendedorId).ValueGeneratedNever();
                entity.Property(e => e.RatingMedio).HasDefaultValueSql("((0.00))");
                entity.Property(e => e.TotalAvaliacoes).HasDefaultValue(0);
                entity.HasOne(d => d.VendedorNavigation).WithOne(p => p.Vendedor).HasConstraintName("FK__Vendedor__Vended__4F7CD00D");
            });
        }
    }
}

