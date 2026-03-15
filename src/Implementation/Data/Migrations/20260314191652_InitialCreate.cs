using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VitacoreRunBot.Implementation.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Admins",
                columns: table => new
                {
                    TelegramId = table.Column<long>(type: "bigint", nullable: false),
                    Username = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UsernameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    AddedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Admins", x => x.TelegramId);
                });

            migrationBuilder.CreateTable(
                name: "BotUsers",
                columns: table => new
                {
                    TelegramId = table.Column<long>(type: "bigint", nullable: false),
                    Username = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UsernameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BotUsers", x => x.TelegramId);
                });

            migrationBuilder.CreateTable(
                name: "Events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatorTelegramId = table.Column<long>(type: "bigint", nullable: false),
                    TargetChatId = table.Column<long>(type: "bigint", nullable: false),
                    Question = table.Column<string>(type: "text", nullable: false),
                    Options = table.Column<string>(type: "jsonb", nullable: false),
                    AllowsMultipleAnswers = table.Column<bool>(type: "boolean", nullable: false),
                    IsAnonymous = table.Column<bool>(type: "boolean", nullable: false),
                    PollType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PollStartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PollEndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PendingReminders = table.Column<string>(type: "jsonb", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    PublishedPollMessageId = table.Column<int>(type: "integer", nullable: true),
                    PublishedPollId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "PollVotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    PollId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    OptionIndex = table.Column<int>(type: "integer", nullable: false),
                    VoterTelegramId = table.Column<long>(type: "bigint", nullable: false),
                    VoterUsername = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    VoterDisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PollVotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PollVotes_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Admins_UsernameNormalized",
                table: "Admins",
                column: "UsernameNormalized");

            migrationBuilder.CreateIndex(
                name: "IX_BotUsers_UsernameNormalized",
                table: "BotUsers",
                column: "UsernameNormalized");

            migrationBuilder.CreateIndex(
                name: "IX_Events_PollEndDate",
                table: "Events",
                column: "PollEndDate");

            migrationBuilder.CreateIndex(
                name: "IX_Events_PollStartDate",
                table: "Events",
                column: "PollStartDate");

            migrationBuilder.CreateIndex(
                name: "IX_Events_PublishedPollId",
                table: "Events",
                column: "PublishedPollId");

            migrationBuilder.CreateIndex(
                name: "IX_Events_Status",
                table: "Events",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PollVotes_EventId",
                table: "PollVotes",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_PollVotes_EventId_VoterTelegramId_OptionIndex",
                table: "PollVotes",
                columns: new[] { "EventId", "VoterTelegramId", "OptionIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PollVotes_PollId",
                table: "PollVotes",
                column: "PollId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Admins");

            migrationBuilder.DropTable(
                name: "BotUsers");

            migrationBuilder.DropTable(
                name: "PollVotes");

            migrationBuilder.DropTable(
                name: "Settings");

            migrationBuilder.DropTable(
                name: "Events");
        }
    }
}
