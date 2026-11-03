import { DeleteOutlined, PlusOutlined } from "@ant-design/icons";
import { Alert, Button, Card, Checkbox, Divider, Input, InputNumber, Select, Space, Typography } from "antd";
import { useEffect, useMemo, useState } from "react";
import { apiClient } from "../../providers/apiClient";
import type { FactoryBuilding, FactoryLevelDefinition, FactoryMachine, FactoryRecipe, FactoryTeacherLevel } from "../../types/api";

const buildings: { value: FactoryBuilding; label: string }[] = [
  { value: "Miner", label: "Добытчик" }, { value: "Conveyor", label: "Конвейер" },
  { value: "Merger", label: "Соединитель" }, { value: "Splitter", label: "Разделитель" },
  { value: "Crusher", label: "Дробилка" }, { value: "Smelter", label: "Плавильня" },
  { value: "ChemicalPlant", label: "Химический реактор" }, { value: "Press", label: "Пресс" },
  { value: "Assembler", label: "Сборочный станок" },
];
const recipeBuildings = buildings.filter((building): building is { value: FactoryMachine; label: string } =>
  ["Crusher", "Smelter", "ChemicalPlant", "Press", "Assembler"].includes(building.value));
const blankDefinition = (): FactoryLevelDefinition => ({
  id: crypto.randomUUID(), order: 1, title: "Новая производственная задача", description: "", storyIntro: "", storySuccess: "", objective: "",
  gridSize: 8, tickLimit: 100, deposits: [{ x: 0, y: 3, resource: "Железная руда", quantity: 12, ticksPerItem: 2 }], blockedCells: [],
  deliveryX: 7, deliveryY: 3, allowedBuildings: ["Miner", "Conveyor", "Smelter"],
  recipes: [{ building: "Smelter", inputs: [{ item: "Железная руда", count: 1 }], outputItem: "Железная пластина", outputCount: 1, processingTicks: 2 }],
  targetItem: "Железная пластина", targetCount: 1,
});

function number(value: number | null, fallback: number) { return value ?? fallback; }

