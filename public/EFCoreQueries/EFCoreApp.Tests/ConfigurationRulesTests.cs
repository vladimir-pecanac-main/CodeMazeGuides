using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EFCoreApp.Tests;

// The rules that the article states, each one on a small class of its own.
public class ConfigurationRulesTests
{
    [Fact]
    public void ByConvention_AStringIsNullableOnlyWithTheQuestionMark()
    {
        var entity = EntityOf<Text>();

        Assert.True(entity.FindProperty(nameof(Text.Nullable))!.IsNullable);
        Assert.False(entity.FindProperty(nameof(Text.NotNullable))!.IsNullable);
    }

    [Fact]
    public void AnAnnotation_WinsOverTheConvention_AndTheFluentApi_WinsOverTheAnnotation()
    {
        Assert.Equal("Annotation", EntityOf<Annotated>().GetTableName());
        Assert.Equal("Fluent", EntityOf<Annotated>(m => m.Entity<Annotated>().ToTable("Fluent")).GetTableName());
    }

    [Fact]
    public void NotMappedAndIgnore_BothLeaveThePropertyOut()
    {
        Assert.Null(EntityOf<Annotated>().FindProperty(nameof(Annotated.LocalCalculation)));
        Assert.Null(EntityOf<Text>(m => m.Entity<Text>().Ignore(t => t.Nullable)).FindProperty(nameof(Text.Nullable)));
    }

    [Fact]
    public void ACompositeKey_CanComeFromTheFluentApiOrFromThePrimaryKeyAttribute()
    {
        var fluent = EntityOf<TwoIds>(m => m.Entity<TwoIds>().HasKey(t => new { t.Id, t.AnotherKeyProperty }));
        var attribute = EntityOf<TwoIdsWithAttribute>();

        Assert.Equal(["Id", "AnotherKeyProperty"], fluent.FindPrimaryKey()!.Properties.Select(p => p.Name));
        Assert.Equal(["Id", "AnotherKeyProperty"], attribute.FindPrimaryKey()!.Properties.Select(p => p.Name));
    }

    [Fact]
    public void TwoKeyAttributes_AreAnError()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => EntityOf<TwoKeyAttributes>());

        Assert.StartsWith("The entity type 'TwoKeyAttributes' has multiple properties with the [Key] attribute.", exception.Message);
    }

    [Fact]
    public void AnIndex_CanComeFromTheFluentApiOrFromTheIndexAttribute()
    {
        var fluent = Assert.Single(EntityOf<Text>(m => m.Entity<Text>()
            .HasIndex(t => t.Nullable).HasDatabaseName("index_name").IsUnique()).GetIndexes());
        var attribute = Assert.Single(EntityOf<TextWithIndex>().GetIndexes());

        Assert.Equal(("index_name", true), (fluent.GetDatabaseName(), fluent.IsUnique));
        Assert.Equal(("index_name", true), (attribute.GetDatabaseName(), attribute.IsUnique));
    }

    [Fact]
    public void OnModelCreating_RunsWhenTheModelIsFirstNeeded_AndOnlyOnce()
    {
        var options = new DbContextOptionsBuilder<CountingContext>().UseSqlServer("Server=not-used").Options;

        using var first = new CountingContext(options);
        Assert.Equal(0, CountingContext.Calls);

        _ = first.Model;
        Assert.Equal(1, CountingContext.Calls);

        using var second = new CountingContext(options);
        _ = second.Model;
        Assert.Equal(1, CountingContext.Calls);
    }

    private static IEntityType EntityOf<T>(Action<ModelBuilder>? configure = null) where T : class
    {
        using var context = new RuleContext<T>(configure);
        return context.Model.FindEntityType(typeof(T))!;
    }

    private class RuleContext<T>(Action<ModelBuilder>? configure) : DbContext where T : class
    {
        protected override void OnConfiguring(DbContextOptionsBuilder options) => options
            .UseSqlServer("Server=not-used")
            // EF Core keeps one model per context class; every test needs its own.
            .EnableServiceProviderCaching(false);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<T>();
            configure?.Invoke(modelBuilder);
        }
    }

    private class CountingContext(DbContextOptions<CountingContext> options) : DbContext(options)
    {
        public static int Calls { get; private set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            Calls++;
            modelBuilder.Entity<Text>();
        }
    }

    private class Text
    {
        public Guid Id { get; set; }
        public string? Nullable { get; set; }
        public string NotNullable { get; set; } = string.Empty;
    }

    [Table("Annotation")]
    private class Annotated
    {
        public Guid Id { get; set; }

        [NotMapped]
        public int LocalCalculation { get; set; }
    }

    private class TwoIds
    {
        public Guid Id { get; set; }
        public Guid AnotherKeyProperty { get; set; }
    }

    [PrimaryKey(nameof(Id), nameof(AnotherKeyProperty))]
    private class TwoIdsWithAttribute : TwoIds;

    private class TwoKeyAttributes
    {
        [Key]
        public Guid Id { get; set; }

        [Key]
        public Guid AnotherKeyProperty { get; set; }
    }

    [Index(nameof(Name), Name = "index_name", IsUnique = true)]
    private class TextWithIndex
    {
        public Guid Id { get; set; }
        public string? Name { get; set; }
    }
}
