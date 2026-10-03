# BookVoice 2.8.3 Python/backend-build review

**HEAD:** `d787d4b` (released 2.8.2)  
**Review date:** 2026-09-24  
**Scope:** Python backend, launchers, build/packaging, CI, and deployment documentation. Read-only review; product code was not modified. The baseline command completed successfully: `489 passed, 28 subtests passed in 137.10s`.

| ID | Sev | Confidence | Finding | Location | Proposed fix | Regression test |
|---|---|---|---|---|---|---|
| B-01 | S1 | confirmed | Update install accepts an unchecked version path and can execute an attacker-selected `BookVoice-Launcher.exe` outside the updates directory. | `backend/services/update_service.py:222-225,339-359`; `backend/routes/updates.py:41-48`; `launch.py:85-99,1522-1529` | Validate version with the existing strict semver parser, require `is_newer`, resolve the candidate and enforce it is inside `_updates_dir()`, then re-check SHA-256 against the release manifest immediately before writing the sentinel/spawning. | Add API/service tests posting `../evil` and an absolute/backslash traversal; assert 400 and no sentinel/Popen. Add a valid-version test proving the sentinel points under `DATA_DIR/updates`. |
| B-02 | S1 | confirmed | Modal deployment is internally impossible: the checked-in deployment imports and registers the removed `services.remote_execution` module, while `generation_gateway` no longer has `run_remote_job`. | `deploy/modal_app.py:186-189,249-253`; `backend/services/generation_gateway.py:77-85`; `CHANGELOG.md:193-200` | Either restore the remote-execution API and wire it into the gateway, or remove the Modal GPU split and deploy the same local gateway; update `deploy/README.md` to match the shipped implementation. | Import/construct the Modal web entry in a test with Modal mocked and assert startup succeeds; a generation smoke test must assert the selected gateway path actually executes. |
| B-03 | S2 | confirmed | EPUB import is vulnerable to decompression/resource exhaustion: a small compressed member is expanded wholly in memory, with no uncompressed-size, member-count, or total-expansion cap. | `backend/routes/books.py:46-66,92-107`; `backend/services/book_text_extraction.py:17-35,221-239`; `backend/services/book_library_service.py:381-428` | Inspect `ZipInfo` before reading; enforce bounded entry count, per-entry and total uncompressed bytes, reject suspicious compression ratios, and stream/copy text with the same budget. | Create a zip whose tiny compressed chapter expands beyond the configured cap and assert import returns a bounded 4xx/ValueError without materializing the expanded text. |
| B-04 | S2 | confirmed | Prepared-book import/delete can deadlock or become un-retryable because `_stop_book_jobs()` joins workers while holding the shared lock; a worker commonly needs that same lock to persist cancellation. | `backend/services/book_library_service.py:548-576,1061-1066`; probe output: `RuntimeError Book preparation is still stopping; try again shortly.` | Mark cancellation under the lock, release it, join workers, then reacquire it for state cleanup and the atomic directory swap. Ensure every timeout/cancellation path is retryable and does not leave stale jobs. | Start a real or controlled preparation worker that needs `_lock`, concurrently import/delete, and assert the operation completes (or returns a controlled busy response) without a 10-second join timeout/deadlock. |
| B-05 | S2 | likely | LAN mode trusts every private-origin hostname and ignores the request host/port, so any browser page served from any private address can call the API when LAN exposure is explicitly enabled. | `backend/services/security.py:47-66,158-161`; probe: `http://evil.local:8000` and `http://192.168.1.5:9999` accepted for request host `127.0.0.1:8000`; `launch.py:978-995` | When allowing LAN origins, require the origin host to equal the actual request host (or an explicitly configured exact origin), and do not treat arbitrary `.local`/single-label names as authorization. Keep the no-password warning, but do not use a broad private-host predicate as the access control. | Extend LAN-origin tests with a different private hostname/port and assert 403; retain a same-host LAN case. |
| B-06 | S2 | confirmed | The release updater can leave stale/partial state and a running download thread after a failed attempt; `start_download()` only serializes while state is `downloading`, and failed workers do not remove `.part` files. | `backend/services/update_service.py:286-317,321-336` | Delete or quarantine partials on terminal failure, make state transitions generation-safe, and ensure a second request cannot race a failing worker. Persist/reuse only verified complete files. | Mock `urlopen` to fail after bytes, then retry; assert `.part` is removed, state is failed, and a retry starts exactly once. Add concurrent request test. |
| B-07 | S3 | likely | `scripts/setup_bootstrapper.py` caps manifest size only when `Content-Length` is present; chunked responses are passed directly to `json.load()` and can exceed the stated 16 MiB bound. | `scripts/setup_bootstrapper.py:205-213` | Read at most `MAX_MANIFEST_BYTES + 1` from the response and reject before JSON parsing, regardless of headers. | Serve a chunked/headerless oversized manifest and assert a bounded error rather than JSON loading it. |

