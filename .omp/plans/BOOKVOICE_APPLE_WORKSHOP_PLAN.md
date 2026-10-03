# BookVoice Apple-Inspired All-in-One Creator Workshop Redesign

## Context

BookVoice is a Windows-first, local-first React/Vite + FastAPI application for importing or scanning books, reading/listening with local Chatterbox narration, creating cloned voices, converting recordings, repairing phrases, and exporting portable `.bookvoice`/M4B outputs. The current foundation is strong: centralized API calls, server-owned book/project persistence, device-scoped Studio ownership, cancellation-aware streaming narration, semantic CSS tokens, reduced-motion support, and extensive tests.

The product still feels like several equal feature workspaces rather than one coherent app. Home presents Scan and Studio beside the main listening task, Reader is visually less complete than its promise, Studio is a capable workbench but its hierarchy is inconsistent, Library rows lack book-like identity, and several current documentation claims are ahead of the rendered Reader. This pass will keep the all-in-one creator-studio direction selected for this project: Home, Library, Scan, Reader, and Studio remain first-class destinations with equal access and clear creation workflows, while the UI makes their different jobs immediately understandable.

Official research supports this direction without copying Apple assets or exact layouts. Apple’s HIG prioritizes content over chrome, consistent mental models across adaptive layouts, concise feedback, purposeful motion, 44-point hit regions, accessibility, and materials reserved for genuinely floating surfaces. Apple Books demonstrates the player pattern to borrow: current section, playhead, play/pause, scrub, skip, speed, sleep timer, chapter navigation, and a mini-player. The implementation will use Apple-inspired interaction quality with BookVoice’s own Vellum & Signal identity, not Apple trademarks, proprietary fonts, or a visual clone.

Sources: `README.md`; `https://github.com/hussamsoft/bookvoice`; `https://api.github.com/repos/hussamsoft/bookvoice`; `https://api.github.com/repos/hussamsoft/bookvoice/releases/latest`; `https://developer.apple.com/design/human-interface-guidelines/`; `https://developer.apple.com/design/human-interface-guidelines/motion`; `https://developer.apple.com/design/human-interface-guidelines/accessibility`; `https://support.apple.com/guide/iphone/iphac1971248/ios`.

## Approach

### 1. Reconcile the product contract before changing presentation

- Update `README.md`, `CHANGELOG.md`, `tasks/todo.md`, `frontend/src/components/reader/CONTRACT.md`, and `frontend/src/components/reader/PARITY.md` so each advertised capability maps to a real symbol or is explicitly labeled deferred. Remove stale `?reader=old` rollback language and claims that Reader currently restores transcript highlighting, click-to-pronounce, voice/language controls, or in-reader book actions when those controls are not rendered.
- Add a current capability table to the Reader contract: supported now, intentionally deferred, and dependent on real timing data. The UI must not simulate unavailable word timing.
- Correct the known scanner translation contract in `frontend/src/utils/api.js` and `frontend/src/components/TextEditor.jsx`: choose one response shape (`translatedText`) end-to-end, with a successful-translation test.
- Mount the existing `frontend/src/components/UpdateBanner.jsx` in `frontend/src/App.jsx` so the documented update flow is reachable; retain the existing install confirmation and capability checks.
- Pass the active `bookId` from `Reader` into `useReaderNarration` generation so successful reader narration can be promoted into durable prepared-book audio rather than always using `bookId: null`.
- Stabilize prepared-book progress identity in `frontend/src/utils/bookFiles.js` and `frontend/src/components/reader/Reader.jsx`: use the stable server `book.id` for prepared books; keep file fingerprinting only for genuinely local uploads.

### 2. Establish the Vellum & Signal visual system in the existing token architecture

