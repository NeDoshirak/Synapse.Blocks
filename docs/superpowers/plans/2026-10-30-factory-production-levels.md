# Производственные уровни — план реализации

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Добавить самостоятельные уровни производственных цепочек, добавить их отдельным типом в наборы и предоставить готовые задания для демонстрации.

**Architecture:** Модели и детерминированный симулятор фабрики живут в `Synapse.Blocks.Core` отдельно от блочной игры. Каталог/версии имеют отдельные таблицы и API. Набор и попытка получают отдельные ссылки типа `factory`, а ученик открывает новый экран и отправляет фабричный план на отдельную серверную оценку.

**Tech Stack:** .NET 10, ASP.NET Core Minimal APIs, EF Core/PostgreSQL, Blazor WebAssembly, React/TypeScript/Ant Design, Docker Compose.

**Spec:** `docs/superpowers/specs/2026-10-30-factory-production-levels-design.md`

## Global Constraints

- Не менять `LevelDefinition`, старый блочный редактор/исполнитель и существующий формат payload блочной оценки.
- Серверная симуляция сохранённой версии сценария является основанием для зачёта.
- Максимальный размер сетки — 16 × 16; миссия может выполнять максимум 500 тиков.
- Фабричные версии должны быть закреплены в шагах попытки; старые попытки сохраняют прежнее поведение.
- Seed каталога и демонстрационного набора идемпотентен и не перезаписывает ручные изменения.
- Применять текущие незакоммиченные изменения пользователя в ученической теме без их отката.

## Review Focus

- Направление ленты и машины задаёт единственный выход; вход машины приходит только с ленты, направленной в машину. Закрепить это на уровне симулятора и доступных подсказок.
- Снимок плана тика исключает перемещение предмета через несколько клеток за ход. Проверить общую функцию симулятора, используемую клиентом и сервером.
- Две входящие ленты не должны размножать или терять предмет при конфликте; порядок выигрыша определяется координатами источника сверху вниз и слева направо.
- Слишком крупное поле, слишком длинный прогон и переполненный JSON должны отклоняться серверными валидаторами.
- В смешанном наборе с блоковым уровнем, фабрикой и Markdown последовательность, блокировка и завершение попытки должны учитывать фабричный шаг.

## Карта файлов

- `shared/Synapse.Blocks.Core/Models/FactoryModels.cs` — отдельные определения фабричного уровня, плана, направлений, зданий, рецептов и результатов.
- `shared/Synapse.Blocks.Core/Services/FactorySimulator.cs` — общий детерминированный пошаговый симулятор.
- `backend/Synapse.Blocks.Api/Data/Entities/FactoryTeacherLevel.cs`, `FactoryLevelVersionEntity.cs` — отдельные сущности каталога и снимков.
- `backend/Synapse.Blocks.Api/FactoryLevels/*` и `Contracts/FactoryLevels/*` — валидация, версии, CRUD и seed-контент.
- `backend/Synapse.Blocks.Api/Data/Entities/CaseContentItem.cs`, `AttemptStep.cs`, `AppDbContext.cs`, новая EF migration — ссылки на фабричные версии.
- `backend/Synapse.Blocks.Api/Cases/CaseService.cs`, `Students/AttemptService.cs`, `Contracts/*`, `ShareLinkService.cs`, endpoints — валидация, снимки попыток и передача отдельного определения.
- `backend/Synapse.Blocks.Api/Students/FactoryEvaluationService.cs`, endpoint в `StudentAttemptEndpoints.cs` — отдельная серверная оценка.
- `frontend/student/Components/FactoryLevelView.razor` и стили — самостоятельное поле, инвентарь, панель миссии и визуализация тиков.
- `frontend/student/Pages/Home.razor`, `Services/StudentCaseStore.cs`, `Models/*`, `Serialization/AppJsonSerializerContext.cs` — новый тип шага и маршрутизация к экрану.
- `frontend/teacher/src/pages/factory-levels/*`, `components/factory-levels/*`, `App.tsx`, `types/api.ts` — отдельный каталог и редактор сценариев.
- `frontend/teacher/src/components/cases/CaseSectionsEditor.tsx`, `pages/cases/edit.tsx`, `types/api.ts` — фабричный контент в наборе.
- `backend/Synapse.Blocks.Api/Data/Migrations/*`, `README.md` и Docker deployment — миграция, стартовые задания и инструкции.