## Detail

### B-01 — Updater path traversal / arbitrary staged executable (S1, confirmed)

`staged_installer(version)` builds `_updates_dir() / version / LAUNCHER_ASSET` without validating `version` or resolving the result. `POST /api/updates/install` passes the request string directly to `begin_install()`, which only checks that the resulting file exists and is non-empty. `launch.py` then executes that path as the installer. A local API caller can use `version=../evil` (and Windows accepts backslash traversal as well) to select any same-named file reachable from the updates directory. The probe created `DATA_DIR/updates/../evil/BookVoice-Launcher.exe` and `staged_installer('../evil')` returned that outside path.

Impact: a caller that can reach the unauthenticated desktop update API can turn the update-install action into execution of an arbitrary existing `BookVoice-Launcher.exe`-named file, or a file placed by another local process. Even where the attacker cannot create the file, this crosses the intended update directory boundary and defeats the checksum/manifest trust model. The route also does not call `is_newer()` on install, so an old or arbitrary staged path is accepted.

Fix: reuse `parse_version()`/`is_newer()` for both download and install; reject any version that is not a strict release tuple; use `Path.resolve(strict=False)` and `is_relative_to(_updates_dir().resolve())`; then verify the file size and SHA-256 against the release manifest immediately before handoff. Do not write a sentinel until all checks pass.

Regression test: create a sentinel-like executable outside a temporary `DATA_DIR/updates`; POST `{"version":"../evil"}` and a backslash/absolute variant; assert 400, no `update-pending.json`, and no `subprocess.Popen`. Add a positive test for a valid newer version and assert the resolved path is inside the updates directory.

### B-02 — Modal deployment references removed execution code (S1, confirmed)

The repository's Modal deployment explicitly says the web process registers an executor and the GPU worker calls `run_remote_job()` (`deploy/modal_app.py:186-189,249-253`). The current gateway documents that the remote executor was removed in 2.8.0 and only implements `_run_local()` (`backend/services/generation_gateway.py:1-7,77-85`). A direct probe importing `services.remote_execution` fails with `ModuleNotFoundError`. The checked-in `CHANGELOG.md:193-200` and `deploy/README.md:211-214` still claim the remote split, so this is both a deployment crash and a documentation contract mismatch.

Impact: `modal deploy` starts a web function whose first request/startup imports a missing module; the documented GPU scale-to-zero generation path cannot work. The desktop build is unaffected, but the documented hosted deployment is user-visible broken.

Fix: decide on one supported architecture. For the simplest clean cutover, remove the stale remote executor calls and document Modal as a local in-process deployment (or add a real optional remote executor API and tests). If remote execution is intended, restore the module and gateway dispatch atomically, including cancellation, result commit, and error behavior.

Regression test: mock Modal, import the web entry, and assert startup does not import a nonexistent module; then exercise one narration/repair/conversion job through the selected dispatch. Also grep/contract-test the deployment docs for the removed symbol so docs cannot silently drift.

### B-03 — EPUB decompression bomb / unbounded memory expansion (S2, confirmed)

The upload route permits a 2 GiB compressed upload, then `extract_epub()` opens every referenced member with `bundle.read()` and parses it into memory. There is no check of `ZipInfo.file_size`, total expanded size, entry count, or compression ratio. The archive safety logic in `book_library_service._safe_archive_members()` applies only to `.bookvoice` archives, not EPUB imports. A throwaway EPUB with a 20,000,000-character chapter compressed to about 20 KiB was accepted and expanded to 20,000,000 characters in the probe; a larger ratio/size can exhaust RAM or disk before the page-save stage.

Impact: opening a malicious or accidentally huge EPUB can freeze/crash the backend (and on hosted deployments consume the worker), rather than returning a bounded validation error. The 2 GiB upload cap is not a meaningful expansion bound.

Fix: validate the EPUB ZIP central directory before reading: cap member count, each member's declared uncompressed size, cumulative uncompressed size, and a conservative expansion ratio. Read in bounded chunks where possible, and enforce the same cap while extracting.

Regression test: generate a tiny ZIP containing an over-limit declared/expanded chapter and assert import rejects it before extraction; also test cumulative limits and a normal EPUB.

### B-04 — Import/delete can deadlock while stopping preparation (S2, confirmed)

`delete_book()` calls `_stop_book_jobs()`; `.bookvoice` import calls it while already holding `_lock` (`book_library_service.py:1061-1066`). `_stop_book_jobs()` sets cancellation under `_lock`, then joins worker threads while the lock remains held by the caller. The worker's normal completion/cancellation path calls `_update_job()`/`_persist_job()`, both of which acquire the same `RLock`. In a controlled probe where the worker attempted to acquire `_lock` after cancellation, `_stop_book_jobs(..., timeout=.2)` raised `RuntimeError: Book preparation is still stopping; try again shortly.` This is not merely theoretical: preparation is daemon-threaded and its finalizer persists under `_lock`.