- Keep vanilla CSS, `Button`, `StatusBanner`, the shared `usePopoverMenu`, the existing theme hook, and the semantic token architecture. Do not add Tailwind, a component framework, or a second state-management system.
- Replace the current five-palette aurora-first presentation with two first-class modes: **Paper** (default light) and **Night** (default dark). Keep the existing palette storage key readable by mapping legacy palette values to Paper or Night during theme bootstrap; the Settings UI will expose the two modes plus a compact accent choice rather than a 5×3 radio matrix.
- Redefine the semantic token values in `frontend/src/styles/tokens.css` around these exact defaults: Paper background `#F7F5F1`, raised/card surface `#FFFFFF`, primary ink `#211F1B`, secondary ink `#6C6963`, hairline `rgba(33,31,27,.10)`, interactive Action `#3A5A78`, live Signal `#2C5D5A`, and destructive Live `#A03A2E`. Night maps background `#161513`, card `#1E1C19`, primary ink `#ECE9E3`, Action `#9DBBD6`, Signal `#7FB8AE`, and Live `#C96A5D`; all light/dark pairs must pass the existing contrast tests.
- Keep Literata for reading, DM Sans for UI, Space Grotesk for display/brand moments, IBM Plex Mono for timecodes, and Noto Naskh Arabic for Arabic/RTL. Use heading leading tokens (`1.2–1.25`) and body leading (`1.6`) so typography creates hierarchy before color is used.
- Use material treatment only for content that floats over moving/overlapping content: popovers, sheets, dialogs, and the fixed compact transport. Persistent shell chrome and the reading stage use solid surfaces with hairline separation. Preserve `--shadow-overlay`, `--shadow-pop`, and border-over-shadow rules.
- Reserve Signal for live voice: playing transport, current word/recording/waveform feedback, and live progress. Action remains the solid interactive fill. Live-red remains recording/destructive only. Do not add decorative gradients behind reading text.
- Standardize spacing with existing `--gap-inline`, `--gap-stack`, `--gap-section`, `--gap-group`, and `--space-*` tokens; do not introduce a second spacing scale. Standardize semantic type tokens already present in `tokens.css` and use `.empty-state`/`.loading-state` as the shared empty/loading grammar.
- Update `frontend/src/styles/styles-parity.test.js` only where the new two-mode Settings control or new component classes require explicit selectors; retain its existing orphan-class guard.

### 3. Rebuild the app shell and navigation hierarchy without removing creator workflows

- In `frontend/src/App.jsx`, retain all six states (`home`, `library`, `reader`, `scan`, `studio`, `settings`) and lazy boundaries. Make `contextTitle` include the current book name in Reader and the active project name in Studio; keep the engine status chip as secondary telemetry rather than the page identity.
- In `frontend/src/components/shell/Sidebar.jsx`, keep Home, Library, Scan, Studio, and Settings as stable destinations, but render two labeled groups: **Listen** (Home, Library) and **Create** (Scan, Studio). Settings remains in the secondary footer. This gives the all-in-one creator model without allowing all destinations to look like the same kind of task.
- In `frontend/src/components/shell/HomeView.jsx`, keep one useful page heading and the returning-user continue section first. Use one dominant “Continue listening” row for the last active book when available, then a balanced three-action row for **Add a book**, **Scan pages**, and **Open Studio**. For a first-run user with no books, use the same actions as the empty state and avoid a marketing-only hero that delays the actual task.
- In `frontend/src/components/shell/LibraryView.jsx`, keep the existing `usePreparedLibrary`, `PreparedBookRow`, and `useBookActions` contracts. Make the whole row the open target, show a deterministic local cover fallback based on title/source type when no cover exists, show preparation state inline, and keep prepare/save/export in one trailing overflow menu. Add the existing backend delete capability through `api.js` and a confirmation action in the row menu so prepared books can be removed intentionally.
- In `frontend/src/components/shell/TopBar.jsx`, replace the generic page title with a contextual title when Reader or Studio is active. Preserve the current engine status, theme toggle, and accessible labels.

### 4. Make Library and Home feel like a personal book library

