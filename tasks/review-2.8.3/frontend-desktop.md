# BookVoice 2.8.3 Frontend + Desktop Review

- **Reviewed:** 2026-09-24
- **HEAD:** `d787d4bc31c358654831c1e7276e562b2d83deb2` (`2.8.2`)
- **Scope:** React/Vite frontend under `frontend/`; WinUI 3 shell under `desktop/BookVoice.App/`; frontend/backend route reconciliation as needed.
- **Verification:** `cd frontend && npm run lint` passed with no diagnostics. `npm test -- --reporter=dot` did not reach the suite: Vitest timed out starting fork workers for several test files, including `Reader.test.jsx`, `VoiceStudio.test.jsx`, and `api.test.js`. No product file was modified.

| ID | Sev | Confidence | Finding | Location | Proposed fix | Regression test |
|---|---|---|---|---|---|---|
| F-01 | S1 | confirmed | Range ZIP export retains every WAV and then allocates a second full ZIP buffer, so a large valid range can exhaust WebView/browser memory and crash the app. | `frontend/src/components/reader/ReaderPageExport.jsx:86-109`; `frontend/src/utils/pageAudioZip.js:24-31,149-173` | Move range packaging to a backend streaming ZIP endpoint, or impose a tested aggregate-size/page cap and fetch metadata with bounded concurrency before explaining the limit. Do not build the final ZIP from all `ArrayBuffer`s in renderer memory. | With synthetic multi-hundred-MB WAV responses, assert packaging never retains the whole range and that an over-limit range is rejected before download; an integration test should download a multi-page range and verify STORE-only entries plus `manifest.json`. |
| F-02 | S1 | confirmed | Camera and microphone promises can resolve after unmount and install a live stream that cleanup has already missed. | `frontend/src/components/CameraCapture.jsx:14-29,56-64`; `frontend/src/components/StudioRecorder.jsx:30-33,70-102` | Use a mounted/acquisition-generation ref (or `AbortSignal` where supported). After every `await`, if unmounted/stale, immediately stop every returned track and return. Stop any previous stream before retry/reacquisition. | Defer `getUserMedia`, unmount Scanner/Studio, then resolve it with a fake stream; assert every track is stopped and no stream is attached. Repeat for a `getUserMedia` that resolves while `recordStreamToWav` is still starting. |
| F-03 | S2 | confirmed | Whole-book action polling can overlap and resurrect a completed/failed job as permanently “running.” | `frontend/src/hooks/useBookActions.js:36-41,66-92,125-160` | Replace `setInterval(async ...)` with a self-scheduling timeout/async poll, or attach a monotonically increasing generation to every poll and ignore responses older than the terminal response. | Hold poll N at `RUNNING`, resolve poll N+1 as `COMPLETED`, then resolve N; assert the job remains absent/completed and no stale progress is rendered. Cover preparation and audiobook paths. |
| F-04 | S2 | confirmed | Concurrent text-book search can return a later page instead of the first match in wrap-around order. | `frontend/src/hooks/reader/useServerPageText.js:45-79`; `frontend/src/utils/boundedConcurrency.js:9-19` | Preserve page order when selecting a result (for example, track the lowest sequence index and return only the minimum matching offset), while retaining bounded fetching and early cancellation. | Make page 3 slow and page 4 fast, both matching; starting at page 1 must return page 3, not page 4. Also assert an already-started later request cannot replace an earlier match. |
| F-05 | S2 | likely | Reader content and ready-audio work is not request-scoped: stale page resolution can overwrite the current prepared-audio UI, and an old metadata wait can resume/play after a newer page load. | `frontend/src/components/reader/Reader.jsx:228-244,246-275,623-631`; `frontend/src/hooks/reader/useReaderNarration.js:192-224,320-361,426-440` | Return `prepared` with the lifecycle result and apply all result state only after the lifecycle request-id check. Give narration loads a generation/AbortController; after metadata and before seek/play, verify the generation is still current. | Resolve page 2 before stale page 1 and assert `preparedRef`/`currentPreparedAudio.audioUrl` still describe page 2. Separately hold page-1 metadata, load/tear down page 2, resolve both, and assert stale page 1 never changes `currentTime` or calls `play()`. |
| F-06 | S2 | confirmed | Scanner translation can overwrite edits or a newly selected page when the request finishes late. | `frontend/src/components/TextEditor.jsx:22-41,120-129` | Disable editing while translating, and/or capture an edit/page generation and ignore the response if it changed. Reset the translation request generation when `initialText` changes/unmounts. | Start translation, edit the textarea (and separately rerender with new `initialText`), resolve the old translation, and assert the user text/new page is unchanged and no success toast fires for the stale request. |
| F-07 | S2 | confirmed | Voice Studio project selection is last-response-wins, so a slower response to an earlier click can reopen the wrong project. | `frontend/src/components/VoiceStudio.jsx:44-60,62-77,303-307` | Give `openProject` a request generation; ignore responses older than the latest selection. Apply the same generation to refresh-driven `openProject` calls. Disable a row while its open request is current if appropriate. | Click project A then B, resolve B before A, and assert B remains active, its session id is stored, and the contextual title stays B. |
| F-08 | S2 | confirmed | Initial Home/Library load failures are still swallowed and rendered as an empty library, contradicting the 2.8.1 “fixed” claim. | `frontend/src/App.jsx:202-210`; `frontend/src/hooks/reader/usePreparedLibrary.js:30-40,43-57`; `CHANGELOG.md:103-106` | Pass a real error callback/toast from App (or have the hook own a user-visible retry state). Distinguish “load failed” from a successfully loaded empty list. | Mount App with `listPreparedBooks` rejecting; assert a persistent error/retry message appears and “No books yet” does not. Repeat for Home and Library. |
| F-09 | S2 | confirmed | README claims OS media-key integration, but the Media Session implementation is entirely orphaned from the reader/transport. | `README.md:17-20`; `frontend/src/utils/mediaSession.js:24-91`; no production imports outside its own test | Either wire metadata, playback state, position, and action handlers into the reader transport with unmount cleanup, or remove the README claim and dead utility/tests. | Render Reader with a fake `navigator.mediaSession`; assert play/pause/stop/seek handlers and metadata are registered, positions update, and all handlers are cleared on unmount. |
| F-10 | S2 | confirmed | PDF click-to-pronounce has no keyboard-reachable target, while text pages create one tab stop per word; the claimed accessible word interaction is unusable at page scale. | `frontend/src/components/reader/PdfStage.jsx:61-65,102-113`; `frontend/src/utils/pdfHighlight.js:14-36`; `frontend/src/components/reader/TextStage.jsx:59-80`; `frontend/src/components/reader/CONTRACT.md:18` | Use one roving-focus/tab-stop model for word interaction (arrow keys move, Enter/Space activates) in both stages. Keep pointer clicks, but do not make every word a separate Tab stop. | Tab into a text page and PDF text layer, navigate with arrows, and activate with Enter/Space; assert a long page adds one word-navigation stop rather than one per word. |
| D-01 | S2 | confirmed | The global single-instance mutex is paired with per-install IPC files, so a second installed/portable/versioned copy writes a request the first instance never reads. | `desktop/BookVoice.App/Backend/SingleInstance.cs:15-18`; `desktop/BookVoice.App/App.xaml.cs:73-83,140-160`; `desktop/BookVoice.App/MainWindow.xaml.cs:627-647`; `desktop/BookVoice.App/Backend/AppPaths.cs:142-159` | Use `AppInstance` activation redirection or a named pipe carrying the activation payload. A shared file is safe only if every copy uses one genuinely shared path. | Start instance A with runtime A, launch B with runtime B and a book path, and assert A receives/imports B’s path. Repeat across two versions/install roots. |
| D-02 | S2 | confirmed | Closing the window synchronously disposes the backend on the UI thread and can block the dispatcher for up to 30 seconds. | `desktop/BookVoice.App/MainWindow.xaml.cs:685-690`; `desktop/BookVoice.App/Backend/BackendHost.cs:362-455,487-505` | Make close/shutdown asynchronous: disable duplicate close actions, signal cancellation first, await graceful stop/kill off-thread, then close the window. Keep a bounded fallback and log completion. | With a fake backend that delays exit, invoke Close and assert the UI dispatcher remains responsive and `Close` completes after the configured timeout; verify the process tree is stopped. |
| D-03 | S2 | confirmed | A restartable early backend exit raises a fatal failure event and then automatically retries, showing an error/recovery panel while the host is still running. | `desktop/BookVoice.App/Backend/BackendHost.cs:79-98,145-157`; `desktop/BookVoice.App/MainWindow.xaml.cs:496-506` | Represent early exit as an internal restart outcome. Raise `Failed` only for non-restartable state errors or after `MaxRestarts` is exhausted; keep splash status active during retry. | Fake one early process exit followed by ready; assert zero `Failed` events, one restart/status transition, and successful content. A second test exhausts the budget and expects exactly one final failure. |
| D-04 | S2 | confirmed | `--unregister-bookvoice` deletes the entire `.bookvoice` extension key even when the user has reassigned it to another application. | `desktop/BookVoice.App/Backend/BookVoiceFileAssociation.cs:42-46` | Read the extension’s current default first. Delete it only if it still equals `BookVoice.PreparedBook`; otherwise remove only this ProgId and report that another app remains selected. | Extract a registry-decision helper and test: own default -> delete; other default -> preserve; missing key -> no-op. Use a fake registry abstraction, never the real HKCU. |
| D-05 | S3 | confirmed | Successful graceful backend shutdown returns before disposing the `Process`, leaking a native handle on every restart/close cycle. | `desktop/BookVoice.App/Backend/BackendHost.cs:362-399` | Dispose in `finally` regardless of whether the graceful helper succeeded; keep `_process = null` ownership transfer separate. | Unit-test the process-owner abstraction and assert `Dispose` occurs on graceful success, timeout/fallback, already-exited, and exception paths. |
| D-06 | S3 | confirmed | The WebView host background does not match the frontend Night token despite the XAML’s “KEEP IN SYNC” contract, reintroducing a first-paint color flash. | `desktop/BookVoice.App/MainWindow.xaml:107-115`; `frontend/src/styles/tokens.css:44-55`; `CHANGELOG.md:259` | Set `DefaultBackgroundColor` to `#161513`, or derive/document one canonical shell background token and add a parity test. | Parse the XAML color and frontend Night `--bg` token and assert equality in the frontend/CI parity suite. |

