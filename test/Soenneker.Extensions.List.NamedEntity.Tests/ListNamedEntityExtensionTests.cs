using Soenneker.Tests.Unit;

namespace Soenneker.Extensions.List.NamedEntity.Tests;

public class ListNamedEntityExtensionTests : UnitTest
{
    [Test]
    [Arguments(4)]
    [Arguments(12)]
    public async System.Threading.Tasks.Task Unique_pairs_keep_the_first_name_and_compare_ids_ordinally(int count)
    {
        var items = new System.Collections.Generic.List<Soenneker.Entities.Named.Abstract.INamedEntity>
        {
            new Soenneker.Entities.Named.NamedEntity { Id = "a", Name = "First" },
            new Soenneker.Entities.Named.NamedEntity { Id = "A", Name = "Second" }
        };
        while (items.Count < count)
            items.Add(new Soenneker.Entities.Named.NamedEntity { Id = "a", Name = "Later" });

        var result = items.ToUniqueIdNamePairs();
        await Assert.That(result.Count).IsEqualTo(2);
        await Assert.That(result[0].Name).IsEqualTo("First");
        await Assert.That(result[1].Name).IsEqualTo("Second");
    }

    [Test]
    public void Late_distinct_ids_preserve_the_first_occurrence()
    {
        var items = new System.Collections.Generic.List<Soenneker.Entities.Named.Abstract.INamedEntity>();
        for (int i = 0; i < 128; i++)
            items.Add(new Soenneker.Entities.Named.NamedEntity { Id = (i % (i < 100 ? 4 : 12)).ToString(), Name = i.ToString() });

        var pairs = items.ToUniqueIdNamePairs();
        if (pairs.Count != 12 || pairs[0].Name != "0" || pairs[4].Name != "100")
            throw new System.InvalidOperationException("Distinct ID ordering changed.");
    }
}
