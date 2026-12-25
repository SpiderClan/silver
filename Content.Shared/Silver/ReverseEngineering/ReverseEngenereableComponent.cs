using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared.Silver.ReverseEngineering;

/// <summary>
/// Marks an item as something the reverse engineering machine can analyze.
/// All values are configured from the item prototype.
/// </summary>
/// <example>
/// <code>
/// - type: ReverseEngenereable
///   difficulty: 2
///   recipes:
///   - recipe: SomeLatheRecipe          # a disk with one recipe, 50%
///     chance: 0.5
///   - recipes:                         # a disk with several recipes, 30%
///     - FirstLatheRecipe
///     - SecondLatheRecipe
///     chance: 0.3
///   - chance: 0.2                      # no recipe at all: with this weight nothing drops
/// </code>
/// </example>
[RegisterComponent]
public sealed partial class ReverseEngenereableComponent : Component
{
    /// <summary>
    /// Reverse engineering difficulty from 1 (easy) to 5 (hard).
    /// Fractional values are allowed, the machine interpolates between the integer rows of its weight table.
    /// </summary>
    [DataField]
    public float Difficulty = 3f;

    /// <summary>
    /// Recipes that can be obtained from this item, each with its own drop chance.
    /// </summary>
    [DataField]
    public List<ReverseEngineeringRecipeEntry> Recipes = new();
}

/// <summary>
/// A single outcome that can drop from a <see cref="ReverseEngenereableComponent"/>:
/// a technology disk with one recipe, with several recipes, or (when no recipe is set) with nothing.
/// </summary>
[DataDefinition]
public sealed partial class ReverseEngineeringRecipeEntry
{
    /// <summary>
    /// A lathe recipe that is written to the technology disk.
    /// Can be combined with <see cref="Recipes"/>. Leave both empty to make an outcome where nothing drops.
    /// </summary>
    [DataField]
    public ProtoId<LatheRecipePrototype>? Recipe;

    /// <summary>
    /// Several lathe recipes that are all written to the same technology disk.
    /// Can be combined with <see cref="Recipe"/>, duplicates are ignored.
    /// </summary>
    [DataField]
    public List<ProtoId<LatheRecipePrototype>> Recipes = new();

    /// <summary>
    /// Drop chance of this recipe. Treated as a relative weight between all recipes of the item:
    /// one recipe is always picked, so 0.7 and 0.3 mean 70% / 30%, and 1 and 1 mean 50% / 50%.
    /// </summary>
    [DataField]
    public float Chance = 1f;

    /// <summary>
    /// Every distinct recipe that this outcome writes to the disk, <see cref="Recipe"/> first.
    /// Empty if nothing drops.
    /// </summary>
    public List<ProtoId<LatheRecipePrototype>> GetRecipes()
    {
        var result = new List<ProtoId<LatheRecipePrototype>>();
        if (Recipe is { } single)
            result.Add(single);

        foreach (var recipe in Recipes)
        {
            if (!result.Contains(recipe))
                result.Add(recipe);
        }

        return result;
    }
}
