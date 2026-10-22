# Student Light Theme and Mobile Layout

## Goal

Give the student-facing application a clear light appearance with white page backgrounds and make its existing screens usable on narrow mobile viewports. Keep the current product structure and learning flows.

## Scope

Included screens in `frontend/student`:

- Main game and student programming workspace (`/game`), including the task, node canvas, block library, and execution results.
- Learning guide (`/guide`) and Markdown learning content rendered in the game flow.
- Case entry by QR or shared link (`/case/{Token}`).
- Shared navigation, loading, empty, modal, and completion states used by these screens.

The teacher application in `frontend/teacher` and the student app's developer sandbox (`/sandbox`) are out of scope.

## Visual direction

- Use white as the main page and workspace surface, with light neutral gray for secondary panels and canvas contrast.
- Use dark, readable text and subtle gray borders/shadows to separate cards, controls, and panels.
- Keep the existing orange brand accent for primary actions, active navigation, focus indicators, and progress feedback.
- Preserve the distinct colors that identify programming block types and result states, adjusting their surfaces and text for legibility in the light palette.
- Apply the light palette consistently to QR entry, loading, dialogs, and completion states so the student does not encounter isolated dark screens.

## Mobile behavior

- Support narrow widths from 320 CSS pixels without page-level horizontal scrolling.
- Keep navigation and the level selector reachable without crowding the header; allow compact wrapping or stacking where needed.
- At phone widths, present the task first, then the full-width working canvas and controls, followed by the block library and execution results in the existing content order.
- Keep the canvas independently pannable and zoomable. Preserve node placement and connections; do not force the entire page to widen to the desktop canvas size.
- Make forms, buttons, dialogs, and cards fit the viewport, with comfortable touch targets and no clipped actions.
- Retain the existing wider-screen multi-panel layout where it remains usable.

## Implementation approach

Update the existing student stylesheet and component-scoped styles where needed. Centralize the student color palette in CSS variables and migrate the student-facing surfaces and controls to those variables. Refine the existing responsive breakpoints and layout rules without changing game logic, routes, data, or the teacher application.

## Acceptance criteria

1. Student game, guide, Markdown content, QR entry, loading, and modal states use a coherent light palette with a white main background.
2. Text, control boundaries, focus states, block-type colors, and result states remain readable on light surfaces.
3. At 320, 390, 768, and desktop viewport widths, student screens fit the viewport without page-level horizontal overflow or clipped primary controls.
4. On a phone, the task, canvas, block library, and results remain usable in a clear vertical order; canvas panning and zooming still work.
5. Desktop game and guide layouts retain their existing information hierarchy and multi-panel composition where applicable.
6. Teacher screens and `/sandbox` retain their current appearance and behavior.
