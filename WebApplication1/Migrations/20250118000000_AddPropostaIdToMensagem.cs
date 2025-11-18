using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddPropostaIdToMensagem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PropostaID",
                table: "Mensagem",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mensagem_PropostaID",
                table: "Mensagem",
                column: "PropostaID");

            migrationBuilder.AddForeignKey(
                name: "FK_Mensagem_Proposta_PropostaID",
                table: "Mensagem",
                column: "PropostaID",
                principalTable: "Proposta",
                principalColumn: "PropostaID",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Mensagem_Proposta_PropostaID",
                table: "Mensagem");

            migrationBuilder.DropIndex(
                name: "IX_Mensagem_PropostaID",
                table: "Mensagem");

            migrationBuilder.DropColumn(
                name: "PropostaID",
                table: "Mensagem");
        }
    }
}

