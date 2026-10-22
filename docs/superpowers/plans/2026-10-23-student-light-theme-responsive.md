# Student Light Theme and Mobile Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give the student-facing application a consistent white-background light theme and make its existing screens usable from 320 CSS pixels through desktop widths.

**Architecture:** Keep the current Razor components, routes, and learning flow. Define light-theme tokens in the student global stylesheet, apply them to the game and shared chrome, and update the existing scoped styles for the level picker and Markdown content. Keep `/sandbox` and the separate teacher frontend outside the new theme.

**Tech Stack:** ASP.NET Core Blazor WebAssembly, Razor scoped CSS, global CSS in `frontend/student/wwwroot/css/app.css`.

**Spec:** `docs/superpowers/specs/2026-10-23-student-light-theme-responsive-design.md`

## Global Constraints

- Use white as the main page and workspace surface, with light neutral gray for secondary panels and canvas contrast.
- Keep the existing orange brand accent for primary actions, active navigation, focus indicators, and progress feedback.
- Preserve the distinct colors that identify programming block types and result states, adjusting their surfaces and text for legibility in the light palette.
- Support narrow widths from 320 CSS pixels without page-level horizontal scrolling.
- At phone widths, present the task first, then the full-width working canvas and controls, followed by the block library and execution results in the existing content order.
- Keep the canvas independently pannable and zoomable. Preserve node placement and connections; do not force the entire page to widen to the desktop canvas size.
- The teacher application in `frontend/teacher` and the student app's developer sandbox (`/sandbox`) are out of scope.

## Review Focus

- **320 px header and level picker:** navigation, selector, and actions fit without page overflow or clipped text; check in Task 1 and Task 2.
- **Canvas on touch-sized screens:** the page stays within the viewport while the canvas still pans, zooms, and displays node connections; check in Task 2.
- **Generated Markdown content:** long code, tables, formulas, and diagrams stay readable and use local scrolling where content itself is wider than the phone; check in Task 3.
- **Long or empty content:** long titles, missing task data, loading, errors, and completion states keep readable contrast and do not cover the primary action; check in Task 1 and Task 3.
- **QR entry on small screens:** the name field, start/resume actions, and error copy fit and remain easy to tap; check in Task 3.

---

### Task 1: Establish the light palette and shared student chrome

**Files:**
- Modify: `frontend/student/wwwroot/css/app.css` — palette tokens, student page/body background, shared header/navigation, common controls, guide, and shared loading/empty states.

**Interfaces:**
- Produces: shared light-theme CSS custom properties for page, surface, border, text, muted text, and accent colors, consumed by Tasks 2 and 3.
- Preserve the existing dark values for `html.sandbox-route` and `.admin-shell`; do not change the teacher frontend.

- [x] Inspect the shared selectors in `app.css` and group student-only overrides so they exclude `html.sandbox-route` and `.admin-shell` where those routes share the stylesheet.
- [x] Define light values for the shared student palette and apply them to the page background, header, navigation, guide cards, buttons, loading and empty states, focus rings, and shared borders/text.
- [x] Check the shared header and guide at 320 px, 390 px, 768 px, and desktop widths, including active navigation and long labels; correct page-level overflow and clipped actions.
- [x] Run `dotnet build Synapse.Blocks.slnx --no-restore`; expected: build succeeds.
- [x] Commit the shared-shell and guide styling as `style(student): add light theme to shared screens`.

### Task 2: Apply the theme and phone layout to the programming workspace

**Files:**
- Modify: `frontend/student/wwwroot/css/app.css` — game toolbar, task panel, workspace, node canvas and nodes, block library, test console, modals, and existing responsive rules.
- Modify: `frontend/student/Components/CaseLevelPicker.razor.css` — level selector trigger, menu, progress, overlay, and phone sizing.
- Modify: `frontend/student/wwwroot/index.html` — bump static and scoped CSS cache keys so released clients load the updated styles.

**Interfaces:**
- Consumes: shared palette variables from Task 1.
- Produces: light game-workspace surfaces and a phone layout that keeps the task before the canvas, then the block library and results.

- [x] Convert the student game surfaces and text to the shared light palette while retaining colored node categories, wire states, success/error meanings, and the orange action accent.
- [x] Refine the phone breakpoints so the task, canvas and its controls, library, and results form one vertical flow; keep canvas scrolling/panning and zoom independent from page scrolling.
- [x] Adjust the level picker overlay and menu for narrow viewports, safe spacing, long level titles, and touch-sized controls.
- [x] Inspect the game at 320 px, 390 px, 768 px, and desktop widths. Confirm page-level horizontal overflow is absent; the zoom control responds at 768 px. Existing canvas pan handlers and connections were preserved but a connection drag was not exercised in the browser.
- [x] Run `dotnet build Synapse.Blocks.slnx --no-restore`; expected: build succeeds.
- [x] Commit the workspace styling as `style(student): adapt game workspace to light theme`.

### Task 3: Finish light and mobile styling for Markdown and QR entry

**Files:**
- Modify: `frontend/student/Components/MarkdownPageContent.razor.css` — Markdown headings, prose, links, code, tables, generated math/diagrams, status messages, and footer.
- Modify: `frontend/student/wwwroot/css/app.css` — QR case-entry card, fields, actions, loading, error, and narrow-screen spacing.

**Interfaces:**
- Consumes: shared palette variables from Task 1.
- Produces: consistent light styling and mobile-safe reading/entry screens without changing content rendering or case behavior.

- [x] Move Markdown page text, borders, code blocks, tables, and status surfaces onto light-theme colors; preserve horizontal scrolling within wide tables, code, formulas, and diagrams.
- [x] Apply the light palette to QR entry, including loading, unavailable, error, and active form states.
- [ ] Inspect live Markdown and QR content at 320 px, 390 px, and desktop widths. The invalid QR token reached the local API but received HTML instead of JSON, which stopped the page before its unavailable/error/form states could render; Markdown-specific rendered content also could not be opened without a valid case. CSS breakpoints and scoped rules were reviewed, and the QR loading state was visually checked at 320 px.
- [x] Run `dotnet build Synapse.Blocks.slnx --no-restore`; expected: build succeeds.
- [x] Commit the content and QR styling as `style(student): finish light theme for learning content`.

## Completion Review

- [x] Review the diff to confirm no files under `frontend/teacher` changed and `/sandbox` retains its existing dark palette. The level-picker theme is scoped to non-sandbox student routes.
- [ ] Check every rendered Markdown/QR acceptance state; the API limitation above prevented this live inspection.
- [x] Do not claim automated test coverage; this plan uses the project build and visual inspection, without adding or running tests.
