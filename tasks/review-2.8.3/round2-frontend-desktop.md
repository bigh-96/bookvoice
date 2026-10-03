# BookVoice 2.8.3 Round 2 — Frontend + Desktop Review

- **Reviewed:** 2026-09-24
- **Base / current range:** `d787d4b..5e50bf5` (plus the current `master` tip)
- **Scope:** `frontend/`, `desktop/BookVoice.App/`, and `desktop/BookVoice.App.Tests/`; backend route/service seams were read only to reconcile the streamed ZIP contract.
- **Method:** read the required project/reader/previous-round documents; inspected every scoped fixing commit in `git log d787d4b..HEAD -- frontend desktop backend/routes`; inspected current source and tests. No product file was changed.
- **Verification limitation:** the gates worker was reinstalling `frontend/node_modules`; per coordination instruction, no npm/Vitest/lint command was run before the required `docs(review): index 2.8.3 review findings` commit appeared. No desktop build/test was run because the shell was being compiled in a scratch directory. The findings below are source-backed; no result is claimed from an unrun test.

## Findings

| ID | Severity | Confidence | Location | Finding |
|---|---|---:|---|---|
| R2F-01 | S2 | high | `frontend/src/components/reader/Reader.jsx:551-560,812-824`; `useReaderNarration.js:437-449`; `useReaderProgress.js:403-410` | Manual page browsing does not tear down narration, so the old page can keep playing while the new page is shown and its time can be saved under the new page. |
| R2F-02 | S2 | high | `frontend/src/hooks/reader/useReaderTransport.js:90-102`; `useAudioTransport.js:85-93`; `Reader.jsx:176-180` | Media Session `stop` and previous/next actions bypass the narration owner: stop only pauses the element, and track changes only browse pages. |
| R2F-03 | S2 | high | `frontend/src/components/reader/ReaderPageExport.jsx:10-17,78-86`; `backend/routes/books.py:228-243` | A failed streamed range request has no frontend error path: the success toast is emitted before the request, and a 409/404 navigation can replace the SPA with the API error response. |
| R2F-04 | S2 | high | `frontend/src/components/reader/Reader.jsx:205-225` | OCR completion is not request-scoped; a slow page-1 OCR can overwrite page 2 and save page-1 text after navigation or a book change. |
| R2F-05 | S2 | high | `frontend/src/hooks/reader/useReaderNarration.js:259-267,312-323,330-335` | Streamed narration still has stale completion effects: old chunks/metadata can mutate the new playlist and an old `finally` can clear the new request's generating state. |
| R2F-06 | S2 | high | `frontend/src/hooks/useBookActions.js:54-70,116-130` | The poll generation guard does not cover job creation; concurrent prepare/export starts can resolve out of order and the older creation response takes ownership of the row and polling loop. |
| R2F-07 | S2 | high | `frontend/src/components/reader/PdfStage.jsx:52-62,72-92`; `frontend/src/utils/pdfHighlight.js:42-50` | PDF word navigation indexes a sparse map with a dense active-word count. One unmatched alignment creates a nonexistent `aria-activedescendant` and a no-op Arrow/Enter target. |
| R2F-08 | S2 | high | `frontend/src/components/reader/TextStage.jsx:25-32,74-103` | Every word is re-tokenized and the complete page button tree is reconciled on every active-word render; a maximum-size text page can freeze the reader during normal highlighting/keyboard movement. |
| R2F-09 | S3 | high | `frontend/src/components/reader/Reader.jsx:777-779`; `TextStage.jsx:64-73` | Arabic Reader text has no `dir="rtl"` contract; the language selection affects pronunciation but not the text page's base direction. |
| R2F-10 | S2 | high | `frontend/src/components/reader/Reader.jsx:633-641` | Prepared-book opening is last-response-wins: a slower source fetch for an earlier book can activate after a later book and replace the current document. |
| R2D-01 | S2 | high | `desktop/BookVoice.App/Backend/SingleInstance.cs:29-40`; `App.xaml.cs:74-102` | An abandoned election mutex is treated as a startup exception rather than successful ownership, so the first launch after a crash can fail. |
| R2D-02 | S2 | high | `desktop/BookVoice.App/Backend/SingleInstance.cs:112-150`; `DesktopPolicyTests.cs:23-27` | Pipe activation has no request deadline/cancellation and checks the 4 MiB limit only after `ReadToEnd`; stalled clients can occupy both listener slots or force unbounded allocation. |
| R2D-03 | S1 | high | `desktop/BookVoice.App/Backend/SingleInstance.cs:38-49`; `AppPaths.cs:142-150` | The election mutex is `Local\` (session-local) while the pipe/runtime identity is per-user, allowing duplicate primaries for one user across terminal sessions and cross-session backend/state interference. |
| R2D-04 | S2 | high | `desktop/BookVoice.App/MainWindow.xaml.cs:309-359,599-626` | `DispatcherQueue.TryEnqueue(async () => ...)` creates untracked async-void callbacks; concurrent book activations and readiness can navigate/import out of order and mutate a closing window. |
| R2D-05 | S2 | high | `desktop/BookVoice.App/MainWindow.xaml.cs:557-571`; `Backend/BackendHost.cs:361-480,511-529` | The error-panel Try again path still disposes the backend synchronously on the UI thread, leaving the same 15–30 second shutdown stall that the close fix removed. |
| R2D-06 | S2 | high | `desktop/BookVoice.App/Backend/BackendHost.cs:155-170` | A published fatal startup error is classified as restartable whenever the process has already exited, because the process check runs before the state file is read; the real error is retried five times and then hidden behind a generic failure. |
| R2D-07 | S2 | high | `desktop/BookVoice.App/Backend/BackendHost.cs:91-103,149-185` | Fatal startup outcomes return without `KillTree`; a timeout or an `error` state can leave the spawned backend alive and holding the port until the user retries/closes. |
| R2D-08 | S3 | high | `desktop/BookVoice.App.Tests/DesktopPolicyTests.cs:8-27,51-58`; `Backend/ActivationPayload.cs`; `Backend/BackendOutcomePolicy.cs` | Tests cover unused helpers rather than the production argv parser and readiness classifier, so the most sensitive single-instance/restart fixes can regress while the desktop test project stays green. |

## Details

### R2F-01 — Browse navigation leaves old narration attached to the new page

**Evidence.** The Previous/Next buttons, keyboard handlers, search jumps, and media-track navigation all call `lifecycle.browsePage(...)` (`Reader.jsx:551-560,812-824`). `browsePage` never calls `onBeforeLoad`; the only teardown call is inside `loadPage`'s `onBeforeLoad` (`useReaderPageLifecycle.js:95-99`). `teardownForNavigation` therefore does not run for a normal page turn. The existing regression is named “keeps playing the loaded narration when the user browses within one page” but only asserts that no resume dialog appears (`Reader.test.jsx:515-525`); it never asserts the transport state.

`useReaderProgress` is called with the new `pageNumber` and the still-running `transport.currentTime` (`Reader.jsx:403-410`), so a page-1 position can be persisted as page 2. The transport controls likewise describe audio from a different page.

**Impact.** The visible page, scrubber, progress, and audio disagree; progress can be corrupted and a later Play resumes only after another load. This contradicts the Reader contract's “Page change for narration” cancellation/lifecycle guarantee.

**Fix / regression.** Treat a changed browse target as a narration boundary: synchronously tear down the old session, invalidate metadata/stream generations, and reset audio page/position before resolving the new text. Keep same-page browse a no-op. Add a test that starts page 1, clicks Next while audio is playing, and asserts the old stream is cancelled, audio is paused/reset, and the saved progress for page 2 has time 0.

### R2F-02 — Media Session actions do not own narration cancellation

**Evidence.** `useReaderTransport` registers `stop: transportStop`, `previoustrack: onPrevious`, and `nexttrack: onNext` (`useReaderTransport.js:90-102`). `transportStop` only calls `audio.pause()`, resets `currentTime`, and sets local transport state (`useAudioTransport.js:85-93`); it does not abort `narrateTextStream` or call `cancelGeneration`. The Reader's `onPrevious`/`onNext` callbacks call `browsePage` (`Reader.jsx:176-180`), which has the navigation defect above. The product test invokes handlers and only checks `audio.paused` after stop; it never observes cancellation or a changed page (`Reader.test.jsx:815-823`).

**Impact.** An OS Stop key can leave server generation and the playlist alive, and OS next/previous can display a new page while old audio continues. The advertised OS media-key integration is therefore not equivalent to the in-app Stop/page navigation behavior.

**Fix / regression.** Pass an `onStop` that calls the narration owner's full stop (abort stream, cancel server generation, clear playlist/timing), and route media previous/next through the same teardown-and-navigate operation as the UI. Add a deferred-stream test asserting `handlers.stop()` aborts/cancels and resets the owner, and that `handlers.nexttrack()` cannot leave page 1 audio attached to page 2.

### R2F-03 — Streamed ZIP errors are not observable and can navigate away from the app

**Evidence.** `downloadRange` creates a plain anchor, clicks it, and immediately reports success-in-progress (`ReaderPageExport.jsx:10-17,78-86`). There is no `fetch`, response check, or recovery UI. The backend returns a JSON 409 for `PreparedPageAudioIncomplete`, 400 for an invalid range, and 404 for a missing book (`backend/routes/books.py:228-233`); only the successful response has `Content-Disposition: attachment` (`books.py:235-243`). Therefore an error response has no attachment disposition and can become a same-WebView navigation to the JSON error. The test explicitly forbids `fetch` and asserts only that a link was clicked (`ReaderPageExport.test.jsx:43-64`).

**Impact.** An incomplete range or stale/deleted book can replace the Reader with a raw error page, while the UI simultaneously says “Downloading…”. The user receives no actionable range/profile error and may think the export succeeded.

**Fix / regression.** Add a lightweight prepare/validate request that returns the archive token/metadata before opening the streamed download, or use a download bridge that can observe response status without buffering the ZIP. Only show the success toast after validation/stream initiation; show the backend detail for 4xx/5xx and keep the SPA mounted. Add a 409 test asserting a toast/error, no navigation, and no success toast.

### R2F-04 — OCR is not request-scoped

**Evidence.** `runPageOcr` captures `pageNumber`, awaits `pdfDocument.preparePageText`, then unconditionally sets the global page text, clears prepared audio, writes the captured page, and reports success (`Reader.jsx:205-225`). It does not compare the current page, book/document identity, or an OCR generation after the await. A user can run OCR, navigate, and have the old result overwrite the new page.

**Impact.** The Reader can display text from the wrong page and persist that text into the wrong prepared-book page. A delayed OCR toast can also claim success for content no longer visible.

**Fix / regression.** Add an OCR generation plus captured document/page identity; after every await, stop stale OCR writes. Cancel/ignore work on page/book teardown. Add a deferred OCR test that navigates to page 2 before page 1 resolves and asserts page 2 text/prepared audio remain unchanged and no page-1 save/toast occurs.

### R2F-05 — Streamed narration has stale completion/finally effects

**Evidence.** The stream callback appends chunks and mutates playlist state without checking `controller.signal.aborted` (`useReaderNarration.js:259-267`). After the stream resolves, the final `audio.src` swap awaits `waitForAudioMetadata` (`:280-315`) without a generation check. The old function's `finally` unconditionally calls `setIsGenerating(false)` (`:321-323`), and the wrapper does the same (`:330-335`). `teardownForNavigation` only aborts the current controller and sets the state; it does not prevent these already-entered continuations from committing.

**Impact.** A late old stream can repopulate the playlist or alter the new page's transport; its `finally` can make a still-running new stream appear not generating. This is the remaining race in the prior F-05 request-scoping fix.

**Fix / regression.** Carry a monotonic narration generation through stream start, chunk callback, metadata wait, and all finally paths. Check the generation/signal after every await and before every playlist/state/audio mutation; only the current generation may clear `isGenerating`. Add a test holding old metadata/chunk delivery while a new page starts, then assert no old play/state update and that the new stream remains marked generating.

### R2F-06 — Whole-book job creation races are not covered by the poll generation

**Evidence.** `prepareBook` and `exportAudiobook` await job creation before calling `stopPolling` and capturing the new generation (`useBookActions.js:54-70,116-130`). The generation only protects poll responses after that point. If creation A is slow and creation B resolves first, A then sets the row job, stops B's poll, and starts A's interval. The Library action menu leaves export actions enabled while a job exists (`LibraryView.jsx:61-111`), so duplicate starts are reachable.

**Impact.** The row can display/poll the wrong job, cancel/replace the newer job, and skip or misattribute the completed download. The existing stale-poll test does not cover deferred job creation.

**Fix / regression.** Allocate a per-book operation generation before the create request, commit only if still current, and serialize/disable competing actions while creation is pending. Add a deferred-create test resolving B before A and assert B remains the row owner and only B is polled/downloaded.

### R2F-07 — PDF roving focus breaks at unmatched word alignments

**Evidence.** `buildWordSpanMap` explicitly returns an array containing `null` for unmatched words (`pdfHighlight.js:42-50`). `PdfStage` assigns option IDs from the original map index and then sets `wordCount` to `wordSpanMap.filter(Boolean).length` (`PdfStage.jsx:52-62`). `useRovingWordFocus` treats that count as a contiguous index range, while activation/classes index the sparse original array (`PdfStage.jsx:72-92`). A map `[span0, null, span2]` has count 2: ArrowRight from 0 selects index 1, whose `aria-activedescendant` ID does not exist and whose activation is a no-op.

**Impact.** A perfectly ordinary PDF text-alignment gap makes keyboard word pronunciation unusable from the first unmatched word onward; the visible focus and `aria-activedescendant` diverge.

**Fix / regression.** Build a dense list of `{index, span, text}` entries, assign IDs from the dense position, and use that same list for count, active descendant, class toggling, and activation. Add a synthetic map with a null middle entry and assert Arrow/Enter reaches the next real span with a valid active descendant.

### R2F-08 — Long text pages are rebuilt on every word update

**Evidence.** `TextStage` computes `paragraphs` and the full `words` array during every render (`TextStage.jsx:25-32`) and maps every word into a button on every render (`:74-103`). `currentWord` changes as audio time advances and `activeIndex` changes on every Arrow key, so the complete DOM tree is recreated/reconciled even though only one/two word states changed. The backend permits page text up to 200,000 characters (`backend/routes/books.py:22-25`), which can be tens of thousands of buttons.

**Impact.** Normal measured highlighting and keyboard navigation can monopolize the renderer on long EPUB/TXT/MD pages, causing visible stalls and memory/CPU spikes. This is especially problematic in the WinUI WebView.

**Fix / regression.** Memoize paragraph/tokenization data by page text and keep stable word nodes; avoid a button per token where CSS/pointer delegation can preserve semantics, or virtualize the word surface. Add a long-page performance regression using a synthetic maximum-size page and assert a measured update does not rebuild the full token list (or stays within a documented frame budget).

### R2F-09 — Arabic text pages have no RTL base direction

**Evidence.** Reader renders `TextStage` without a language/direction prop (`Reader.jsx:1020-1033`), and `TextStage`'s reading column has no `dir` (`TextStage.jsx:64-73`). The only language direction in the reader flow is used for pronunciation requests; the page root is always directionless (`Reader.jsx:777-779`). This differs from the Scanner editor, which explicitly sets `dir={targetLanguage === 'ar' ? 'rtl' : 'ltr'}` (`TextEditor.jsx:147-149`).

**Impact.** Arabic text books can use an LTR base direction, producing incorrect paragraph/word/punctuation flow even though Arabic pronunciation is available.

**Fix / regression.** Pass the active language/book direction into the text stage and set the appropriate `dir` on the reading column/root. Add an Arabic text-stage test asserting RTL direction and an English regression for LTR.

### R2F-10 — Prepared-book opens are last-response-wins

**Evidence.** `openLibraryBook` awaits `preparedBookSource` and then unconditionally calls `activateBook` (`Reader.jsx:633-641`). There is no selected-book/request generation check. Prepared-book rows remain clickable while a source is loading, so opening A then B can resolve B first and A last; A then resets the current document, progress identity, and page state.

**Impact.** The user can be moved into the wrong book after selecting a newer one, with stale title/progress and the wrong PDF source.

**Fix / regression.** Capture a book-open generation before the source request and commit only if the generation and selected id still match. Add a deferred source test resolving B before A and assert B remains active.

### R2D-01 — Abandoned mutex crashes the next primary launch

**Evidence.** `Acquire` calls `mutex.WaitOne(TimeSpan.Zero)` without handling `AbandonedMutexException` (`SingleInstance.cs:29-40`). On an abandoned mutex, Windows grants ownership to the waiter and throws that exception. The exception reaches the broad startup catch in `App.OnLaunched` (`App.xaml.cs:74-102`), which displays a startup failure and exits instead of continuing as the new primary.

**Impact.** A crash, forced termination, or power loss while the primary owns the mutex can make the next launch fail even though the OS has made it the primary. The user may need a second launch attempt.

**Fix / regression.** Catch `AbandonedMutexException` separately, log that the previous owner was abandoned, retain the acquired mutex as the primary lease, and continue. Add a test that abandons the production-named mutex and asserts `Acquire().IsPrimary` plus normal disposal.

### R2D-02 — Named-pipe listener is unbounded and not cancellable

**Evidence.** Each of two listener threads blocks in `WaitForConnection()` and then `ReadToEnd()` (`SingleInstance.cs:112-132`). There is no shutdown token/deadline, and the 4 MiB limit is checked only after the complete string exists (`TryParse`, `:140-150`). A client that connects and never closes occupies a listener indefinitely; two such clients exhaust both slots. A client that keeps sending can allocate beyond the nominal limit before the post-read check. The only test calls `TryParse` on an in-memory string (`DesktopPolicyTests.cs:23-27`) and never exercises the listener.

**Impact.** A local same-user process or a stuck activation can disable future single-instance forwarding, while secondaries silently exit after `TryForward` fails. The advertised payload bound is not a read bound.

**Fix / regression.** Use cancellable asynchronous accept/read loops, a per-request deadline linked to disposal, and a byte-counted/framed read that aborts as soon as the encoded limit is exceeded. Add a real-pipe test with a client that never sends EOF, then verify a later valid activation is accepted; also stream over the limit and assert bounded reads/recovery.

### R2D-03 — Session-local election conflicts with per-user runtime/pipe identity

**Evidence.** The mutex name begins `Local\\` (`SingleInstance.cs:42-49`), which is terminal-session scoped, while the pipe name is not session-qualified and runtime identity is per user/install/version (`AppPaths.cs:142-159`). The same user in two terminal sessions can therefore both win the mutex. Both backends use the same runtime/state/WebView data and the backend startup path performs stale-server cleanup in that shared runtime.

**Impact.** Two supposedly single-instance shells can run for one user. They race over server state/sticky ports, one can kill the other session's backend during startup/close, and the global pipe can deliver an activation to the wrong session.

**Fix / regression.** Choose one scope and make every lock, pipe, runtime, and state identity agree. For per-user semantics, use a machine-wide per-SID AppInstance/key with an SID-only security descriptor; for session-local semantics, qualify runtime/state/pipes by session. Add a two-session integration test that asserts one primary and correct activation routing, or two isolated primaries with no cross-session cleanup.

### R2D-04 — Dispatcher async-void callbacks race activations and readiness

**Evidence.** `OnReady` and `OnSecondInstanceSignal` pass `async` lambdas to `DispatcherQueue.TryEnqueue` (`MainWindow.xaml.cs:309-312,599-626`). `TryEnqueue` takes an `Action`, so these become untracked async-void operations. `OnReadyAsync` imports `_pendingBookPath` and then navigates, while a second activation can import/navigate independently; neither path has an activation generation or serialized queue. The imported task can also complete after close begins.

**Impact.** Two double-clicked books can resolve out of order and the older response can overwrite the newer `Web.Source`; duplicate dialogs or post-close UI mutations are possible. An exception after an await can escape the dispatcher because the task is not observed.

**Fix / regression.** Serialize/track readiness and activation operations on the UI thread, attach a cancellation/generation token, and apply navigation/dialogs only for the current operation. Replace async-void dispatcher lambdas with an explicit task bridge. Add deferred fake-importer tests for A/B reordering and close-in-progress, including a throwing importer.

### R2D-05 — Try again still blocks the UI thread

**Evidence.** Window close was moved to `Task.Run`, but `OnRetryClick` still unsubscribes and calls `_host.Dispose()` synchronously (`MainWindow.xaml.cs:557-571`). `Dispose -> Stop -> KillTree` can wait 15 seconds for the control helper, 15 seconds for the backend, and then three seconds for fallback (`BackendHost.cs:361-480,511-529`).

**Impact.** Pressing Try again after a startup/WebView/navigation failure can make the visible error window appear hung for roughly 30 seconds, reproducing the defect D-02 fixed for normal close.

**Fix / regression.** Make retry an async state transition: disable duplicate actions, await old-host disposal off-thread, verify the retry generation is current, then start one replacement host. Add a delayed fake host and assert a UI sentinel runs before disposal completes and that repeated clicks create only one replacement.

### R2D-06 — Published startup errors are misclassified after process exit

**Evidence.** `WaitForReadyOutcomeAsync` checks `_process.HasExited` before reading `server-state.json` (`BackendHost.cs:155-170`). If `serve_bookvoice.py` publishes `state: "error"` and then exits, the method returns `Restartable` at line 160 without ever classifying the published error as fatal. `BackendOutcomePolicy.Classify` is not used here; only the policy's restart budget is used.

**Impact.** A deterministic configuration/import/port failure is retried up to five times, produces misleading “Restarting” status, and ends with a generic give-up message instead of the backend's actionable error. This is a regression in the D-03 fix's intended fatal-versus-restart behavior.

**Fix / regression.** Read the current state first; classify a published `error` as fatal even if the process has exited, and use one shared policy seam. Add a fake state/process test with `error + exited` and assert one fatal event, zero retries, and the original error text.

### R2D-07 — Fatal startup outcomes leave the spawned process running

**Evidence.** `RunAsync` handles `BackendOutcome.Fatal` by calling `Fail` and returning (`BackendHost.cs:91-94`), but it does not cancel/stop the process in that branch. The same return occurs after the 600-second timeout (`WaitForReadyOutcomeAsync`, `:149-185`). The process is only stopped later if the user closes/retries and the host is disposed.

**Impact.** A backend that publishes an error or hangs before ready can remain alive, retain the port/resources, and interfere with the replacement host. The shell can show a fatal error while a backend is still running.

**Fix / regression.** Treat every terminal fatal outcome as owning the spawned process: cancel, stop/kill the tree, and await/record cleanup before raising the final failure. Add a fake-process test for both `error` and timeout and assert no process survives the failure event.

### R2D-08 — Desktop policy tests do not exercise production seams

**Evidence.** `ActivationPayload.FindBookPath` is not called by production; `App.GetBookFromCommandLine` is the actual parser (`App.xaml.cs:48,71,105-110`). `BackendOutcomePolicy.Classify` is also not called by `BackendHost`; only `CanRestart` is used (`BackendHost.cs:209-223`). The tests nevertheless assert the unused tokenizer/parser and the unused classifier (`DesktopPolicyTests.cs:8-27,51-58`).

**Impact:** The suite can remain green while command-line activation or the actual readiness branch regresses, precisely around the single-instance/restart contracts this round changed.

**Fix / regression:** Delete dead helpers/tests or extract and call the production argv predicate and readiness decision from testable seams. Mutation-check the real `App.GetBookFromCommandLine` predicate and `WaitForReadyOutcomeAsync` branch; either mutation must fail a regression test.

## Clean checks

- **F-01 memory fix:** the renderer ZIP builder was removed; the current frontend only navigates to a server endpoint, and the backend plans/iterates bounded file chunks rather than retaining all WAV buffers. The remaining defect is error UX (R2F-03), not renderer memory growth.
- **F-02 media acquisition:** camera and recorder acquisition generations stop late streams and late recorder results; the current tests cover deferred `getUserMedia` resolution.
- **F-04 search ordering:** `mapWithConcurrency` preserves batch item order, so the first match in each ordered batch is now selected even when response completion order differs.
- **F-06 translation races:** the request/edit generations and disabled editor prevent a late translation from replacing edited/new-page text.
- **F-08 library errors:** Home and Library now keep an explicit error state and retry action instead of rendering a successful empty state after a failed list request.
- **F-10 roving widget baseline:** both stages now expose one composite tab stop and Arrow/Home/End/Enter/Space handling; R2F-07 is the remaining sparse-PDF-index defect, and R2F-08 is the long-page performance defect.
- **D-01/D-04/D-05/D-06:** the per-SID named-pipe cross-install forwarding, association ownership check, process disposal in `KillTree`, and Night WebView background parity are present and internally consistent. The session-scope, abandoned-mutex, bounded-read, and retry issues are separate remaining defects.
- **WebView2/UI threading:** successful and `OperationCanceled` navigations are silent, external new-window schemes are allow-listed, and backend events marshal XAML work through `DispatcherQueue`; the untracked async-void callback race is R2D-04.

VERDICT: 18 findings (S1 1, S2 14, S3 3)