## Задачи

### Task 1: Независимая модель и симулятор

**Files:**
- Create: `shared/Synapse.Blocks.Core/Models/FactoryModels.cs`
- Create: `shared/Synapse.Blocks.Core/Services/FactorySimulator.cs`
- Modify: `shared/Synapse.Blocks.Core/Synapse.Blocks.Core.csproj`

**Interfaces:**
- Produces `FactoryLevelDefinition`, `FactoryPlan`, `FactorySimulationResult` and `FactorySimulator.Run(FactoryLevelDefinition, FactoryPlan)` for both clients.
- Supports source miners on deposits, directional belts, recipe machines with bounded buffers and fixed delivery cells.

- [x] Add the independent model and deterministic simulator. Respect 16 × 16, 500 ticks and bounded plan sizes; run `dotnet build shared/Synapse.Blocks.Core/Synapse.Blocks.Core.csproj`.
- [x] Review tick phases against the spec and ensure item transfers are computed before any cell is mutated.

### Task 2: Factory catalog API, versioning, validation and migration

**Files:**
- Create: `backend/Synapse.Blocks.Api/Data/Entities/FactoryTeacherLevel.cs`
- Create: `backend/Synapse.Blocks.Api/Data/Entities/FactoryLevelVersionEntity.cs`
- Create: `backend/Synapse.Blocks.Api/Contracts/FactoryLevels/FactoryLevelRequests.cs`
- Create: `backend/Synapse.Blocks.Api/Contracts/FactoryLevels/FactoryLevelDtos.cs`
- Create: `backend/Synapse.Blocks.Api/FactoryLevels/FactoryLevelDefinitionValidator.cs`
- Create: `backend/Synapse.Blocks.Api/FactoryLevels/FactoryLevelService.cs`
- Create: `backend/Synapse.Blocks.Api/Endpoints/TeacherFactoryLevelEndpoints.cs`
- Modify: `backend/Synapse.Blocks.Api/Data/AppDbContext.cs`
- Modify: `backend/Synapse.Blocks.Api/Program.cs`
- Create migration under: `backend/Synapse.Blocks.Api/Data/Migrations/`

**Interfaces:**
- CRUD routes under `/api/teacher/factory-levels` accept/return a separate `FactoryLevelDefinition` and use optimistic version updates.
- Per-owner starter catalog creation is idempotent and leaves edited versions intact.

- [x] Add catalog entities and EF mappings; create a migration and run `dotnet build backend/Synapse.Blocks.Api/Synapse.Blocks.Api.csproj`.
- [x] Implement validation and endpoints with ownership checks and 1 MiB definition limit; build API.
- [x] Add factory seed definitions and ensure they are inserted once per teacher.

### Task 3: Factory steps in case authoring and attempt snapshots

**Files:**
- Modify: `backend/Synapse.Blocks.Api/Data/Entities/CaseContentItem.cs`
- Modify: `backend/Synapse.Blocks.Api/Data/Entities/AttemptStep.cs`
- Modify: `backend/Synapse.Blocks.Api/Data/AppDbContext.cs` and migration
- Modify: `backend/Synapse.Blocks.Api/Contracts/Cases/CaseDtos.cs`
- Modify: `backend/Synapse.Blocks.Api/Contracts/Students/StudentDtos.cs`
- Modify: `backend/Synapse.Blocks.Api/Cases/CaseService.cs`
- Modify: `backend/Synapse.Blocks.Api/Students/AttemptService.cs`
- Modify: `backend/Synapse.Blocks.Api/Cases/ShareLinkService.cs`