## Finding details

### F-01 — Range ZIP export can exhaust renderer memory

**Evidence.** `ReaderPageExport.downloadRange` accepts any inclusive range up to `numPages`, starts one metadata request per page with unbounded `Promise.all`, and then asks the browser to build the archive. `buildPageAudioZip` converts every response blob to an `ArrayBuffer` and retains it in `entries`. Finally, `createStoredZip` allocates `concatBytes([...localParts, ...])`, another contiguous buffer approximately equal to the sum of all WAVs. Peak memory is therefore multiple times the uncompressed range size. A 300-page prepared book at an ordinary 10–20 MiB WAV per page is already a multi-gigabyte allocation, before ZIP overhead.

**Impact.** A range that passes the documented validation can hang the tab, lose the download, or terminate the WinUI WebView process. Full-book exports are especially exposed.

**Fix / regression.** Prefer a server endpoint that streams STORE entries and deletes its temporary file after one download. Until then, reject ranges above a conservative aggregate limit before starting work, fetch metadata with bounded concurrency, and report estimated size. The regression must exercise the actual packaging path with large mocked responses and assert bounded retained bytes; checking only that a ZIP signature exists is insufficient.

### F-02 — Unmount can leave camera/microphone live

**Evidence.** Both components await `getUserMedia` before storing the stream. Cleanup only stops `streamRef.current`. If unmount happens while the permission/device promise is pending, cleanup sees `null`; when the promise later resolves, the continuation writes the live stream into the ref and starts camera/recorder state with no later cleanup. React Strict Mode’s development setup/cleanup/setup cycle makes this ordering realistic.