- Extend `frontend/src/components/shell/PreparedBookRow.jsx` into the shared row used by Home, Library, and Reader’s empty state. Use a semantic button/row structure that supports mouse, keyboard, and touch opening; keep the action menu outside the primary open target.
- Add a deterministic generated cover fallback using title initials and source kind; do not add backend persistence or remote image requests. If a real cover exists, use it; otherwise the generated cover must have sufficient contrast in both Paper and Night.
- Keep title, source type, current page/progress, and prepared status as the dominant row information. Long titles truncate without displacing progress or the overflow control.
- Preserve existing preparation, cancel/resume, `.bookvoice` archive, and M4B export behavior from `frontend/src/hooks/useBookActions.js`. Add a visible status line for running, paused, failed, completed, and not-yet-prepared books instead of hiding all job state inside the menu.
- Add a hosted-mode sign-out action in `SettingsView` backed by the existing access delete API only when hosted capability state says authentication is active. Do not expose local-mode sign-out.

### 5. Complete Reader as a focused read/listen surface

- Keep `frontend/src/hooks/reader/useReaderNarration.js`, `useReaderTransport`, `playlistController`, page lifecycle, cancellation, prepared audio reuse, sleep semantics, Media Session registration, and progress flushing intact. Do not introduce a second playback state machine.
- In `Reader.jsx`, render a compact contextual options surface using the existing `VoiceSettings` component and supported language configuration. Place voice/language, view, search, bookmarks, and book-level actions in a popover on desktop and the shared bottom-sheet pattern on compact widths. Add in-reader `useBookActions` wiring for prepare, archive, and M4B export so the Reader is a complete daily-use surface.
- Keep one primary Play/Pause control, one scrubber, and current/total time visible. Keep Stop, skip, rate, sleep, page label, search, bookmark, zoom, and menu actions secondary and reachable without wrapping or horizontal overflow.
- Add OCR fallback only through the existing `usePdfDocument`/`/api/ocr` path. A scanned PDF with no usable text layer must show an explicit extraction state and retry/error action instead of rendering an empty page.
- Integrate real word timing only after the narration response supplies monotonically ordered timing data. Feed that data through the existing `useWordHighlight`, `pdfHighlight`, `wordPronunciation`, `TextStage`, and `PdfStage` utilities; do not fabricate a current word when timing is absent. Click/keyboard word pronunciation must use the existing pronunciation API and must not interrupt normal playback unexpectedly.
- Add follow-scroll only as a user-controlled Reader preference. When enabled, the stage follows the real current word; when disabled or timing is unavailable, it remains static and does not auto-jump.
- Add a compact app-wide mini-player for non-Reader views. Create `frontend/src/components/shell/MiniPlayer.jsx` and `frontend/src/hooks/usePlaybackSession.js`; mount the session provider in `App.jsx` above the active view. Lift only playback ownership/state needed to survive Reader unmount; keep page content, narration generation, and Reader transport internals in their current hooks. The mini-player shows cover/title, current page/section, play/pause, time, and “Return to book”; it is hidden on Reader when the full transport is already visible. Navigation must not silently start a second audio element.
- Add explicit local/remote privacy copy at the translation action in `TextEditor`: translation sends the selected text to Google Translate, while OCR/TTS/Voice Studio remain local. Do not add telemetry.

### 6. Clarify Scanner as a guided creation workflow

- Keep the four states and reachable-history behavior in `BookSession.jsx`; keep the unsaved-session guard and “Save to Library” exit unchanged.
- Make the current step and its primary action dominant. Collapse voice/language, model diagnostics, and non-current page history into contextual disclosures without hiding the step’s required controls.
- Add a scan-session title field with a default derived from the current date, and use it when constructing the exported text file passed to `importPreparedBook`. The Library title must be user-controlled instead of always appearing as an anonymous timestamped TXT import.
- Keep camera capture, OCR processing, text correction, translation, immediate narration, text-only save, and next-page behavior intact. Use the shared bottom transport and contextual loading states on compact widths.
- Ensure capture → review → listen/save is completable at 390 px without clipped controls and that leaving with unsaved pages still prompts.

