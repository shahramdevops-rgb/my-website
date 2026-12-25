using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalSite.Domain.Search;
using PersonalSite.Infrastructure.Ai;
using PersonalSite.Infrastructure.Persistence.Conversions;

namespace PersonalSite.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>content_embeddings</c> (architecture.md §4): the site's text in pieces, each with its vector.</summary>
internal sealed class ContentChunkConfiguration : IEntityTypeConfiguration<ContentChunk>
{
    private const int _ownerTypeMaxLength = 20;

    public void Configure(EntityTypeBuilder<ContentChunk> builder)
    {
        builder.ToTable("content_embeddings", table =>
            table.HasCheckConstraint("ck_content_embeddings_chunk_index", "chunk_index >= 0"));

        // UUID v7 made in code (Entity), never by the database.
        builder.Property(chunk => chunk.Id).ValueGeneratedNever();

        builder.Property(chunk => chunk.OwnerType).HasConversion<string>().HasMaxLength(_ownerTypeMaxLength);
        builder.Property(chunk => chunk.OwnerKey).HasMaxLength(ContentChunk.OwnerKeyMaxLength);
        builder.Property(chunk => chunk.Language).HasConversion<LanguageConverter>().HasMaxLength(LanguageConverter.MaxLength);
        builder.Property(chunk => chunk.Title).HasMaxLength(ContentChunk.TitleMaxLength);
        builder.Property(chunk => chunk.Model).HasMaxLength(ContentChunk.ModelMaxLength);
        builder.Property(chunk => chunk.InputHash).HasMaxLength(ContentChunk.InputHashLength).IsFixedLength();

        // The length is part of the type: a vector of another model's size is refused by the database.
        builder.Property(chunk => chunk.Embedding)
            .HasConversion<VectorConverter>()
            .HasColumnType($"vector({OnnxEmbeddingGenerator.Dimensions})");

        // No foreign key: the owner is a page (no table) or a project. The indexer removes what is gone.
        // The chunks of one document in order; also what the indexer reads to compare.
        builder.HasIndex(chunk => new { chunk.OwnerType, chunk.OwnerKey, chunk.Language, chunk.ChunkIndex }).IsUnique();

        // Finds near neighbours without comparing with every row. The operator class has to match the operator of the
        // query (<=>, PgvectorContentSearch). For a few hundred rows PostgreSQL rightly prefers to read them all.
        builder.HasIndex(chunk => chunk.Embedding)
            .HasMethod("hnsw")
            .HasOperators("vector_cosine_ops");
    }
}