**Impact.** The operating-system camera/microphone indicator can remain active after leaving Scanner/Studio, and an unmounted view can still receive a recording. This is both a privacy failure and a resource leak.

**Fix / regression.** Add a mounted/acquisition token before acquisition and check it immediately after each await. Stale streams must be stopped synchronously before assigning refs. The deferred-promise test must assert the exact returned tracks are stopped, not merely that the UI unmounted.

### F-03 — Stale action poll can resurrect a terminal job

**Evidence.** `setInterval(async () => ...)` does not wait for the prior request. If request A returns `RUNNING` after request B has already returned `COMPLETED` and stopped the interval, A executes `setJob(bookId, runningSnapshot)` with no interval left to correct it. Preparation and audiobook export have the same structure.

**Impact.** The Library/Reader remains stuck on a cancelable-looking progress row even though the server job completed; a later automatic download may also be skipped.

**Fix / regression.** Use a serial async loop (`await poll; setTimeout(poll, 1500)`) so only one request is live. A generation guard is also required around job creation/cancel/replacement. The regression deliberately resolves terminal before older running.

### F-04 — Search promise is not the first match in page order

**Evidence.** Pages are launched in wrap-around order with width 3, but `found` is whichever in-flight request completes first. With pages 1–3 initially in flight, page 4 can complete before slow page 3; page 4 sets `found`, and page 3 then sees `found != null` and is discarded. The advertised first match in scan order is page 3. The existing equal-delay test cannot expose response-order inversion.

