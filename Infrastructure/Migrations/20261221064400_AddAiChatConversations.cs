using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAiChatConversations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ai_chat_conversations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    external_thread_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    instructions_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_message_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ai_chat_conversations", x => x.id);
                    table.ForeignKey(
                        name: "fk_ai_chat_conversations_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddColumn<long>(
                name: "conversation_id",
                table: "ai_chat_exchanges",
                type: "bigint",
                nullable: true);

            // Saved exchanges become one conversation per user and AI thread, so each goes on in the thread that knows it.
            // Exchanges from before threads were stored share one conversation without a thread.
            migrationBuilder.Sql(
                """
                INSERT INTO ai_chat_conversations (user_id, public_id, external_thread_id, title, created_at, last_message_at)
                SELECT user_id,
                       gen_random_uuid(),
                       external_thread_id,
                       left(btrim(regexp_replace((array_agg(question ORDER BY id))[1], '\s+', ' ', 'g')), 80),
                       min(created_at),
                       max(created_at)
                FROM ai_chat_exchanges
                GROUP BY user_id, external_thread_id;

                UPDATE ai_chat_exchanges AS exchange
                SET conversation_id = conversation.id
                FROM ai_chat_conversations AS conversation
                WHERE conversation.user_id = exchange.user_id
                  AND conversation.external_thread_id IS NOT DISTINCT FROM exchange.external_thread_id;
                """);

            migrationBuilder.AlterColumn<long>(
                name: "conversation_id",
                table: "ai_chat_exchanges",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_ai_chat_exchanges_conversation_id_id",
                table: "ai_chat_exchanges",
                columns: new[] { "conversation_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_ai_chat_conversations_public_id",
                table: "ai_chat_conversations",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ai_chat_conversations_user_id_last_message_at",
                table: "ai_chat_conversations",
                columns: new[] { "user_id", "last_message_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_ai_chat_exchanges_ai_chat_conversations_conversation_id",
                table: "ai_chat_exchanges",
                column: "conversation_id",
                principalTable: "ai_chat_conversations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_ai_chat_exchanges_ai_chat_conversations_conversation_id",
                table: "ai_chat_exchanges");

            migrationBuilder.DropTable(
                name: "ai_chat_conversations");

            migrationBuilder.DropIndex(
                name: "ix_ai_chat_exchanges_conversation_id_id",
                table: "ai_chat_exchanges");

            migrationBuilder.DropColumn(
                name: "conversation_id",
                table: "ai_chat_exchanges");
        }
    }
}
