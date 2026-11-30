#nullable enable
using Content.Shared._Medieval.Magic;
using Content.Shared.Civ14.CivResearch;
using Content.Shared.Construction.Prototypes;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Medieval;

[TestFixture]
public sealed class MedievalTest
{
    /// <summary>
    /// Any new map is pushed into age 2 and kept there.
    /// </summary>
    [Test]
    public async Task ResearchIsClampedToMedievalTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var testMap = await pair.CreateTestMap();

        var entMan = server.ResolveDependency<IEntityManager>();
        var protoMan = server.ResolveDependency<IPrototypeManager>();
        var research = entMan.System<CivResearchSystem>();

        await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<CivResearchComponent>(testMap.MapUid);
            Assert.That(comp.ResearchLevel, Is.InRange(200f, 299f));
            Assert.That(comp.MaxResearch, Is.LessThanOrEqualTo(299f));

            var user = entMan.SpawnEntity(null, testMap.GridCoords);
            Assert.That(research.GetAge(user), Is.EqualTo(2));

            // A medieval tome is craftable, a pocket watch (age 4) is not.
            var tome = protoMan.Index<ConstructionPrototype>("MedievalTomeWisp");
            var watch = protoMan.Index<ConstructionPrototype>("civ13_gloves_watch");
            Assert.That(research.IsRecipeAvailable(tome, user), Is.True);
            Assert.That(research.IsRecipeAvailable(watch, user), Is.False);

            entMan.DeleteEntity(user);
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Spending, refusing and restoring mana.
    /// </summary>
    [Test]
    public async Task ManaSpendAndRestoreTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var testMap = await pair.CreateTestMap();

        var entMan = server.ResolveDependency<IEntityManager>();
        var manaSys = entMan.System<ManaSystem>();

        await server.WaitAssertion(() =>
        {
            var uid = entMan.SpawnEntity(null, testMap.GridCoords);
            var mana = entMan.AddComponent<ManaComponent>(uid);

            // Defaults: 50 / 100.
            Assert.That(mana.Mana, Is.EqualTo(50f));

            Assert.That(manaSys.TryUseMana(uid, 30f), Is.True);
            Assert.That(mana.Mana, Is.EqualTo(20f));

            // Not enough: nothing is taken.
            Assert.That(manaSys.TryUseMana(uid, 30f), Is.False);
            Assert.That(mana.Mana, Is.EqualTo(20f));

            // Restoring clamps to the maximum.
            manaSys.ChangeMana(uid, 500f);
            Assert.That(mana.Mana, Is.EqualTo(mana.MaxMana));

            entMan.DeleteEntity(uid);
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Every spell action must cost mana, otherwise it could be cast for free.
    /// </summary>
    [Test]
    public async Task SpellsCostManaTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var protoMan = server.ResolveDependency<IPrototypeManager>();
        var factory = server.ResolveDependency<IComponentFactory>();

        await server.WaitAssertion(() =>
        {
            foreach (var id in new[]
                     {
                         "MedievalActionFirebolt",
                         "MedievalActionMend",
                         "MedievalActionWisp",
                         "MedievalActionBlink",
                         "MedievalActionWard",
                     })
            {
                var proto = protoMan.Index<EntityPrototype>(id);
                Assert.That(proto.TryGetComponent<ManaCostComponent>(out var cost, factory), Is.True, id);
                Assert.That(cost!.Cost, Is.GreaterThan(0f), id);
            }
        });

        await pair.CleanReturnAsync();
    }
}
