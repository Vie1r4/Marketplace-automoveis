using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Autenticado",
                columns: table => new
                {
                    AuthID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    DataRegisto = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    UltimoLogin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TipoUtilizador = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    EstadoConta = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "Ativo"),
                    Username = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Autentic__12C15D338C1811F0", x => x.AuthID);
                });

            migrationBuilder.CreateTable(
                name: "Extra",
                columns: table => new
                {
                    ExtraID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Descricao = table.Column<string>(type: "text", nullable: true),
                    Categoria = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Extra__D1F3A8071D251F0E", x => x.ExtraID);
                });

            migrationBuilder.CreateTable(
                name: "Marca",
                columns: table => new
                {
                    MarcaID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Marca__D5B1CDEB01257229", x => x.MarcaID);
                });

            migrationBuilder.CreateTable(
                name: "TipoCaixa",
                columns: table => new
                {
                    TipoCaixaID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TipoCaix__C0CF5B9DAA6EEDD6", x => x.TipoCaixaID);
                });

            migrationBuilder.CreateTable(
                name: "TipoCombustivel",
                columns: table => new
                {
                    TipoCombustivelID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TipoComb__61B0A8634F780548", x => x.TipoCombustivelID);
                });

            migrationBuilder.CreateTable(
                name: "Admin",
                columns: table => new
                {
                    AdminID = table.Column<int>(type: "int", nullable: false),
                    NomeCompleto = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    NivelAcesso = table.Column<int>(type: "int", nullable: true, defaultValue: 1),
                    Telefone = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Admin__719FE4E8104A6A5C", x => x.AdminID);
                    table.ForeignKey(
                        name: "FK__Admin__AdminID__4AB81AF0",
                        column: x => x.AdminID,
                        principalTable: "Autenticado",
                        principalColumn: "AuthID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Comprador",
                columns: table => new
                {
                    CompradorID = table.Column<int>(type: "int", nullable: false),
                    NomeCompleto = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    NIF = table.Column<string>(type: "varchar(9)", unicode: false, maxLength: 9, nullable: true),
                    Telefone = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    Morada = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: true),
                    Localidade = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    CodigoPostal = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    FotoPerfilURL = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Comprado__E521A8ADDA3564F6", x => x.CompradorID);
                    table.ForeignKey(
                        name: "FK__Comprador__Compr__52593CB8",
                        column: x => x.CompradorID,
                        principalTable: "Autenticado",
                        principalColumn: "AuthID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LogAcoes",
                columns: table => new
                {
                    LogID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AuthID = table.Column<int>(type: "int", nullable: true),
                    Acao = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    Detalhes = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__LogAcoes__5E5499A89A0A960A", x => x.LogID);
                    table.ForeignKey(
                        name: "FK__LogAcoes__AuthID__0D7A0286",
                        column: x => x.AuthID,
                        principalTable: "Autenticado",
                        principalColumn: "AuthID",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Vendedor",
                columns: table => new
                {
                    VendedorID = table.Column<int>(type: "int", nullable: false),
                    NomeCompleto = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    NIF = table.Column<string>(type: "varchar(9)", unicode: false, maxLength: 9, nullable: true),
                    Telefone = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Morada = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: true),
                    Localidade = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    CodigoPostal = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    FotoPerfilURL = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: true),
                    RatingMedio = table.Column<decimal>(type: "decimal(3,2)", nullable: true, defaultValueSql: "((0.00))"),
                    TotalAvaliacoes = table.Column<int>(type: "int", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Vendedor__2033EECC6B22A9B1", x => x.VendedorID);
                    table.ForeignKey(
                        name: "FK__Vendedor__Vended__4F7CD00D",
                        column: x => x.VendedorID,
                        principalTable: "Autenticado",
                        principalColumn: "AuthID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Modelo",
                columns: table => new
                {
                    ModeloID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MarcaID = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Modelo__FA6052BA224D9132", x => x.ModeloID);
                    table.ForeignKey(
                        name: "FK__Modelo__MarcaID__3A81B327",
                        column: x => x.MarcaID,
                        principalTable: "Marca",
                        principalColumn: "MarcaID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Anuncio",
                columns: table => new
                {
                    AnuncioID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VendedorID = table.Column<int>(type: "int", nullable: false),
                    Titulo = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    Descricao = table.Column<string>(type: "text", nullable: true),
                    Preco = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    DataPublicacao = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    EstadoAnuncio = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false, defaultValue: "Pendente"),
                    Visibilidade = table.Column<bool>(type: "bit", nullable: true, defaultValue: true),
                    ContadorVisitas = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    ModeloID = table.Column<int>(type: "int", nullable: false),
                    TipoCombustivelID = table.Column<int>(type: "int", nullable: false),
                    TipoCaixaID = table.Column<int>(type: "int", nullable: true),
                    Ano = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: true),
                    Quilometragem = table.Column<int>(type: "int", nullable: false),
                    Potencia = table.Column<int>(type: "int", nullable: true),
                    Cilindrada = table.Column<int>(type: "int", nullable: true),
                    Cor = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    NumeroPortas = table.Column<int>(type: "int", nullable: true),
                    EstadoVeiculo = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    GarantiaMeses = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    AceitaRetoma = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    Versao = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    Localizacao = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Anuncio__155DE72CA3601F15", x => x.AnuncioID);
                    table.ForeignKey(
                        name: "FK__Anuncio__ModeloI__5DCAEF64",
                        column: x => x.ModeloID,
                        principalTable: "Modelo",
                        principalColumn: "ModeloID");
                    table.ForeignKey(
                        name: "FK__Anuncio__TipoCai__5FB337D6",
                        column: x => x.TipoCaixaID,
                        principalTable: "TipoCaixa",
                        principalColumn: "TipoCaixaID");
                    table.ForeignKey(
                        name: "FK__Anuncio__TipoCom__5EBF139D",
                        column: x => x.TipoCombustivelID,
                        principalTable: "TipoCombustivel",
                        principalColumn: "TipoCombustivelID");
                    table.ForeignKey(
                        name: "FK__Anuncio__Vendedo__5CD6CB2B",
                        column: x => x.VendedorID,
                        principalTable: "Vendedor",
                        principalColumn: "VendedorID");
                });

            migrationBuilder.CreateTable(
                name: "Anuncio_Extra",
                columns: table => new
                {
                    AnuncioID = table.Column<int>(type: "int", nullable: false),
                    ExtraID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Anuncio___7842DDACB72B953B", x => new { x.AnuncioID, x.ExtraID });
                    table.ForeignKey(
                        name: "FK__Anuncio_E__Anunc__693CA210",
                        column: x => x.AnuncioID,
                        principalTable: "Anuncio",
                        principalColumn: "AnuncioID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK__Anuncio_E__Extra__6A30C649",
                        column: x => x.ExtraID,
                        principalTable: "Extra",
                        principalColumn: "ExtraID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AvaliacaoVendedor",
                columns: table => new
                {
                    AvaliacaoID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VendedorID = table.Column<int>(type: "int", nullable: false),
                    CompradorID = table.Column<int>(type: "int", nullable: false),
                    AnuncioID = table.Column<int>(type: "int", nullable: true),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comentario = table.Column<string>(type: "text", nullable: true),
                    DataAvaliacao = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Avaliaca__FC95FF3878D1B1B8", x => x.AvaliacaoID);
                    table.ForeignKey(
                        name: "FK__Avaliacao__Anunc__7D439ABD",
                        column: x => x.AnuncioID,
                        principalTable: "Anuncio",
                        principalColumn: "AnuncioID",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK__Avaliacao__Compr__7C4F7684",
                        column: x => x.CompradorID,
                        principalTable: "Comprador",
                        principalColumn: "CompradorID");
                    table.ForeignKey(
                        name: "FK__Avaliacao__Vende__7B5B524B",
                        column: x => x.VendedorID,
                        principalTable: "Vendedor",
                        principalColumn: "VendedorID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Conversa",
                columns: table => new
                {
                    ConversaID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AnuncioID = table.Column<int>(type: "int", nullable: false),
                    CompradorID = table.Column<int>(type: "int", nullable: false),
                    VendedorID = table.Column<int>(type: "int", nullable: false),
                    DataInicio = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Conversa__2AAA352477674DC3", x => x.ConversaID);
                    table.ForeignKey(
                        name: "FK__Conversa__Anunci__01142BA1",
                        column: x => x.AnuncioID,
                        principalTable: "Anuncio",
                        principalColumn: "AnuncioID");
                    table.ForeignKey(
                        name: "FK__Conversa__Compra__02084FDA",
                        column: x => x.CompradorID,
                        principalTable: "Comprador",
                        principalColumn: "CompradorID");
                    table.ForeignKey(
                        name: "FK__Conversa__Vended__02FC7413",
                        column: x => x.VendedorID,
                        principalTable: "Vendedor",
                        principalColumn: "VendedorID");
                });

            migrationBuilder.CreateTable(
                name: "Favorito",
                columns: table => new
                {
                    FavoritoID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompradorID = table.Column<int>(type: "int", nullable: false),
                    AnuncioID = table.Column<int>(type: "int", nullable: false),
                    DataAdicionado = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Favorito__CFF71185EC363FB1", x => x.FavoritoID);
                    table.ForeignKey(
                        name: "FK__Favorito__Anunci__76969D2E",
                        column: x => x.AnuncioID,
                        principalTable: "Anuncio",
                        principalColumn: "AnuncioID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK__Favorito__Compra__75A278F5",
                        column: x => x.CompradorID,
                        principalTable: "Comprador",
                        principalColumn: "CompradorID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImagemAnuncio",
                columns: table => new
                {
                    ImagemID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AnuncioID = table.Column<int>(type: "int", nullable: false),
                    ImagemURL = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    DescricaoAlt = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    Ordem = table.Column<int>(type: "int", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ImagemAn__0CBF2ACEF63EB314", x => x.ImagemID);
                    table.ForeignKey(
                        name: "FK__ImagemAnu__Anunc__6383C8BA",
                        column: x => x.AnuncioID,
                        principalTable: "Anuncio",
                        principalColumn: "AnuncioID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Proposta",
                columns: table => new
                {
                    PropostaID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AnuncioID = table.Column<int>(type: "int", nullable: false),
                    CompradorID = table.Column<int>(type: "int", nullable: false),
                    ValorProposta = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Mensagem = table.Column<string>(type: "text", nullable: true),
                    DataProposta = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    EstadoProposta = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false, defaultValue: "Pendente")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Proposta__3851A0535AB18FA1", x => x.PropostaID);
                    table.ForeignKey(
                        name: "FK__Proposta__Anunci__6FE99F9F",
                        column: x => x.AnuncioID,
                        principalTable: "Anuncio",
                        principalColumn: "AnuncioID");
                    table.ForeignKey(
                        name: "FK__Proposta__Compra__70DDC3D8",
                        column: x => x.CompradorID,
                        principalTable: "Comprador",
                        principalColumn: "CompradorID");
                });

            migrationBuilder.CreateTable(
                name: "Mensagem",
                columns: table => new
                {
                    MensagemID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConversaID = table.Column<int>(type: "int", nullable: false),
                    RemetenteID = table.Column<int>(type: "int", nullable: false),
                    DestinatarioID = table.Column<int>(type: "int", nullable: false),
                    Conteudo = table.Column<string>(type: "text", nullable: false),
                    DataEnvio = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    Lida = table.Column<bool>(type: "bit", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Mensagem__7C0322E6EDA04538", x => x.MensagemID);
                    table.ForeignKey(
                        name: "FK__Mensagem__Conver__07C12930",
                        column: x => x.ConversaID,
                        principalTable: "Conversa",
                        principalColumn: "ConversaID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK__Mensagem__Destin__09A971A2",
                        column: x => x.DestinatarioID,
                        principalTable: "Autenticado",
                        principalColumn: "AuthID");
                    table.ForeignKey(
                        name: "FK__Mensagem__Remete__08B54D69",
                        column: x => x.RemetenteID,
                        principalTable: "Autenticado",
                        principalColumn: "AuthID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Anuncio_ModeloID",
                table: "Anuncio",
                column: "ModeloID");

            migrationBuilder.CreateIndex(
                name: "IX_Anuncio_TipoCaixaID",
                table: "Anuncio",
                column: "TipoCaixaID");

            migrationBuilder.CreateIndex(
                name: "IX_Anuncio_TipoCombustivelID",
                table: "Anuncio",
                column: "TipoCombustivelID");

            migrationBuilder.CreateIndex(
                name: "IX_Anuncio_VendedorID",
                table: "Anuncio",
                column: "VendedorID");

            migrationBuilder.CreateIndex(
                name: "IX_Anuncio_Extra_ExtraID",
                table: "Anuncio_Extra",
                column: "ExtraID");

            migrationBuilder.CreateIndex(
                name: "UQ__Autentic__A9D105340AE7D935",
                table: "Autenticado",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Username",
                table: "Autenticado",
                column: "Username",
                unique: true,
                filter: "[Username] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AvaliacaoVendedor_AnuncioID",
                table: "AvaliacaoVendedor",
                column: "AnuncioID");

            migrationBuilder.CreateIndex(
                name: "IX_AvaliacaoVendedor_CompradorID",
                table: "AvaliacaoVendedor",
                column: "CompradorID");

            migrationBuilder.CreateIndex(
                name: "IX_AvaliacaoVendedor_VendedorID",
                table: "AvaliacaoVendedor",
                column: "VendedorID");

            migrationBuilder.CreateIndex(
                name: "UQ_Comprador_NIF_NaoNulo",
                table: "Comprador",
                column: "NIF",
                unique: true,
                filter: "([NIF] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Conversa_AnuncioID",
                table: "Conversa",
                column: "AnuncioID");

            migrationBuilder.CreateIndex(
                name: "IX_Conversa_CompradorID",
                table: "Conversa",
                column: "CompradorID");

            migrationBuilder.CreateIndex(
                name: "IX_Conversa_VendedorID",
                table: "Conversa",
                column: "VendedorID");

            migrationBuilder.CreateIndex(
                name: "UQ__Extra__7D8FE3B25F346EDC",
                table: "Extra",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Favorito_AnuncioID",
                table: "Favorito",
                column: "AnuncioID");

            migrationBuilder.CreateIndex(
                name: "UQ__Favorito__347476DE2941FBB2",
                table: "Favorito",
                columns: new[] { "CompradorID", "AnuncioID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImagemAnuncio_AnuncioID",
                table: "ImagemAnuncio",
                column: "AnuncioID");

            migrationBuilder.CreateIndex(
                name: "IX_LogAcoes_AuthID",
                table: "LogAcoes",
                column: "AuthID");

            migrationBuilder.CreateIndex(
                name: "UQ__Marca__7D8FE3B29AC5D32A",
                table: "Marca",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mensagem_ConversaID",
                table: "Mensagem",
                column: "ConversaID");

            migrationBuilder.CreateIndex(
                name: "IX_Mensagem_DestinatarioID",
                table: "Mensagem",
                column: "DestinatarioID");

            migrationBuilder.CreateIndex(
                name: "IX_Mensagem_RemetenteID",
                table: "Mensagem",
                column: "RemetenteID");

            migrationBuilder.CreateIndex(
                name: "IX_Modelo_MarcaID",
                table: "Modelo",
                column: "MarcaID");

            migrationBuilder.CreateIndex(
                name: "IX_Proposta_AnuncioID",
                table: "Proposta",
                column: "AnuncioID");

            migrationBuilder.CreateIndex(
                name: "IX_Proposta_CompradorID",
                table: "Proposta",
                column: "CompradorID");

            migrationBuilder.CreateIndex(
                name: "UQ__TipoCaix__7D8FE3B280363A45",
                table: "TipoCaixa",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__TipoComb__7D8FE3B230FEECE1",
                table: "TipoCombustivel",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Vendedor_NIF_NaoNulo",
                table: "Vendedor",
                column: "NIF",
                unique: true,
                filter: "([NIF] IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Admin");

            migrationBuilder.DropTable(
                name: "Anuncio_Extra");

            migrationBuilder.DropTable(
                name: "AvaliacaoVendedor");

            migrationBuilder.DropTable(
                name: "Favorito");

            migrationBuilder.DropTable(
                name: "ImagemAnuncio");

            migrationBuilder.DropTable(
                name: "LogAcoes");

            migrationBuilder.DropTable(
                name: "Mensagem");

            migrationBuilder.DropTable(
                name: "Proposta");

            migrationBuilder.DropTable(
                name: "Extra");

            migrationBuilder.DropTable(
                name: "Conversa");

            migrationBuilder.DropTable(
                name: "Anuncio");

            migrationBuilder.DropTable(
                name: "Comprador");

            migrationBuilder.DropTable(
                name: "Modelo");

            migrationBuilder.DropTable(
                name: "TipoCaixa");

            migrationBuilder.DropTable(
                name: "TipoCombustivel");

            migrationBuilder.DropTable(
                name: "Vendedor");

            migrationBuilder.DropTable(
                name: "Marca");

            migrationBuilder.DropTable(
                name: "Autenticado");
        }
    }
}