export function FactoryLevelForm({ level, onSaved }: { level?: FactoryTeacherLevel; onSaved: (value: FactoryTeacherLevel) => void }) {
  const [value, setValue] = useState<FactoryLevelDefinition>(() => blankDefinition());
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  useEffect(() => { setValue(level ? structuredClone(level.definition) : blankDefinition()); }, [level]);
  const cellMap = useMemo(() => {
    const result = new Map<string, string>();
    value.deposits.forEach(deposit => result.set(`${deposit.x}:${deposit.y}`, "⛏"));
    value.blockedCells.forEach(cell => result.set(`${cell.x}:${cell.y}`, "⛰"));
    result.set(`${value.deliveryX}:${value.deliveryY}`, "📦");
    return result;
  }, [value.blockedCells, value.deposits, value.deliveryX, value.deliveryY]);
  const update = (patch: Partial<FactoryLevelDefinition>) => setValue(current => ({ ...current, ...patch }));
  const save = async () => {
    setSaving(true); setError("");
    try {
      const response = level
        ? await apiClient.request(`/api/teacher/factory-levels/${level.id}`, { method: "PUT", body: JSON.stringify({ expectedVersionId: level.currentVersionId, definition: value }) })
        : await apiClient.request("/api/teacher/factory-levels", { method: "POST", body: JSON.stringify({ definition: value }) });
      onSaved(response as FactoryTeacherLevel);
    } catch (reason) { setError(reason instanceof Error ? reason.message : "Не удалось сохранить производственный уровень."); }
    finally { setSaving(false); }
  };

  return <Space direction="vertical" size="middle" style={{ width: "100%" }}>
    {error && <Alert type="error" showIcon message={error} />}
    <Typography.Paragraph type="secondary">Настройте поле, потоки и рецепты. Ученики смогут соединять конвейеры и станки, распределять поток по веткам и собирать изделие по шагам.</Typography.Paragraph>
    <label>Название<Input value={value.title} maxLength={200} onChange={event => update({ title: event.target.value })} /></label>
    <label>Краткое описание<Input.TextArea rows={2} value={value.description} onChange={event => update({ description: event.target.value })} /></label>
    <label>Вступление к миссии<Input.TextArea rows={2} value={value.storyIntro} onChange={event => update({ storyIntro: event.target.value })} /></label>
    <label>Текст после выполнения<Input.TextArea rows={2} value={value.storySuccess} onChange={event => update({ storySuccess: event.target.value })} /></label>
    <label>Цель для ученика<Input.TextArea rows={2} value={value.objective} onChange={event => update({ objective: event.target.value })} /></label>

    <Card size="small" title="Поле и заказ">
      <Space wrap align="start">
        <label>Размер поля<InputNumber min={2} max={16} value={value.gridSize} onChange={next => update({ gridSize: number(next, value.gridSize) })} /></label>
        <label>Лимит ходов<InputNumber min={1} max={500} value={value.tickLimit} onChange={next => update({ tickLimit: number(next, value.tickLimit) })} /></label>
        <label>Приёмник X<InputNumber min={0} max={15} value={value.deliveryX} onChange={next => update({ deliveryX: number(next, value.deliveryX) })} /></label>
        <label>Приёмник Y<InputNumber min={0} max={15} value={value.deliveryY} onChange={next => update({ deliveryY: number(next, value.deliveryY) })} /></label>
        <label>Деталь<Input value={value.targetItem} onChange={event => update({ targetItem: event.target.value })} /></label>
        <label>Количество<InputNumber min={1} max={999} value={value.targetCount} onChange={next => update({ targetCount: number(next, value.targetCount) })} /></label>
      </Space>
      <Divider orientation="left">Предпросмотр поля</Divider>
      <div aria-label="Предпросмотр производственного поля" style={{ display: "grid", gridTemplateColumns: `repeat(${Math.min(value.gridSize, 16)}, minmax(16px, 1fr))`, gap: 2, maxWidth: 440 }}>
        {Array.from({ length: value.gridSize * value.gridSize }, (_, index) => {
          const x = index % value.gridSize; const y = Math.floor(index / value.gridSize); const marker = cellMap.get(`${x}:${y}`);
          return <div key={`${x}:${y}`} title={marker === "⛏" ? "Месторождение" : marker === "⛰" ? "Препятствие" : marker ? "Приёмник" : `${x}, ${y}`} style={{ aspectRatio: "1", display: "grid", placeItems: "center", border: "1px solid #d8d4ca", background: marker === "⛏" ? "#f8ddb8" : marker === "⛰" ? "#cbc8c1" : marker ? "#d5ead8" : "#faf9f6", fontSize: 12 }}>{marker}</div>;
        })}
      </div>
    </Card>

    <Card size="small" title="Месторождения">
      <Space direction="vertical" style={{ width: "100%" }}>
        {value.deposits.map((deposit, index) => <Space key={index} wrap align="start">
          <InputNumber aria-label="Координата месторождения X" min={0} max={15} value={deposit.x} onChange={next => update({ deposits: value.deposits.map((item, i) => i === index ? { ...item, x: number(next, item.x) } : item) })} />
          <InputNumber aria-label="Координата месторождения Y" min={0} max={15} value={deposit.y} onChange={next => update({ deposits: value.deposits.map((item, i) => i === index ? { ...item, y: number(next, item.y) } : item) })} />
          <Input aria-label="Ресурс" value={deposit.resource} onChange={event => update({ deposits: value.deposits.map((item, i) => i === index ? { ...item, resource: event.target.value } : item) })} />
          <InputNumber aria-label="Запас ресурса" min={1} max={100000} value={deposit.quantity} onChange={next => update({ deposits: value.deposits.map((item, i) => i === index ? { ...item, quantity: number(next, item.quantity) } : item) })} />
          <InputNumber aria-label="Ходов на добычу" min={1} max={500} value={deposit.ticksPerItem} onChange={next => update({ deposits: value.deposits.map((item, i) => i === index ? { ...item, ticksPerItem: number(next, item.ticksPerItem) } : item) })} />
          <Button danger icon={<DeleteOutlined />} aria-label="Удалить месторождение" disabled={value.deposits.length <= 1} onClick={() => update({ deposits: value.deposits.filter((_, i) => i !== index) })} />
        </Space>)}
        <Button icon={<PlusOutlined />} onClick={() => update({ deposits: [...value.deposits, { x: 0, y: 0, resource: "Новый ресурс", quantity: 12, ticksPerItem: 2 }] })}>Добавить месторождение</Button>
        <Typography.Text type="secondary">Поля в строке: X, Y, ресурс, запас, ходов на добычу.</Typography.Text>
      </Space>
    </Card>

    <Card size="small" title="Препятствия на поле">
      <Space direction="vertical" style={{ width: "100%" }}>
        {value.blockedCells.map((cell, index) => <Space key={index} wrap>
          <InputNumber aria-label="Координата препятствия X" min={0} max={15} value={cell.x} onChange={next => update({ blockedCells: value.blockedCells.map((item, i) => i === index ? { ...item, x: number(next, item.x) } : item) })} />
          <InputNumber aria-label="Координата препятствия Y" min={0} max={15} value={cell.y} onChange={next => update({ blockedCells: value.blockedCells.map((item, i) => i === index ? { ...item, y: number(next, item.y) } : item) })} />
          <Button danger icon={<DeleteOutlined />} aria-label="Убрать препятствие" onClick={() => update({ blockedCells: value.blockedCells.filter((_, i) => i !== index) })} />
        </Space>)}
        <Button icon={<PlusOutlined />} onClick={() => update({ blockedCells: [...value.blockedCells, { x: 0, y: 0 }] })}>Добавить препятствие</Button>
        <Typography.Text type="secondary">Препятствия занимают клетку целиком: через них нельзя строить и проводить поток.</Typography.Text>
      </Space>
    </Card>

    <Card size="small" title="Доступные строения">
      <Checkbox.Group value={value.allowedBuildings} options={buildings} onChange={next => update({ allowedBuildings: next as FactoryBuilding[] })} />
    </Card>

    <Card size="small" title="Рецепты станков">
      <Space direction="vertical" style={{ width: "100%" }}>
        {value.recipes.map((recipe, recipeIndex) => <Card key={recipeIndex} size="small" title={`Рецепт ${recipeIndex + 1}`} extra={<Button danger type="text" icon={<DeleteOutlined />} aria-label="Удалить рецепт" onClick={() => update({ recipes: value.recipes.filter((_, i) => i !== recipeIndex) })} />}>
          <Space direction="vertical" style={{ width: "100%" }}>
            <label>Станок<Select value={recipe.building} options={recipeBuildings} onChange={building => update({ recipes: value.recipes.map((item, i) => i === recipeIndex ? { ...item, building: building as FactoryMachine } : item) })} /></label>
            {recipe.inputs.map((input, inputIndex) => <Space key={inputIndex} wrap>
              <Input aria-label="Материал рецепта" value={input.item} onChange={event => updateRecipeInput(value.recipes, recipeIndex, inputIndex, { item: event.target.value }, update)} />
              <InputNumber aria-label="Количество материала" min={1} max={8} value={input.count} onChange={next => updateRecipeInput(value.recipes, recipeIndex, inputIndex, { count: number(next, input.count) }, update)} />
              <Button danger type="text" aria-label="Удалить материал" disabled={recipe.inputs.length <= 1} onClick={() => updateRecipeInputs(value.recipes, recipeIndex, recipe.inputs.filter((_, i) => i !== inputIndex), update)}>Убрать материал</Button>
            </Space>)}
            <Button onClick={() => updateRecipeInputs(value.recipes, recipeIndex, [...recipe.inputs, { item: "Новый материал", count: 1 }], update)}>Добавить входной материал</Button>
            <Space wrap>
              <label>Результат<Input value={recipe.outputItem} onChange={event => updateRecipe(value.recipes, recipeIndex, { outputItem: event.target.value }, update)} /></label>
              <label>Количество<InputNumber min={1} max={4} value={recipe.outputCount} onChange={next => updateRecipe(value.recipes, recipeIndex, { outputCount: number(next, recipe.outputCount) }, update)} /></label>
              <label>Ходов на сборку<InputNumber min={1} max={500} value={recipe.processingTicks} onChange={next => updateRecipe(value.recipes, recipeIndex, { processingTicks: number(next, recipe.processingTicks) }, update)} /></label>
            </Space>
          </Space>
        </Card>)}
        <Button icon={<PlusOutlined />} onClick={() => update({ recipes: [...value.recipes, { building: "Assembler", inputs: [{ item: "Новый материал", count: 1 }], outputItem: "Новая деталь", outputCount: 1, processingTicks: 3 }] })}>Добавить рецепт</Button>
      </Space>
    </Card>
    <Button type="primary" size="large" loading={saving} onClick={() => void save()}>Сохранить новую версию</Button>
  </Space>;
}

function updateRecipe(recipes: FactoryRecipe[], index: number, patch: Partial<FactoryRecipe>, update: (value: Partial<FactoryLevelDefinition>) => void) {
  update({ recipes: recipes.map((recipe, i) => i === index ? { ...recipe, ...patch } : recipe) });
}
function updateRecipeInput(recipes: FactoryRecipe[], recipeIndex: number, inputIndex: number, patch: Partial<FactoryRecipe["inputs"][number]>, update: (value: Partial<FactoryLevelDefinition>) => void) {
  const recipe = recipes[recipeIndex];
  if (!recipe) return;
  updateRecipe(recipes, recipeIndex, { inputs: recipe.inputs.map((input, i) => i === inputIndex ? { ...input, ...patch } : input) }, update);
}
function updateRecipeInputs(recipes: FactoryRecipe[], recipeIndex: number, inputs: FactoryRecipe["inputs"], update: (value: Partial<FactoryLevelDefinition>) => void) {
  updateRecipe(recipes, recipeIndex, { inputs }, update);
}