### 7. Clarify Voice Studio as an equal creator workspace

- Keep Studio as a top-level destination and preserve the existing project list, device scoping, legacy claim flow, project duplication/deletion, output folder capability gating, and all three workflows.
- In `VoiceStudio.jsx` and `StudioProjectSidebar.jsx`, make the active project name the page `h1`, keep the project browser clearly workspace-local, and replace any remaining “start page” feeling with an empty-project state that contains the same create form and recent-project list.
- Keep workflow selection compact and semantically active. Do not introduce a second top-level navigation system.
- In `StudioNarration.jsx` and `StudioSettings.jsx`, retain the script canvas, inspector relationship, immutable outputs, delivery presets, and collapsed Advanced Delivery/Variation disclosures. Make the one primary generate action per workflow unmistakable; secondary conversion/repair/download actions remain secondary.
- Preserve consent before every cloning path, recorder review-before-commit, source retention, immutable output history, job cancellation/recovery, device identity, and local-file capability gating exactly.
- Ensure the 200k-character narration case remains bounded by the existing word window; do not add per-word controls for the entire script.

### 8. Reorganize Settings and finish shared feedback behavior

- In `frontend/src/components/shell/SettingsView.jsx`, make the choice order **mode first** (Paper/Night/System), then accent/palette choice, then intent-based sections: Playback & narration, Scanning & OCR, Connections, and Advanced diagnostics. Keep the existing backend config fields and capability gating.
- Keep the engine status chip in the top bar, but put detailed model/device diagnostics in Settings so the shell stays quiet. Keep update controls in the Connections/Advanced context where the user can understand what the app will contact.
- Keep one owner for durable state per screen: inline status for preparation/job state, toast for transient success/error, and no toast for pure navigation or every appearance toggle. Preserve polite/assertive live regions, reduced-motion loading fallbacks, focus-visible behavior, forced-colors behavior, and 44 px coarse-pointer targets.
- Unify copy for ellipses, device privacy, “Reader”/“Scanner” terminology, and action verbs. Do not change backend enum values or API field names in this pass.

## Critical files & anchors

- `frontend/src/App.jsx` — view state, contextual titles, shell composition, lazy boundaries, update banner, and new playback-session mount point.
- `frontend/src/components/shell/Sidebar.jsx` — stable Listen/Create navigation groups and mobile parity.
- `frontend/src/components/shell/HomeView.jsx` — returning-user home hierarchy and balanced creator actions.
- `frontend/src/components/shell/LibraryView.jsx` and `frontend/src/components/shell/PreparedBookRow.jsx` — shared book-row behavior, cover fallback, preparation state, delete/export actions.
- `frontend/src/components/reader/Reader.jsx` — flagship reader options, book actions, OCR state, real word-sync integration, and mini-player return path.
- `frontend/src/hooks/reader/useReaderNarration.js` — protected streaming/playback state machine; timing integration must not replace it.
- `frontend/src/components/VoiceStudio.jsx`, `StudioProjectSidebar.jsx`, `StudioNarration.jsx`, and `StudioSettings.jsx` — creator-workspace hierarchy and preserved contracts.
- `frontend/src/styles/tokens.css`, `shell.css`, `reader.css`, `studio.css`, `controls.css` — Paper/Night tokens, surface doctrine, responsive layout, and component styling.
- `frontend/src/utils/api.js` — translation response contract, delete/sign-out clients, and book-level actions.

## Verification

Run from the repository root unless a command specifies another directory.

