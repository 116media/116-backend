using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _116.Content.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContentSlugHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "content_slugs",
                schema: "content",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    content_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(220)", maxLength: 220, nullable: false),
                    is_current = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_content_slugs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_content_slugs_content_type_content_id",
                schema: "content",
                table: "content_slugs",
                columns: new[] { "content_type", "content_id" });

            migrationBuilder.CreateIndex(
                name: "ix_content_slugs_content_type_slug",
                schema: "content",
                table: "content_slugs",
                columns: new[] { "content_type", "slug" },
                unique: true);

            // Every slug already live has to enter history, or the uniqueness rule has nothing to
            // check against and an existing URL resolves to nothing the day a slug first changes.
            migrationBuilder.Sql(
                """
                INSERT INTO content.content_slugs (id, content_type, content_id, slug, is_current, created_at)
                SELECT gen_random_uuid(), source.content_type, source.id, source.slug, true, now()
                FROM (
                    SELECT 'Article' AS content_type, id, slug FROM content.articles
                    UNION ALL
                    SELECT 'Video',   id, slug FROM content.videos
                    UNION ALL
                    SELECT 'Short',   id, slug FROM content.short_videos
                    UNION ALL
                    SELECT 'Lyrics',  id, slug FROM content.lyrics
                    UNION ALL
                    SELECT 'Artist',  id, slug FROM content.artists
                ) AS source
                ON CONFLICT (content_type, slug) DO NOTHING;
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "content_slugs",
                schema: "content");
        }
    }
}
