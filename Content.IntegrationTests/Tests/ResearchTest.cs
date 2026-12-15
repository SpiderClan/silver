#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Lathe;
using Content.Shared.Research.Prototypes;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests;

public sealed class ResearchTest : GameTest
{
    [SidedDependency(Side.Server)] private SharedLatheSystem _sLatheSystem = null!;

    [Test]
    [RunOnSide(Side.Server)]
    public async Task DisciplineValidTierPrerequisitesTest()
    {
        var allTechs = SProtoMan.EnumeratePrototypes<TechnologyPrototype>().ToList();
        var disciplines = SProtoMan.EnumeratePrototypes<TechDisciplinePrototype>().ToDictionary(p => p.ID, p => p);

        using var scope = Assert.EnterMultipleScope();

        foreach (var tech in allTechs)
        {
            var discipline = disciplines[tech.Discipline];

            // Tier 0 is "no tier" and tier 1 is always given, neither needs a TierPrerequisites entry
            if (tech.Tier is 0 or 1)
                continue;

            Assert.That(tech.Tier, Is.GreaterThan(0), $"Technology {tech} has invalid tier {tech.Tier}.");
            Assert.That(discipline.TierPrerequisites.ContainsKey(tech.Tier),
                $"Discipline {discipline.ID} does not have a {nameof(TechDisciplinePrototype.TierPrerequisites)} definition for tier {tech.Tier}");
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    public async Task TechnologyTreeValidTest()
    {
        var techs = SProtoMan.EnumeratePrototypes<TechnologyPrototype>().ToDictionary(p => p.ID, p => p);

        using var scope = Assert.EnterMultipleScope();

        // Every discipline has its own tab in the tree, so a cell can hold one technology per discipline.
        var cells = new Dictionary<(ProtoId<TechDisciplinePrototype> Discipline, Vector2i Position), string>();
        foreach (var tech in techs.Values)
        {
            foreach (var prerequisite in tech.TechnologyPrerequisites)
            {
                Assert.That(techs.ContainsKey(prerequisite),
                    $"Technology {tech.ID} requires {prerequisite}, which does not exist.");
            }

            if (tech.Position is not { } position)
                continue;

            Assert.That(position.X >= 0 && position.Y >= 0,
                $"Technology {tech.ID} has a negative position {position}.");

            var cell = (tech.Discipline, position);
            var cellIsFree = cells.TryAdd(cell, tech.ID);
            Assert.That(cellIsFree,
                $"Technologies {cells[cell]} and {tech.ID} share position {position} in {tech.Discipline}.");
        }

        var visited = new HashSet<string>();
        var cycle = techs.Keys
            .Select(id => FindPrerequisiteCycle(id, techs, new List<string>(), visited))
            .FirstOrDefault(found => found != null);
        Assert.That(cycle, Is.Null, $"Technology prerequisites form a cycle: {cycle}");
    }

    /// <summary>
    /// Depth-first search over technology prerequisites.
    /// Returns a readable description of the first cycle found, or null.
    /// </summary>
    private static string? FindPrerequisiteCycle(
        string id,
        Dictionary<string, TechnologyPrototype> techs,
        List<string> path,
        HashSet<string> visited)
    {
        if (path.Contains(id))
            return string.Join(" -> ", path.SkipWhile(step => step != id).Append(id));

        // Missing prerequisites are reported by the caller.
        if (visited.Contains(id) || !techs.TryGetValue(id, out var tech))
            return null;

        path.Add(id);
        foreach (var prerequisite in tech.TechnologyPrerequisites)
        {
            if (FindPrerequisiteCycle(prerequisite, techs, path, visited) is { } cycle)
                return cycle;
        }

        path.RemoveAt(path.Count - 1);
        visited.Add(id);
        return null;
    }

    [Test]
    [RunOnSide(Side.Server)]
    public async Task AllTechPrintableTest()
    {
        var lathes = Pair.GetPrototypesWithComponent<LatheComponent>();
        var latheTechs = new HashSet<ProtoId<LatheRecipePrototype>>();
        foreach (var (proto, latheComp) in lathes)
        {
            _sLatheSystem.AddRecipesFromPacks(latheTechs, latheComp.DynamicPacks);

            if (proto.TryComp<EmagLatheRecipesComponent>(out var emag, SEntMan.ComponentFactory))
                _sLatheSystem.AddRecipesFromPacks(latheTechs, emag.EmagDynamicPacks);
        }

        using (Assert.EnterMultipleScope())
        {
            // check that every recipe a tech adds can be made on some lathe
            var unlockedTechs = new HashSet<ProtoId<LatheRecipePrototype>>();
            foreach (var tech in SProtoMan.EnumeratePrototypes<TechnologyPrototype>())
            {
                unlockedTechs.UnionWith(tech.RecipeUnlocks);
                foreach (var recipe in tech.RecipeUnlocks)
                {
                    Assert.That(latheTechs, Does.Contain(recipe),
                        $"Recipe '{recipe}' from tech '{tech.ID}' cannot be unlocked on any lathes.");
                }
            }

            // now check that every dynamic recipe a lathe lists can be unlocked
            foreach (var recipe in latheTechs)
            {
                Assert.That(unlockedTechs, Does.Contain(recipe),
                    $"Recipe '{recipe}' is dynamic on a lathe but cannot be unlocked by research.");
            }
        }
    }
}