**Impact.** Find-in-book jumps unpredictably to a later occurrence and can require repeated searches to reach the nearest match.

**Fix / regression.** Store the scan sequence with each match and return the minimum sequence. Stop scheduling new work after a match, but never let a later sequence replace an earlier one. Add deferred per-page responses in reversed completion order.

### F-05 — Reader async page/audio state is not request-scoped

**Evidence.** `resolveContent` mutates `preparedRef` and `currentPreparedAudio` immediately after its await, before `useReaderPageLifecycle` checks whether the request is stale. Separately, `Reader` fire-and-forgets `startForLoadedPage`; `applyReadyAudio` has no request generation. `teardownForNavigation` aborts only the NDJSON stream, not an outstanding prepared/cache metadata wait. The metadata helper listens on the one shared audio element, so an old continuation can seek/play after a newer page has taken ownership.

**Impact.** Export can fall back to audio from a stale page, and rapid page/play navigation can resume the wrong page. The lifecycle tests prove stale `onContent` is dropped, but not these resolver/narration side effects.

**Fix / regression.** Keep resolution pure and let the winning lifecycle request install `prepared`. Add a narration load generation that invalidates metadata waiters on stop/navigation/book change/unmount. Tests must resolve both page text and audio metadata out of order.

### F-06 — Late translation destroys current Scanner text

**Evidence.** The textarea remains enabled while `isTranslating`; a user can edit it. `initialText` can also change to another captured page while the request is in flight. The response unconditionally executes `setText(result.translatedText)` and writes `baseTextRef` from the closure’s old text. `finally` also clears the shared translating flag for a stale request.

**Impact.** Manual OCR corrections or a newly selected page can be silently replaced by translation of earlier text. This is user-visible data loss in the Scanner review step.

**Fix / regression.** Track `initialText`/edit epochs and ignore stale success/failure/finally paths. Disabling the textarea is a useful secondary guard, not a substitute for the generation check.

### F-07 — Studio opens whichever project request finishes last

**Evidence.** `openProject(projectId)` awaits `getStudioProject` and has no selected-id check. Sidebar rows remain usable while requests are pending. The test suite verifies project state generally but not reordered project responses.

**Impact.** Clicking B and then A can leave A open even though A was the earlier/slower request, and the project title/session storage can disagree with the last click.

**Fix / regression.** Increment an open generation before each call and only commit when the returned id/generation is current. Also guard the title event and `studioSession.setActiveProjectId` under the same check.

### F-08 — Library failure is still shown as “No books”

**Evidence.** App does not pass `onError` to either `HomeView` or `LibraryView`. `usePreparedLibrary` swallows initial and refresh failures when no callback exists, then sets loading false. The component therefore cannot distinguish an empty successful result from a failed request. The 2.8.1 changelog says this exact F-05 defect was fixed, but the current composition does not wire the handler.

**Impact.** A transient/auth/offline failure looks like data loss and encourages duplicate imports. Refresh failure after adding a file can also leave stale rows without an error.

**Fix / regression.** Make load failure an explicit hook state with retry, or pass a stable App-level toast/error callback. Tests must reject the initial list request and assert that the empty state is not rendered.

### F-09 — Claimed OS media-key support is dead code

**Evidence.** `mediaSession.js` provides metadata, state, position, and action-handler helpers, but repository search finds imports only in that utility’s own test. `useReaderNarration` and `useAudioTransport` never register handlers. README still promises “OS media-key integration in the shared transport.”

**Impact.** Hardware play/pause/seek keys and the OS media overlay do not control Reader narration. The passing utility test only verifies wrappers in isolation and gives false confidence about the product integration.

**Fix / regression.** Integrate at the transport ownership layer, not in presentational controls, and clear handlers/metadata on unmount. The product-level test must assert registration and cleanup, not merely “does not throw.”

### F-10 — Word-pronounce accessibility is unusable

**Evidence.** PDF keyboard handling is attached to a plain `<div>` with no `tabIndex`, role, or accessible name; generated `.pdf-word-fragment` spans are plain spans. Therefore no PDF word can receive focus and the Enter/Space handler is unreachable by keyboard. TextStage avoids that by rendering every word as a native button, producing one Tab stop per word on a full page. Neither approach implements a bounded/roving interaction model promised by the Reader contract.