**Interfaces:**
- `CaseContentItemInput`/`CaseContentItemDto` support an optional `FactoryLevelVersionId`; exactly one version reference is allowed for `level`, `factory` or `markdown`.
- Student `factory` step carries `FactoryLevelDefinition` and immutable `FactoryLevelVersionId`; attempt completion uses `AttemptStep.Completed`.

- [x] Extend database reference constraints, foreign keys, unique indexes and migrations for the `factory` kind.
- [x] Extend case validation, ownership checks, DTO mapping and attempt snapshot creation/loading.
- [x] Run `dotnet build Synapse.Blocks.slnx` and inspect the migration SQL for unchanged old references.

### Task 4: Separate server evaluation path

**Files:**
- Create: `backend/Synapse.Blocks.Api/Students/FactoryEvaluationService.cs`
- Modify: `backend/Synapse.Blocks.Api/Endpoints/StudentAttemptEndpoints.cs`
- Modify: `backend/Synapse.Blocks.Api/Program.cs`
- Modify: student API DTO contracts if required

**Interfaces:**
- `POST /api/student/cases/{token}/attempts/{attemptId}/factory/{factoryLevelVersionId}/evaluate` accepts `FactoryPlan`.
- Service verifies attempt/case/version/step, runs the shared simulator against the saved snapshot, and marks only that step complete when the target count is delivered.

- [x] Add a separate route and result type; preserve the existing block evaluation route and body.
- [x] Enforce 256 KiB request, placement count and tick limits; run full solution build.

### Task 5: Teacher factory catalog and mixed case editor

**Files:**
- Create: `frontend/teacher/src/pages/factory-levels/list.tsx`
- Create: `frontend/teacher/src/pages/factory-levels/edit.tsx`
- Create: `frontend/teacher/src/components/factory-levels/FactoryLevelForm.tsx`
- Modify: `frontend/teacher/src/App.tsx`
- Modify: `frontend/teacher/src/types/api.ts`
- Modify: `frontend/teacher/src/pages/cases/edit.tsx`
- Modify: `frontend/teacher/src/components/cases/CaseSectionsEditor.tsx`

**Interfaces:**
- Separate `/factory-levels` and `/factory-levels/:id` admin routes manage scenarios.
- Case section drafts retain the selected content kind and corresponding version ID when moving, saving or reloading.

- [x] Add factory list and form navigation; allow editing board size, deposits, obstacles, recipes, delivery target, tick limit and supported buildings.
- [x] Add factory-level selection to the case editor, showing a distinct icon/tag and rejecting duplicate versions in client state.
- [x] Run teacher production build and scoped lint on changed files; full lint also has an unrelated existing warning in `src/pages/password-reset.tsx`.

### Task 6: Student factory game and route progression

**Files:**
- Create: `frontend/student/Components/FactoryLevelView.razor`
- Create: `frontend/student/Components/FactoryLevelView.razor.css`
- Modify: `frontend/student/Pages/Home.razor`
- Modify: `frontend/student/Services/StudentCaseStore.cs`
- Modify: `frontend/student/Models/StudentCaseDtos.cs`
- Modify: `frontend/student/Models/CaseMenuItem.cs`
- Modify: `frontend/student/Serialization/AppJsonSerializerContext.cs`
- Modify: `frontend/student/wwwroot/css/app.css`

**Interfaces:**
- `FactoryLevelView` consumes the separate definition and emits a `FactoryPlan`; it runs the shared simulator for preview and progress display.
- Home selects factory steps by `StepId`, saves server results through the new route, and refreshes sequential menu completion.

- [x] Render square grid, deposits, obstacles, delivery tile, directional placement/rotation, building palette, start/step controls, tick counter and outcome details.
- [x] Route factory steps in the case menu and preserve mixed sequence, locked-step state and case completion behavior.
- [x] Run `dotnet build frontend/student/Synapse.Blocks.csproj` and inspect mobile and light/system theme styles.

