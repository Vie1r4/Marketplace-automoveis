using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarRecusadaAEstadoProposta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remover a constraint CHECK existente
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Proposta__Estado_6E01572D')
                BEGIN
                    ALTER TABLE [dbo].[Proposta] DROP CONSTRAINT [CK_Proposta__Estado_6E01572D];
                END
            ");

            // Criar nova constraint CHECK que permite: Pendente, Aceite, Cancelada, Recusada
            migrationBuilder.Sql(@"
                ALTER TABLE [dbo].[Proposta] 
                ADD CONSTRAINT [CK_Proposta__Estado_6E01572D] 
                CHECK ([EstadoProposta] IN ('Pendente', 'Aceite', 'Cancelada', 'Recusada'));
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remover a nova constraint
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Proposta__Estado_6E01572D')
                BEGIN
                    ALTER TABLE [dbo].[Proposta] DROP CONSTRAINT [CK_Proposta__Estado_6E01572D];
                END
            ");

            // Recriar a constraint original (sem Recusada)
            migrationBuilder.Sql(@"
                ALTER TABLE [dbo].[Proposta] 
                ADD CONSTRAINT [CK_Proposta__Estado_6E01572D] 
                CHECK ([EstadoProposta] IN ('Pendente', 'Aceite', 'Cancelada'));
            ");
        }
    }
}