Impact: importing a replacement archive or deleting a book while narration is preparing can fail after the timeout, leave cancellation/import state half-applied, and make a user retry the operation. A worker can remain alive while the directory swap/delete proceeds or is rejected.

Fix: separate state transition from waiting. Under `_lock`, mark jobs cancelled and detach handles; release `_lock`; join each worker; reacquire `_lock` to remove completed job records. Keep the directory swap under the lock only after joins. Use bounded joins with a clear retryable busy response and ensure cancellation cannot be persisted while the caller owns the lock.

Regression test: use a worker that records lock acquisition during cancellation, run delete/import concurrently, and assert it returns successfully or a controlled 409 without timeout/deadlock; verify no stale job remains after the worker exits.

### B-05 — Broad private-origin LAN policy (S2, likely)

With `BOOKVOICE_ALLOW_PRIVATE_ORIGINS=1` (automatically enabled for an explicitly allowed LAN bind), `is_allowed_browser_origin()` returns true for any private IP, `.local`, or single-label hostname, without matching it to the request's Host or port. The probe accepted `http://evil.local:8000` and `http://192.168.1.5:9999` while the request host was `127.0.0.1:8000`. This is broader than “allow the phone at the machine's current address” and is not an authentication boundary; any web page on a reachable private network can issue API requests when the server is exposed without a password. The docs explicitly warn that no password gives full access, so this is a defense-in-depth/origin-policy defect rather than a claim that LAN mode is password-protected.

Impact: a malicious page on the LAN can perform state-changing operations (delete books/projects, upload/translate, trigger jobs) against the unauthenticated server. If a deployment has a password, credentialed cross-origin behavior still deserves exact-origin enforcement; broad private-origin trust weakens the intended browser-origin protection.

Fix: derive the exact browser origin from the bound address/host and require a same-host origin, or maintain an explicit exact-origin allowlist. Treat `.local` and single-label names as untrusted unless configured. Do not use `allow_private_origins` as a blanket authorization rule.

Regression test: test same-host LAN origin, a different private IP, a different port, `.local`, and a public origin. Only the configured/same-host case should pass.

### B-06 — Updater failure leaves partial downloads and weak state serialization (S2, confirmed)

`download_installer()` writes `updates/<version>/BookVoice-Launcher.exe.part`; on network/read exceptions it does not remove the partial, and `start_download()` only rejects a second request while `_download.state == "downloading"`. The worker sets `failed` only after the exception, but a request racing that transition can start a second download against the same partial path. The implementation also has no generation token to invalidate a worker that was superseded.

Impact: a failed update leaves disk residue and can cause concurrent writers/corrupted/ambiguous retry state. Repeated failures can consume disk up to the 1 GiB cap per version, and a later status/install decision may observe stale state.

Fix: use a unique temporary file per attempt (or lock the whole download), delete/quarantine partials on every terminal failure, and atomically transition `downloading -> failed/ready`. Ensure only one active attempt per version and that retries cannot append to an old partial.

Regression test: mock `urlopen` to fail after a chunk, call retry concurrently, and assert no `.part` remains, only one worker runs, and the next attempt starts from a clean file.

### B-07 — Chunked manifest response bypasses size cap (S3, likely)

`setup_bootstrapper.fetch_manifest()` checks `response.length` when available but then calls `json.load(response)` without limiting the read. A server/proxy can omit Content-Length (or use chunked transfer), so the documented 16 MiB manifest bound is not enforced. The same function is used by the standalone installer, so this is a bootstrap-time memory/resource issue rather than a normal API request.

Impact: a hostile or malfunctioning manifest endpoint can make the installer allocate/read an unbounded response before validation. The endpoint is normally GitHub, but `--manifest-url` explicitly permits an operator-supplied URL.

Fix: read at most `MAX_MANIFEST_BYTES + 1` bytes and reject before parsing, independent of headers.

Regression test: use a response object with `length=None` yielding an oversized chunk stream; assert a bounded error and no JSON parse.

## Summary

- **S1:** 2 (B-01 updater path traversal/arbitrary installer execution; B-02 Modal deployment crash)
- **S2:** 4 (B-03 EPUB decompression bomb; B-04 preparation lock/join deadlock; B-05 broad LAN origin trust; B-06 updater partial/race handling)
- **S3:** 1 (B-07 chunked manifest cap bypass)
- **Top 5:** B-01, B-02, B-03, B-04, B-05.

Evidence: full baseline suite passed (`489 passed, 28 subtests`); targeted probes confirmed B-01, B-03, B-04, B-05, and B-07 behaviors. No product files were changed and no build/MSI command was run.
