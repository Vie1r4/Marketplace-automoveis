using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class CorrigirConstraintEstadoProposta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remover TODAS as constraints CHECK relacionadas com EstadoProposta
            migrationBuilder.Sql(@"
                DECLARE @constraintName NVARCHAR(200);
                DECLARE constraint_cursor CURSOR FOR
                SELECT name FROM sys.check_constraints 
                WHERE parent_object_id = OBJECT_ID('dbo.Proposta') 
                AND definition LIKE '%EstadoProposta%';
                
                OPEN constraint_cursor;
                FETCH NEXT FROM constraint_cursor INTO @constraintName;
                
                WHILE @@FETCH_STATUS = 0
                BEGIN
                    EXEC('ALTER TABLE [dbo].[Proposta] DROP CONSTRAINT [' + @constraintName + ']');
                    FETCH NEXT FROM constraint_cursor INTO @constraintName;
                END;
                
                CLOSE constraint_cursor;
                DEALLOCATE constraint_cursor;
            ");

            // Criar nova constraint CHECK que permite: Pendente, Aceite, Cancelada, Recusada
            migrationBuilder.Sql(@"
                ALTER TABLE [dbo].[Proposta] 
                ADD CONSTRAINT [CK_Proposta_EstadoProposta] 
                CHECK ([EstadoProposta] IN ('Pendente', 'Aceite', 'Cancelada', 'Recusada'));
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remover a constraint criada
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Proposta_EstadoProposta')
                BEGIN
                    ALTER TABLE [dbo].[Proposta] DROP CONSTRAINT [CK_Proposta_EstadoProposta];
                END
            ");
        }
    }
}