- Frontend contract and behavior checks: `cd frontend && npm run test`; specifically verify translation success, update banner rendering, prepared-book stable progress identity, reader voice/language controls, book prepare/archive/M4B actions, delete confirmation, mini-player lifecycle, and no duplicate audio element.
- Frontend static checks: `cd frontend && npm run lint` and `cd frontend && npm run build`.
- Backend/API checks for any route or service changes: `python -m pytest tests -q`; include translation, book deletion, prepared audio promotion, access sign-out, and Studio/device-scope coverage where affected.
- Static bundle provenance: `python scripts/check_static_sync.py` after rebuilding `frontend/dist`; do not hand-edit `backend/static`.
- Accessibility: run the repository’s `python scripts/audit_a11y.py` gate across Home, Library, Reader, Scan, Studio, and Settings in Paper and Night. Confirm keyboard-only navigation, visible focus, dialog/popover focus return, 44 px coarse-pointer targets, no color-only status, no duplicate live announcements, reduced-motion loading visibility, Arabic RTL, and Windows forced-colors spot checks.
- Real-browser proof: run `python scripts/smoke_gapless_browser.py` and exercise the actual Reader at 1280×800, 1024×768, 768×900, and 390×844. Observe: open a prepared book → choose voice/language → Play → word highlight only when timing exists → scrub → rate/sleep → navigate to Library while the mini-player continues → return to the book → prepare/export. Confirm no horizontal overflow and that the compact transport clears safe-area insets.
- Scanner proof: import a camera or fixture image → OCR → edit text → translate → narrate → next page → name the session → Save to Library; confirm the named book appears and the unsaved-leave guard still fires before discarding work.
- Studio proof: create/open a project → switch NARRATION/CONVERSION/REPAIR → submit consent-gated work → cancel/recover a job → play an output → download it; confirm project isolation and immutable history at desktop and compact widths.
- Visual proof: capture fresh screenshots of all six views in Paper and Night at desktop and phone widths. Confirm the reading stage is the visual focus, creator workspaces are equally reachable but clearly differentiated, no gradients sit behind body text, one primary action dominates each view, empty/loading/error states share the same grammar, and no new accidental browser/UI warnings appear.
- Trust/provenance proof: compare the rendered capability copy, README, CHANGELOG, Reader contract, and PARITY file; confirm every current claim is true and every deferred capability is labeled as deferred. Record the public GitHub release/version mismatch as a release-provenance finding rather than silently claiming the latest release matches the checkout.

## Assumptions & contingencies

- “All-in-one creator studio” means all four user destinations remain first-class; it does not mean every screen has equal visual weight. Home, Library, Reader, Scan, and Studio all receive the same quality pass, while each screen still has one dominant job.
- “Apple-made” means Apple-inspired hierarchy, materials, motion, accessibility, and player behavior using BookVoice’s own Vellum & Signal identity. If proprietary Apple fonts/assets are requested during implementation, substitute the existing bundled/system font stack rather than importing unlicensed assets.
- The existing two-mode token migration must preserve a user’s effective light/dark choice. If a legacy palette value is encountered, map it to Paper or Night and remove the old palette selector without deleting theme state unexpectedly.
- Real word highlighting, follow-scroll, and click-to-pronounce ship only when timing data is present and monotonic. If timing remains unavailable, keep those controls visibly disabled with an explanation; never fake timing to make screenshots look complete.
- The mini-player owns one audio session across view changes. If lifting the current Reader audio element would regress the proven narration state machine, keep the mini-player as a disabled “Return to book” state rather than starting a competing player; the next implementation slice must then centralize transport ownership before enabling continuity.
- If the backend rejects book deletion during a running preparation/export job, disable Delete with the job status as the reason and retry after completion; never force-delete files while a worker owns them.
- If hosted access has no valid current session, hide sign-out. If the access API returns an error, keep the user in Settings and show the existing inline error pattern; do not clear the session optimistically.
- If the public GitHub release remains older than the checkout, do not alter source version claims to match the stale release. Keep the mismatch explicit in the trust/provenance check and leave release publication/signing as a separate operational task.
