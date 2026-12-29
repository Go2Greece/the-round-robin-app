using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TheRoundRobin.Api.Admin;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// rr_products and rr_roles against the real stores. Every test makes its own slug, so it writes
/// only its own documents and tidies them away again.
/// </summary>
public class CatalogueStoreTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private IProductCatalogueStore Products =>
        factory.Services.CreateScope().ServiceProvider.GetRequiredService<IProductCatalogueStore>();

    private IRoleCatalogueStore Roles =>
        factory.Services.CreateScope().ServiceProvider.GetRequiredService<IRoleCatalogueStore>();

    private static CatalogueRequest Fresh(string prefix) => new()
    {
        // No slicing: a prefix here plus a 32-character guid is well inside the 60-character
        // limit, and slicing to a fixed length threw whenever the prefix was short.
        Slug = $"{prefix}-{Guid.NewGuid():N}",
        Name = "A test entry",
        SortOrder = 500,
        Active = true,
        Description = "Written by a test."
    };

    [Fact]
    public async Task A_product_can_be_created_read_changed_and_deleted()
    {
        var store = Products;
        var created = await store.CreateAsync(Fresh("test-product"), default);
        Assert.Equal(CatalogueWriteStatus.Ok, created.Status);

        var id = created.Item!.Id;
        try
        {
            var read = await store.GetAsync(id, default);
            Assert.NotNull(read);
            Assert.Equal(created.Item.Slug, read!.Slug);

            var changed = await store.UpdateAsync(id, new CatalogueRequest
            {
                Slug = read.Slug, Name = "Renamed", SortOrder = 501, Active = false, Description = null
            }, default);

            Assert.Equal(CatalogueWriteStatus.Ok, changed.Status);
            Assert.Equal("Renamed", changed.Item!.Name);
            Assert.False(changed.Item.Active);
            // A blank description is absent rather than empty.
            Assert.Null(changed.Item.Description);
        }
        finally
        {
            Assert.Equal(CatalogueWriteStatus.Ok, (await store.DeleteAsync(id, default)).Status);
        }

        Assert.Null(await store.GetAsync(id, default));
    }

    [Fact]
    public async Task A_slug_cannot_be_used_twice()
    {
        var store = Products;
        var input = Fresh("test-dup");
        var first = await store.CreateAsync(input, default);
        Assert.Equal(CatalogueWriteStatus.Ok, first.Status);

        try
        {
            var second = await store.CreateAsync(input, default);
            Assert.Equal(CatalogueWriteStatus.SlugTaken, second.Status);
            Assert.Contains(input.Slug, second.Message);
        }
        finally
        {
            await store.DeleteAsync(first.Item!.Id, default);
        }
    }

    [Fact]
    public async Task The_two_catalogues_are_separate_collections()
    {
        // The same slug in both is fine: a product and a role are different things, and the
        // uniqueness guard is per collection. If this ever fails, the two stores have been given
        // the same collection.
        var slug = $"test-both-{Guid.NewGuid():N}";
        var product = await Products.CreateAsync(new CatalogueRequest { Slug = slug, Name = "P", SortOrder = 900 }, default);
        var role = await Roles.CreateAsync(new CatalogueRequest { Slug = slug, Name = "R", SortOrder = 900 }, default);

        try
        {
            Assert.Equal(CatalogueWriteStatus.Ok, product.Status);
            Assert.Equal(CatalogueWriteStatus.Ok, role.Status);

            // And each store sees only its own.
            Assert.DoesNotContain(await Products.ListAsync(default), p => p.Id == role.Item!.Id);
            Assert.DoesNotContain(await Roles.ListAsync(default), r => r.Id == product.Item!.Id);
        }
        finally
        {
            if (product.Item is not null) await Products.DeleteAsync(product.Item.Id, default);
            if (role.Item is not null) await Roles.DeleteAsync(role.Item.Id, default);
        }
    }

    [Fact]
    public async Task A_missing_id_is_reported_rather_than_thrown()
    {
        Assert.Null(await Products.GetAsync("not-an-object-id", default));
        Assert.Equal(CatalogueWriteStatus.NotFound,
            (await Products.UpdateAsync("not-an-object-id", Fresh("x"), default)).Status);
        Assert.Equal(CatalogueWriteStatus.NotFound,
            (await Roles.DeleteAsync("507f1f77bcf86cd799439011", default)).Status);
    }

    [Fact]
    public async Task Nothing_is_tagged_yet_so_every_entry_counts_zero_lessons()
    {
        // This is the state step one leaves the system in, asserted rather than assumed: the
        // catalogues exist and no lesson refers to them. When lessons start carrying products
        // and roles this test is expected to change, and it should be changed deliberately.
        foreach (var item in await Products.ListAsync(default)) Assert.Equal(0, item.LessonCount);
        foreach (var item in await Roles.ListAsync(default)) Assert.Equal(0, item.LessonCount);
    }
}