**Impact.** Keyboard and switch-device users cannot activate measured PDF words and face hundreds or thousands of meaningless tab stops on text pages. Cognitive and motor accessibility is materially degraded.

**Fix / regression.** Make the reading text layer a single composite widget with roving focus (arrows/Home/End, Enter/Space to activate, Escape to leave), or provide a clearly labeled “pronounce selected/current word” mode. Verify both stages with long synthetic pages and keyboard-only tests.

### D-01 — Cross-install activation is routed to the wrong IPC file

**Evidence.** The mutex/event names are machine-global, but `PassToRunningInstance` writes `instance-request.json` under the second executable’s `RuntimeDir`. The running instance always reads under its own `_runtimeDir`. `RuntimeDir` varies by app path and version, so an old MSI, new MSI, and portable copy do not share this file.

**Impact.** Double-clicking a `.bookvoice` through a second installed copy can merely raise the first window and silently drop the book request. The user gets no error.

**Fix / regression.** Use Windows AppLifecycle activation redirection or a named pipe. The test must vary both app root and version while keeping the global instance identity shared.

### D-02 — Window close blocks the UI dispatcher

**Evidence.** `OnClosed` calls `_host.Dispose()` synchronously. `Dispose -> Stop -> KillTree` waits synchronously for the helper and backend. The helper/backend timeout is 15 seconds each, so a successful-but-slow graceful path can occupy the UI thread for roughly 30 seconds.

**Impact.** The window can appear hung during close, Windows may show “not responding,” and shutdown/restart interactions are delayed even though no UI is needed during backend teardown.

**Fix / regression.** Separate window close from process cleanup and await `StopAsync` without blocking the dispatcher. A fake delayed process should prove the UI queue continues processing while shutdown proceeds.

### D-03 — Automatic restart is mislabeled as fatal

**Evidence.** `WaitForReadyAsync` invokes `Failed("Backend exited early")` and returns `null`; `RunAsync` interprets `null` as restartable and calls `Restart`. The shell therefore receives a fatal event while the same host remains alive and starts another process. The same path is used for a published `error` state.

**Impact.** Users see a fatal error panel and a “Try again” action during a recovery already in progress; clicking it can dispose/restart a host that is still transitioning. The UI and actual host state disagree.

**Fix / regression.** Return a typed outcome (`ready`, `restartable`, `fatal`) and only raise `Failed` when fatal or the restart budget is exhausted.

### D-04 — Unregister can remove another app’s file choice

**Evidence.** Unregister always calls `DeleteSubKeyTree(".bookvoice")`. It never checks whether the extension’s current default still points to `BookVoice.PreparedBook`.

**Impact.** After the user chooses another app as the `.bookvoice` handler, running BookVoice’s unregister command silently destroys that user choice. This is persistent configuration/data loss outside BookVoice.

**Fix / regression.** Make deletion conditional on ownership of the current default and isolate registry decisions behind a testable adapter.

### D-05 — Graceful path leaks the process wrapper

**Evidence.** `KillTree` returns immediately when `TrySendControlEvent(process)` succeeds at lines 376–379. The only `process.Dispose()` is after that return, at lines 393–399. Fallback paths dispose, graceful success does not.

**Impact.** Each graceful watchdog restart/close retains a native process handle until GC. Restart count is bounded per host, but repeated app sessions and diagnostics can accumulate handles.

**Fix / regression.** Put disposal in `finally`; test all branches with a process-owner fake.

### D-06 — Shell/web first-paint colors disagree

**Evidence.** The XAML says its WebView background must stay synchronized with frontend Night `--bg` and sets `#0D0D17`. The actual Night token is `#161513`. The 2.8.0 changelog separately claimed the host background matches the dark stage.

**Impact.** WebView creation briefly transitions between two dark backgrounds, producing a small but visible flash/repaint and invalidating the documented shell parity.

**Fix / regression.** Set the XAML value to the canonical token and add a static parity assertion so CSS changes cannot silently drift again.

## Summary

- **S1:** 2
- **S2:** 12
- **S3:** 2
- **Total:** 16

**Top five:** (1) whole-range ZIP memory exhaustion, (2) camera/microphone survival after unmount, (3) terminal book jobs resurrected by stale polls, (4) unrequest-scoped Reader audio/page loads, and (5) cross-install single-instance requests being written to an IPC file the running instance never reads.