### Task 7: Demo missions, demonstration set, deployment and handoff

**Files:**
- Create: factory demo catalog seed and idempotent demo-set provisioner under `backend/Synapse.Blocks.Api/FactoryLevels/`
- Modify: any user seed marker/migration required by the provisioner
- Modify: `README.md`
- Modify: `docker-compose.yml` only if migration/bootstrap behavior requires it

- [x] Provide four Russian-language missions that teach ore mining, smelting, routing, and a multi-input part recipe.
- [x] Create a per-owner published demo case named `Инженерный факультет: производственные цепочки` without replacing owner edits or duplicating it.
- [x] Build API, teacher, and student containers; start Compose, verify readiness and open the public `/factory-demo` route in browser. The first chain was assembled and delivered its requested part. The authenticated teacher case-list provisioning trigger itself remains unexercised until teacher sign-in.
- [x] Run `git diff --check`, inspect working-tree changes and preserve all pre-existing user modifications, including student theme/renderer edits and `.idea/`.
- [x] Do not run or add automated test suites in this task; this session's instruction limits that, so report build and live smoke checks separately.

### Task 8: Directional transport, junctions and splitters

**Files:**
- Modify: `shared/Synapse.Blocks.Core/Models/FactoryModels.cs`
- Modify: `shared/Synapse.Blocks.Core/Services/FactorySimulator.cs`
- Modify: `frontend/teacher/src/types/api.ts`
- Modify: `frontend/teacher/src/components/factory-levels/FactoryLevelForm.tsx`

**Interfaces:**
- `FactoryBuildingKind` adds `Merger` and `Splitter`; recipe-machine classification comes from `FactoryCatalog`.
- `FactorySimulator` keeps deterministic one-cell movement, merges inputs into a bounded queue, and alternates a splitter's forward/right outlets while preserving buffered items.

- [ ] Model connection behavior and transport classifications. Conveyor direction is its output; a merger accepts multiple outputs; a splitter routes forward/right; rotation remains clockwise.
- [ ] Accept recipes for each processing machine and apply the same server/client simulator rules to expanded machine types.
- [ ] Extend teacher building and recipe selectors for transport nodes and all processing machines.
- [ ] Build shared/backend/teacher projects without adding or running automated tests.

### Task 9: Industrial visuals and extended learning set

**Files:**
- Create: `frontend/student/Components/FactoryBuildingVisual.razor`
- Create: `frontend/student/Components/FactoryBuildingVisual.razor.css`
- Modify: `frontend/student/Components/FactoryLevelView.razor`
- Modify: `frontend/student/Components/FactoryLevelView.razor.css`
- Modify: `backend/Synapse.Blocks.Api/FactoryLevels/StarterFactoryLevels.json`
- Modify: `frontend/student/Pages/FactoryDemoPage.razor`
- Modify: `README.md`

**Interfaces:**
- The SVG visual consumes a building kind, direction, connected port directions and active state.
- The student board renders connected transport paths to adjacent machines and keeps rotation, playback and server evaluation behavior intact.

- [ ] Render real conveyor joins, machine input/output ports and recognizable industrial SVG bodies for every building kind.
- [ ] Add splitter/joiner teaching mission and advanced multi-machine recipe mission; preserve the original four missions.
- [ ] Build and run the current Docker Compose services, check `/health/ready`, and inspect the live `/factory-demo` in the browser.
- [ ] Run `git diff --check`; do not add or run automated test suites unless separately requested.

## Execution notes

- The user explicitly requested continuous execution and no clarification. Use inline execution and resolve routine details from this design.
- The user clarified that production levels must be separate from the old level format.
- The current checkout contains user changes in student theme styles and `.idea/`; do not revert or stage them.
- Automated tests are intentionally omitted from this plan due to the higher-level instruction for this session. Builds, migration checks and an end-to-end browser smoke check remain planned.
