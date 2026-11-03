using Synapse.Blocks.Models;

namespace Synapse.Blocks.Services;

/// <summary>Runs a bounded, deterministic production plan against an immutable mission definition.</summary>
public sealed class FactorySimulator
{
    public const int MaxGridSize = 16;
    public const int MaxTicks = 500;
    public const int MaxPlacements = 256;
    private const int MachineBufferSize = 8;
    private const int OutputBufferSize = 4;

    public FactorySimulationResult Run(FactoryLevelDefinition definition, FactoryPlan plan)
    {
        definition ??= new FactoryLevelDefinition();
        plan ??= new FactoryPlan();
        var errors = Validate(definition, plan);
        if (errors.Count > 0)
            return new(false, 0, definition.TargetCount, 0, "План не удалось запустить.", errors, []);

        var recipes = definition.Recipes ?? [];
        var placements = plan.Placements ?? [];
        var recipeByBuilding = recipes.GroupBy(recipe => recipe.Building)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<FactoryRecipe>)group.ToArray());
        var depositsByCoordinate = (definition.Deposits ?? []).ToDictionary(deposit => (deposit.X, deposit.Y), deposit => new FactoryDeposit
        {
            X = deposit.X,
            Y = deposit.Y,
            Resource = deposit.Resource,
            Quantity = deposit.Quantity,
            TicksPerItem = deposit.TicksPerItem
        });
        var cells = placements.ToDictionary(
            placement => (placement.X, placement.Y),
            placement => new CellState(placement, depositsByCoordinate.GetValueOrDefault((placement.X, placement.Y))));
        foreach (var cell in cells.Values)
            if (cell.Building is { } building && FactoryCatalog.IsRecipeMachine(building))
                cell.Recipes = recipeByBuilding.GetValueOrDefault(building) ?? [];

        var deliveryCell = new CellState(definition.DeliveryX, definition.DeliveryY);
        var deliveredCount = 0;
        var timeline = new List<FactoryTickSnapshot>(definition.TickLimit + 1)
        {
            Snapshot(0, deliveredCount, cells.Values)
        };

        for (var tick = 1; tick <= definition.TickLimit && deliveredCount < definition.TargetCount; tick++)
        {
            AdvanceProduction(cells.Values, recipeByBuilding);
            var transfers = ResolveTransfers(cells.Values, definition.GridSize, definition.DeliveryX, definition.DeliveryY, deliveryCell);
            foreach (var transfer in transfers)
                RemoveOutput(transfer.Source);

            foreach (var transfer in transfers)
            {
                switch (transfer.Target.Building)
                {
                    case FactoryBuildingKind.Conveyor:
                        transfer.Target.ConveyorItem = transfer.Item;
                        break;
                    case FactoryBuildingKind.Merger:
                    case FactoryBuildingKind.Splitter:
                        transfer.Target.OutputItems.Enqueue(transfer.Item);
                        break;
                    case { } building when FactoryCatalog.IsRecipeMachine(building):
                        transfer.Target.Inputs[transfer.Item] = transfer.Target.Inputs.GetValueOrDefault(transfer.Item) + 1;
                        break;
                    case null when transfer.Target.IsDelivery:
                        if (string.Equals(transfer.Item, definition.TargetItem, StringComparison.OrdinalIgnoreCase))
                            deliveredCount++;
                        break;
                }

            }

            timeline.Add(Snapshot(tick, deliveredCount, cells.Values));
        }

        var passed = deliveredCount >= definition.TargetCount;
        var status = passed
            ? $"Заказ выполнен: доставлено {deliveredCount} из {definition.TargetCount}."
            : $"Заказ не выполнен: доставлено {deliveredCount} из {definition.TargetCount}.";
        var diagnostics = passed ? Array.Empty<string>() : DiagnoseStall(definition, cells.Values, deliveredCount);
        return new(passed, deliveredCount, definition.TargetCount, timeline.Count - 1, status, diagnostics, timeline);
    }

    public IReadOnlyList<string> Validate(FactoryLevelDefinition definition, FactoryPlan plan)
    {
        definition ??= new FactoryLevelDefinition();
        plan ??= new FactoryPlan();
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(definition.Title) || definition.Title.Trim().Length > 200)
            errors.Add("Уровню нужно название длиной до 200 символов.");
        if (definition.GridSize is < 2 or > MaxGridSize)
            errors.Add($"Размер поля должен быть от 2 до {MaxGridSize} клеток.");
        if (definition.TickLimit is < 1 or > MaxTicks)
            errors.Add($"Лимит хода должен быть от 1 до {MaxTicks}.");
        if (definition.TargetCount is < 1 or > 999 || string.IsNullOrWhiteSpace(definition.TargetItem))
            errors.Add("Укажите целевую деталь и нужное количество от 1 до 999.");
        if (!Inside(definition.GridSize, definition.DeliveryX, definition.DeliveryY))
            errors.Add("Приёмник должен находиться внутри поля.");
        if (definition.Deposits is null || definition.Deposits.Count is < 1 or > MaxGridSize * 4)
            errors.Add("На поле должно быть от 1 до 64 месторождений.");
        else
        {
            var deposits = definition.Deposits.OfType<FactoryDeposit>().ToArray();
            if (deposits.Length != definition.Deposits.Count)
                errors.Add("В списке месторождений есть пустая запись.");
            if (deposits.Any(deposit => !Inside(definition.GridSize, deposit.X, deposit.Y)))
                errors.Add("Месторождение находится за границей поля.");
            if (deposits.GroupBy(deposit => (deposit.X, deposit.Y)).Any(group => group.Count() > 1))
                errors.Add("Два месторождения не могут занимать одну клетку.");
            if (deposits.Any(deposit => string.IsNullOrWhiteSpace(deposit.Resource)
                || deposit.Resource.Trim().Length > 80 || deposit.Quantity is < 1 or > 100_000
                || deposit.TicksPerItem is < 1 or > MaxTicks))
                errors.Add("Проверьте название, запас и скорость месторождений.");
        }

        if (definition.BlockedCells is null || definition.BlockedCells.Count > MaxGridSize * MaxGridSize)
            errors.Add("На поле может быть не больше 256 препятствий.");
        else
        {
            var blockedCells = definition.BlockedCells.OfType<FactoryBlockedCell>().ToArray();
            if (blockedCells.Length != definition.BlockedCells.Count)
                errors.Add("В списке препятствий есть пустая запись.");
            if (blockedCells.Any(cell => !Inside(definition.GridSize, cell.X, cell.Y)))
                errors.Add("Препятствие находится за границей поля.");
            if (blockedCells.GroupBy(cell => (cell.X, cell.Y)).Any(group => group.Count() > 1))
                errors.Add("Препятствия не могут занимать одну клетку дважды.");
            var depositCoordinates = definition.Deposits?.OfType<FactoryDeposit>()
                .Select(deposit => (deposit.X, deposit.Y)).ToHashSet() ?? [];
            if (blockedCells.Any(cell => depositCoordinates.Contains((cell.X, cell.Y))))
                errors.Add("Препятствие не может закрывать месторождение.");
            if (blockedCells.Any(cell => cell.X == definition.DeliveryX && cell.Y == definition.DeliveryY))
                errors.Add("Препятствие не может закрывать приёмник.");
        }

        if (definition.AllowedBuildings is null || definition.AllowedBuildings.Count == 0
            || definition.AllowedBuildings.Any(building => !Enum.IsDefined(building)))
            errors.Add("В уровне должен быть указан допустимый каталог строений.");
        if (definition.Recipes is null || definition.Recipes.Count > 16)
            errors.Add("В уровне может быть не больше 16 рецептов.");
        else
        {
            var recipes = definition.Recipes.OfType<FactoryRecipe>().ToArray();
            if (recipes.Length != definition.Recipes.Count)
                errors.Add("В списке рецептов есть пустая запись.");
            foreach (var recipe in recipes)
            {
                var inputs = recipe.Inputs?.OfType<FactoryRecipeInput>().ToArray() ?? [];
                if (!FactoryCatalog.IsRecipeMachine(recipe.Building)
                    || string.IsNullOrWhiteSpace(recipe.OutputItem) || recipe.OutputItem.Trim().Length > 80
                    || recipe.OutputCount is < 1 or > OutputBufferSize || recipe.ProcessingTicks is < 1 or > MaxTicks
                    || recipe.Inputs is null or { Count: < 1 or > 8 }
                    || inputs.Length != recipe.Inputs.Count
                    || inputs.Any(input => string.IsNullOrWhiteSpace(input.Item) || input.Item.Trim().Length > 80 || input.Count is < 1 or > MachineBufferSize))
                    errors.Add("Проверьте станок, материалы, выход и время рецепта.");
                if (inputs.GroupBy(input => input.Item ?? "", StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                    errors.Add("Каждый материал должен встречаться в рецепте только один раз.");
                if (inputs.Sum(input => (long)input.Count) > MachineBufferSize)
                    errors.Add($"Общий входной запас рецепта не может превышать {MachineBufferSize} предметов.");
            }
        }

        if (plan.Placements is null || plan.Placements.Count > MaxPlacements)
            errors.Add($"План не может содержать больше {MaxPlacements} строений.");
        else
        {
            var placements = plan.Placements.OfType<FactoryPlacement>().ToArray();
            if (placements.Length != plan.Placements.Count)
                errors.Add("В списке строений есть пустая запись.");
            if (placements.Any(placement => !Inside(definition.GridSize, placement.X, placement.Y)))
                errors.Add("Одно из строений находится за границей поля.");
            if (placements.GroupBy(placement => (placement.X, placement.Y)).Any(group => group.Count() > 1))
                errors.Add("В одной клетке может находиться только одно строение.");
            if (placements.Any(placement => !Enum.IsDefined(placement.Building) || !Enum.IsDefined(placement.Direction)))
                errors.Add("У одного из строений указано неизвестное направление или тип.");
            if (definition.AllowedBuildings is not null
                && placements.Any(placement => !definition.AllowedBuildings.Contains(placement.Building)))
                errors.Add("План содержит строение, запрещённое в этом задании.");

            if (definition.Deposits is not null)
            {
                var deposits = definition.Deposits.OfType<FactoryDeposit>().Select(deposit => (deposit.X, deposit.Y)).ToHashSet();
                if (placements.Any(placement => placement.Building == FactoryBuildingKind.Miner
                    && !deposits.Contains((placement.X, placement.Y))))
                    errors.Add("Добытчик должен стоять на клетке месторождения.");
                if (placements.Any(placement => placement.Building != FactoryBuildingKind.Miner
                    && deposits.Contains((placement.X, placement.Y))))
                    errors.Add("На месторождение можно поставить только добытчик.");
            }
            if (placements.Any(placement => placement.X == definition.DeliveryX && placement.Y == definition.DeliveryY))
                errors.Add("Клетка приёмника зарезервирована и не может быть занята строением.");
            var blockedCoordinates = definition.BlockedCells?.OfType<FactoryBlockedCell>().Select(cell => (cell.X, cell.Y)).ToHashSet() ?? [];
            if (placements.Any(placement => blockedCoordinates.Contains((placement.X, placement.Y))))
                errors.Add("Нельзя строить на клетке с препятствием.");
            if (definition.Recipes is not null
                && placements.Any(placement => placement.Building is { } building && FactoryCatalog.IsRecipeMachine(building)
                    && !definition.Recipes.OfType<FactoryRecipe>().Any(recipe => recipe.Building == building)))
                errors.Add("Для установленного станка не задан рецепт.");
        }

        return errors.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static void AdvanceProduction(IEnumerable<CellState> cells, IReadOnlyDictionary<FactoryBuildingKind, IReadOnlyList<FactoryRecipe>> recipes)
    {
        foreach (var cell in cells.OrderBy(cell => cell.Y).ThenBy(cell => cell.X))
        {
            if (cell.Building == FactoryBuildingKind.Miner && cell.Deposit is { Quantity: > 0 } deposit
                && cell.OutputItems.Count < OutputBufferSize)
            {
                cell.MiningProgress++;
                if (cell.MiningProgress >= deposit.TicksPerItem)
                {
                    cell.MiningProgress = 0;
                    deposit.Quantity--;
                    cell.OutputItems.Enqueue(deposit.Resource);
                }
            }

            if (cell.Building is not { } building || !FactoryCatalog.IsRecipeMachine(building)
                || !recipes.TryGetValue(building, out var recipesForMachine))
                continue;

            if (cell.ProcessingRemaining > 0)
            {
                cell.ProcessingRemaining--;
                if (cell.ProcessingRemaining == 0)
                {
                    var activeRecipe = cell.ActiveRecipe!;
                    for (var item = 0; item < activeRecipe.OutputCount; item++) cell.OutputItems.Enqueue(activeRecipe.OutputItem);
                    cell.ActiveRecipe = null;
                }
                continue;
            }

            var recipe = recipesForMachine.FirstOrDefault(candidate => cell.OutputItems.Count + candidate.OutputCount <= OutputBufferSize
                && candidate.Inputs.All(input => cell.Inputs.GetValueOrDefault(input.Item) >= input.Count));
            if (recipe is null)
                continue;

            foreach (var input in recipe.Inputs)
            {
                var remaining = cell.Inputs[input.Item] - input.Count;
                if (remaining == 0) cell.Inputs.Remove(input.Item);
                else cell.Inputs[input.Item] = remaining;
            }
            cell.ActiveRecipe = recipe;
            cell.ProcessingRemaining = recipe.ProcessingTicks;
        }
    }

    private static List<Transfer> ResolveTransfers(
        IEnumerable<CellState> cells,
        int gridSize,
        int deliveryX,
        int deliveryY,
        CellState deliveryCell)
    {
        var orderedCells = cells.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).ToArray();
        var byCoordinate = orderedCells.ToDictionary(cell => (cell.X, cell.Y));
        var optionsBySource = new Dictionary<CellState, List<Transfer>>();

        foreach (var source in orderedCells)
        {
            var item = GetOutput(source);
            if (item is null) continue;
            var directions = source.Building == FactoryBuildingKind.Splitter
                ? SplitterDirections(source.Direction, source.NextSplitterOutlet)
                : [source.Direction];
            var options = new List<Transfer>(directions.Count);
            for (var index = 0; index < directions.Count; index++)
            {
                var (x, y) = Step(source.X, source.Y, directions[index]);
                if (!Inside(gridSize, x, y)) continue;
                var target = byCoordinate.GetValueOrDefault((x, y));
                if (target is null && x == deliveryX && y == deliveryY) target = deliveryCell;
                if (target is null || !CanConnect(source, target, item)) continue;
                options.Add(new Transfer(source, target, item, source.Building == FactoryBuildingKind.Splitter
                    ? (source.NextSplitterOutlet + index) % 2
                    : null));
            }
            if (options.Count > 0) optionsBySource[source] = options;
        }

        // Reserve one-cell belt slots and bounded machine/node buffers in stable grid order.
        var reservations = new Dictionary<CellState, int>();
        var selected = new List<Transfer>();
        foreach (var source in orderedCells)
        {
            if (!optionsBySource.TryGetValue(source, out var options)) continue;
            foreach (var transfer in options)
            {
                var reserved = reservations.GetValueOrDefault(transfer.Target);
                if (!HasRoom(transfer.Target, transfer.Item, reserved)) continue;
                reservations[transfer.Target] = reserved + 1;
                selected.Add(transfer);
                break;
            }
        }

        List<Transfer> FindMovable(IReadOnlyList<Transfer> transfers)
        {
            var selectedBySource = transfers.ToDictionary(transfer => transfer.Source);
            var canMoveMemo = new Dictionary<CellState, bool>();
            var visiting = new HashSet<CellState>();
            bool CanMove(Transfer transfer)
            {
                if (canMoveMemo.TryGetValue(transfer.Source, out var cached)) return cached;
                if (!visiting.Add(transfer.Source)) return false;
                var target = transfer.Target;
                var canMove = target.Building != FactoryBuildingKind.Conveyor || target.ConveyorItem is null
                    || (selectedBySource.TryGetValue(target, out var targetTransfer) && CanMove(targetTransfer));
                visiting.Remove(transfer.Source);
                canMoveMemo[transfer.Source] = canMove;
                return canMove;
            }

            return transfers.Where(CanMove).ToList();
        }

        var movable = FindMovable(selected);
        var fallbackSelected = new HashSet<CellState>();
        while (true)
        {
            var changed = false;
            foreach (var source in orderedCells.Where(cell => cell.Building == FactoryBuildingKind.Splitter))
            {
                if (fallbackSelected.Contains(source)) continue;
                var current = selected.FirstOrDefault(transfer => transfer.Source == source);
                if (current is not null && movable.Contains(current)) continue;
                if (!optionsBySource.TryGetValue(source, out var alternatives)) continue;

                foreach (var alternative in alternatives)
                {
                    if (ReferenceEquals(alternative, current)) continue;
                    var withoutSource = selected.Where(transfer => transfer.Source != source).ToList();
                    var reserved = withoutSource.Count(transfer => transfer.Target == alternative.Target);
                    if (!HasRoom(alternative.Target, alternative.Item, reserved)) continue;

                    var trial = new List<Transfer>(withoutSource) { alternative };
                    var trialMovable = FindMovable(trial);
                    if (!trialMovable.Any(transfer => transfer.Source == source)) continue;

                    selected = trial;
                    movable = trialMovable;
                    fallbackSelected.Add(source);
                    changed = true;
                    break;
                }
            }
            if (!changed) break;
        }

        foreach (var transfer in movable)
            if (transfer.SplitterOutletIndex is { } outletIndex)
                transfer.Source.NextSplitterOutlet = (outletIndex + 1) % 2;
        return movable;
    }

    private static IReadOnlyList<string> DiagnoseStall(
        FactoryLevelDefinition definition,
        IEnumerable<CellState> cells,
        int deliveredCount)
    {
        var orderedCells = cells.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).ToArray();
        var byCoordinate = orderedCells.ToDictionary(cell => (cell.X, cell.Y));
        var blocked = definition.BlockedCells?.OfType<FactoryBlockedCell>()
            .Select(cell => (cell.X, cell.Y)).ToHashSet() ?? [];
        var deposits = definition.Deposits?.OfType<FactoryDeposit>()
            .Select(deposit => (deposit.X, deposit.Y)).ToHashSet() ?? [];
        var diagnostics = new List<string>();

        void Add(string message)
        {
            if (diagnostics.Count < 6 && !diagnostics.Contains(message, StringComparer.Ordinal))
                diagnostics.Add(message);
        }

        foreach (var source in orderedCells)
        {
            var item = GetOutput(source);
            if (item is null) continue;
            var (targetX, targetY) = Step(source.X, source.Y, source.Direction);
            var sourceName = FactoryCatalog.Label(source.Building!.Value);
            var sourceCell = $"{source.X + 1}, {source.Y + 1}";
            var direction = FactoryCatalog.Label(source.Direction);

            if (!Inside(definition.GridSize, targetX, targetY))
            {
                Add($"{sourceName} на клетке {sourceCell}: выход направлен за край поля ({direction}).");
                continue;
            }
            if (blocked.Contains((targetX, targetY)))
            {
                Add($"{sourceName} на клетке {sourceCell}: выход упирается в препятствие на клетке {targetX + 1}, {targetY + 1}.");
                continue;
            }
            if (targetX == definition.DeliveryX && targetY == definition.DeliveryY)
            {
                if (!string.Equals(item, definition.TargetItem, StringComparison.OrdinalIgnoreCase))
                    Add($"Приёмник ждёт «{definition.TargetItem}», а по ленте приходит «{item}».");
                continue;
            }
            if (!byCoordinate.TryGetValue((targetX, targetY), out var target))
            {
                Add(deposits.Contains((targetX, targetY))
                    ? $"Выход на клетке {sourceCell} ведёт к месторождению. Для добычи поставьте на него добытчик."
                    : $"{sourceName} на клетке {sourceCell}: поставьте строение по выходу {direction}.");
                continue;
            }

            var targetCell = $"{target.X + 1}, {target.Y + 1}";
            if (target.Building == FactoryBuildingKind.Conveyor)
            {
                if (target.ConveyorItem is not null)
                    Add($"Конвейер на клетке {targetCell} занят. Проверьте его направление и свободное место дальше по линии.");
                continue;
            }
            if (target.Building is FactoryBuildingKind.Merger or FactoryBuildingKind.Splitter)
            {
                if (target.OutputItems.Count >= OutputBufferSize)
                    Add($"{FactoryCatalog.Label(target.Building.Value)} на клетке {targetCell}: выходной буфер заполнен.");
                continue;
            }
            if (target.Building is { } building && FactoryCatalog.IsRecipeMachine(building))
            {
                if (!target.Recipes.Any(recipe => recipe.Inputs.Any(input => string.Equals(input.Item, item, StringComparison.OrdinalIgnoreCase))))
                    Add($"{FactoryCatalog.Label(building)} на клетке {targetCell} не принимает материал «{item}» по своим рецептам.");
                else if (target.Inputs.Values.Sum() >= MachineBufferSize)
                    Add($"Входной буфер {FactoryCatalog.Label(building).ToLowerInvariant()} на клетке {targetCell} заполнен.");
                continue;
            }
            Add($"{sourceName} на клетке {sourceCell}: направьте выход к конвейеру, станку или приёмнику.");
        }

        foreach (var cell in orderedCells.Where(cell => cell.Building is { } building && FactoryCatalog.IsRecipeMachine(building)))
        {
            var label = FactoryCatalog.Label(cell.Building!.Value);
            var cellName = $"{cell.X + 1}, {cell.Y + 1}";
            if (cell.ProcessingRemaining > 0)
            {
                Add($"{label} на клетке {cellName} ещё работает: осталось {cell.ProcessingRemaining} ходов.");
                continue;
            }
            if (cell.ActiveRecipe is not null || cell.OutputItems.Count > 0 || cell.Recipes.Count == 0) continue;

            var waitingRecipe = cell.Recipes
                .Select(recipe => new
                {
                    Recipe = recipe,
                    Missing = recipe.Inputs
                        .Select(input => (input.Item, Count: input.Count - cell.Inputs.GetValueOrDefault(input.Item)))
                        .Where(input => input.Count > 0)
                        .OrderBy(input => input.Item, StringComparer.OrdinalIgnoreCase)
                        .ToArray()
                })
                .OrderBy(candidate => candidate.Missing.Sum(input => input.Count))
                .ThenBy(candidate => candidate.Recipe.OutputItem, StringComparer.OrdinalIgnoreCase)
                .First();
            if (waitingRecipe.Missing.Length > 0)
            {
                var missing = string.Join(", ", waitingRecipe.Missing.Select(input => $"{input.Count} × {input.Item}"));
                Add($"{label} на клетке {cellName} ждёт {missing}. Подведите нужные материалы конвейерами к станку.");
            }
        }

        foreach (var miner in orderedCells.Where(cell => cell.Building == FactoryBuildingKind.Miner && cell.Deposit is { Quantity: <= 0 }))
            Add($"Месторождение исчерпано: добытчик на клетке {miner.X + 1}, {miner.Y + 1} больше не производит сырьё.");

        if (diagnostics.Count == 0)
        {
            Add(orderedCells.Length == 0
                ? "Поставьте добытчик на месторождение и соедините подходящие станки с приёмником."
                : $"Доставлено {deliveredCount} из {definition.TargetCount}. Проверьте запас сырья и пропускную способность маршрута.");
        }
        return diagnostics;
    }

    private static bool CanConnect(CellState source, CellState target, string item)
    {
        if (target.Building == FactoryBuildingKind.Conveyor) return true;
        if (target.Building is FactoryBuildingKind.Merger or FactoryBuildingKind.Splitter)
            return FactoryCatalog.IsTransport(source.Building ?? FactoryBuildingKind.Miner)
                && source.Building != FactoryBuildingKind.Miner;
        if (target.Building is { } building && FactoryCatalog.IsRecipeMachine(building))
            return FactoryCatalog.IsTransport(source.Building ?? FactoryBuildingKind.Miner)
                && target.Recipes.Any(recipe => recipe.Inputs.Any(input => string.Equals(input.Item, item, StringComparison.OrdinalIgnoreCase)));
        return target.IsDelivery && FactoryCatalog.IsTransport(source.Building ?? FactoryBuildingKind.Miner)
            && source.Building != FactoryBuildingKind.Miner;
    }

    private static bool HasRoom(CellState target, string item, int reserved)
    {
        return target.Building switch
        {
            FactoryBuildingKind.Conveyor => reserved == 0,
            FactoryBuildingKind.Merger or FactoryBuildingKind.Splitter => target.OutputItems.Count + reserved < OutputBufferSize,
            { } building when FactoryCatalog.IsRecipeMachine(building) =>
                target.Inputs.Values.Sum() + reserved < MachineBufferSize
                && target.Recipes.Any(recipe => recipe.Inputs.Any(input => string.Equals(input.Item, item, StringComparison.OrdinalIgnoreCase))),
            null when target.IsDelivery => true,
            _ => false
        };
    }

    private static IReadOnlyList<FactoryDirection> SplitterDirections(FactoryDirection direction, int firstOutlet)
    {
        var outlets = new[] { direction, TurnRight(direction) };
        return [outlets[firstOutlet], outlets[1 - firstOutlet]];
    }

    private static FactoryTickSnapshot Snapshot(int tick, int delivered, IEnumerable<CellState> cells)
    {
        var orderedCells = cells.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).ToArray();
        var items = new List<FactoryItemVisual>();
        var machines = new List<FactoryMachineVisual>();
        foreach (var cell in orderedCells)
        {
            if (cell.ConveyorItem is not null)
                items.Add(new(cell.X, cell.Y, cell.ConveyorItem, true));
            foreach (var item in cell.OutputItems)
                items.Add(new(cell.X, cell.Y, item, false));
            if (cell.Building is { } building && (FactoryCatalog.IsRecipeMachine(building)
                || building is FactoryBuildingKind.Merger or FactoryBuildingKind.Splitter))
                machines.Add(new(cell.X, cell.Y, building, cell.Inputs.Values.Sum(), cell.OutputItems.Count, cell.ProcessingRemaining,
                    cell.Inputs.OrderBy(input => input.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(input => new FactoryMaterialCount(input.Key, input.Value)).ToArray()));
        }
        return new(tick, delivered, items, machines);
    }

    private static string? GetOutput(CellState cell) => cell.Building == FactoryBuildingKind.Conveyor
        ? cell.ConveyorItem
        : cell.OutputItems.TryPeek(out var item) ? item : null;

    private static void RemoveOutput(CellState cell)
    {
        if (cell.Building == FactoryBuildingKind.Conveyor) cell.ConveyorItem = null;
        else if (cell.OutputItems.Count > 0) cell.OutputItems.Dequeue();
    }

    private static FactoryDirection TurnRight(FactoryDirection direction) => direction switch
    {
        FactoryDirection.North => FactoryDirection.East,
        FactoryDirection.East => FactoryDirection.South,
        FactoryDirection.South => FactoryDirection.West,
        _ => FactoryDirection.North
    };

    private static (int X, int Y) Step(int x, int y, FactoryDirection direction) => direction switch
    {
        FactoryDirection.North => (x, y - 1),
        FactoryDirection.East => (x + 1, y),
        FactoryDirection.South => (x, y + 1),
        FactoryDirection.West => (x - 1, y),
        _ => (x, y)
    };

    private static bool Inside(int gridSize, int x, int y) => x >= 0 && y >= 0 && x < gridSize && y < gridSize;

    private sealed class CellState
    {
        public CellState(FactoryPlacement placement, FactoryDeposit? deposit)
        {
            X = placement.X;
            Y = placement.Y;
            Building = placement.Building;
            Direction = placement.Direction;
            Deposit = deposit;
        }

        public CellState(int x, int y)
        {
            X = x;
            Y = y;
            IsDelivery = true;
        }

        public int X { get; }
        public int Y { get; }
        public FactoryBuildingKind? Building { get; }
        public FactoryDirection Direction { get; }
        public FactoryDeposit? Deposit { get; }
        public Queue<string> OutputItems { get; } = new();
        public Dictionary<string, int> Inputs { get; } = new(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyList<FactoryRecipe> Recipes { get; set; } = [];
        public FactoryRecipe? ActiveRecipe { get; set; }
        public string? ConveyorItem { get; set; }
        public int MiningProgress { get; set; }
        public int ProcessingRemaining { get; set; }
        public int NextSplitterOutlet { get; set; }
        public bool IsDelivery { get; set; }
    }

    private sealed record Transfer(CellState Source, CellState Target, string Item, int? SplitterOutletIndex);
}
