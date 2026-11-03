namespace Synapse.Blocks.Models;

public enum FactoryBuildingKind
{
    Miner,
    Conveyor,
    Merger,
    Splitter,
    Crusher,
    Smelter,
    ChemicalPlant,
    Press,
    Assembler
}

public enum FactoryDirection
{
    North,
    East,
    South,
    West
}

/// <summary>A standalone production mission; it is intentionally independent of LevelDefinition.</summary>
public sealed class FactoryLevelDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Order { get; set; }
    public string Title { get; set; } = "Новая производственная задача";
    public string Description { get; set; } = "";
    public string StoryIntro { get; set; } = "";
    public string StorySuccess { get; set; } = "";
    public string Objective { get; set; } = "";
    public int GridSize { get; set; } = 8;
    public int TickLimit { get; set; } = 100;
    public List<FactoryDeposit> Deposits { get; set; } = [];
    public List<FactoryBlockedCell> BlockedCells { get; set; } = [];
    public int DeliveryX { get; set; }
    public int DeliveryY { get; set; }
    public List<FactoryBuildingKind> AllowedBuildings { get; set; } = [
        FactoryBuildingKind.Miner,
        FactoryBuildingKind.Conveyor,
        FactoryBuildingKind.Merger,
        FactoryBuildingKind.Splitter,
        FactoryBuildingKind.Crusher,
        FactoryBuildingKind.Smelter,
        FactoryBuildingKind.ChemicalPlant,
        FactoryBuildingKind.Press,
        FactoryBuildingKind.Assembler
    ];
    public List<FactoryRecipe> Recipes { get; set; } = [];
    public string TargetItem { get; set; } = "";
    public int TargetCount { get; set; } = 1;
}

public sealed class FactoryBlockedCell
{
    public int X { get; set; }
    public int Y { get; set; }
}

public sealed class FactoryDeposit
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Resource { get; set; } = "Железная руда";
    public int Quantity { get; set; } = 12;
    public int TicksPerItem { get; set; } = 2;
}

public sealed class FactoryRecipe
{
    public FactoryBuildingKind Building { get; set; } = FactoryBuildingKind.Smelter;
    public List<FactoryRecipeInput> Inputs { get; set; } = [];
    public string OutputItem { get; set; } = "Железная пластина";
    public int OutputCount { get; set; } = 1;
    public int ProcessingTicks { get; set; } = 3;
}

public sealed class FactoryRecipeInput
{
    public string Item { get; set; } = "";
    public int Count { get; set; } = 1;
}

public sealed class FactoryPlan
{
    public List<FactoryPlacement> Placements { get; set; } = [];
}

public sealed class FactoryPlacement
{
    public int X { get; set; }
    public int Y { get; set; }
    public FactoryBuildingKind Building { get; set; }
    public FactoryDirection Direction { get; set; } = FactoryDirection.East;
}

public sealed record FactorySimulationResult(
    bool Passed,
    int DeliveredCount,
    int TargetCount,
    int TicksRun,
    string Status,
    IReadOnlyList<string> Errors,
    IReadOnlyList<FactoryTickSnapshot> Timeline);

public sealed record FactoryTickSnapshot(
    int Tick,
    int DeliveredCount,
    IReadOnlyList<FactoryItemVisual> Items,
    IReadOnlyList<FactoryMachineVisual> Machines);

public sealed record FactoryItemVisual(int X, int Y, string Item, bool OnConveyor);

public sealed record FactoryMachineVisual(int X, int Y, FactoryBuildingKind Building, int InputCount, int OutputCount, int ProcessingRemaining, IReadOnlyList<FactoryMaterialCount> InputMaterials);

public sealed record FactoryMaterialCount(string Item, int Count);

public static class FactoryCatalog
{
    public static bool IsRecipeMachine(FactoryBuildingKind building) => building is
        FactoryBuildingKind.Crusher or FactoryBuildingKind.Smelter or FactoryBuildingKind.ChemicalPlant
        or FactoryBuildingKind.Press or FactoryBuildingKind.Assembler;

    public static bool IsTransport(FactoryBuildingKind building) => building is
        FactoryBuildingKind.Conveyor or FactoryBuildingKind.Merger or FactoryBuildingKind.Splitter;

    public static string Label(FactoryBuildingKind building) => building switch
    {
        FactoryBuildingKind.Miner => "Добытчик",
        FactoryBuildingKind.Conveyor => "Конвейер",
        FactoryBuildingKind.Merger => "Соединитель",
        FactoryBuildingKind.Splitter => "Разделитель",
        FactoryBuildingKind.Crusher => "Дробилка",
        FactoryBuildingKind.Smelter => "Плавильня",
        FactoryBuildingKind.ChemicalPlant => "Химический реактор",
        FactoryBuildingKind.Press => "Пресс",
        FactoryBuildingKind.Assembler => "Сборочный станок",
        _ => building.ToString()
    };

    public static string Label(FactoryDirection direction) => direction switch
    {
        FactoryDirection.North => "Север",
        FactoryDirection.East => "Восток",
        FactoryDirection.South => "Юг",
        FactoryDirection.West => "Запад",
        _ => direction.ToString()
    };
}
