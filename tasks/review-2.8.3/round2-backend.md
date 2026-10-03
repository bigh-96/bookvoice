# BookVoice 2.8.3 round 2 — Python/backend/build review

**Reviewed HEAD:** `5e50bf5` (range `d787d4b..HEAD`, 45 commits)  
**Scope:** `backend/`, launchers, build/packaging/scripts, tests, CI, deploy, and the documented frontend API contract. Product code was not modified. The only file created by this review is this report.

## Verification

- `cmd /c "set PYTEST_DISABLE_PLUGIN_AUTOLOAD=1&& python -m pytest -q"`: **513 passed, 44 subtests passed**.
- Reviewed the previous round's `backend-build.md`, then inspected the fixing commits and current implementations for updater validation/download/handoff, EPUB extraction/XML hardening, library mutation/job cancellation, LAN origin policy, Modal deployment, and launcher handoff.
- No `build.py`/`build_msi.py`, `dist/`, `installer/`, or `%LocalAppData%\\BookVoice` command was run.

| ID | Severity | Confidence | Finding | Location | Proposed fix | Regression test |
|---|---|---|---|---|---|---|
| R2B-01 | S1 | confirmed | Update install still trusts a staged executable after download; a local tamper between staging and install is executed. | `backend/services/update_service.py:357-382`; `launch.py:85-98,1522-1529` | Re-fetch and validate the release manifest immediately before writing the sentinel and again before spawning; verify exact size and SHA-256, containment under the selected version directory, and `is_newer`. Treat any mismatch as a failed update. | Stage a valid fake installer, mutate it, mock the manifest response with the original hash, call `begin_install`, and assert it raises and writes no sentinel; repeat immediately before the watchdog handoff. |
| R2B-02 | S2 | confirmed | Replacement/delete protection has a check-then-act race: `start_preparation()` reads `_books_replacing` before acquiring `_lock`, so a replacement can start after the check and before/while the mutation marker is installed. | `backend/services/book_library_service.py:72-80,891-912,1423-1436,1440-1444` | Make the marker check and preparation registration one atomic critical section. Hold the same lock from checking `_books_replacing` through writing the preparation manifest/adding the job; do not perform the check outside the lock. | Synchronize a replacement marker insertion with a blocked preparation call and assert preparation is rejected; repeat for delete and `.bookvoice` replacement. |
| R2B-03 | S2 | confirmed | EPUB expanded-size accounting is per unique ZIP member, not per spine reference; a small chapter repeated many times is expanded into a huge in-memory chapter list. | `backend/services/book_text_extraction.py:28-42,54-63,243-266` | Enforce a cumulative expanded/read budget while resolving and reading spine documents, deduplicate or reject repeated spine references, and cap chapter count. Apply the budget to bytes actually read, not only central-directory `file_size`. | Build an EPUB with one small chapter and thousands of identical `<itemref>` entries; assert bounded rejection (or a documented deduplicated result) rather than acceptance. |
| R2B-04 | S3 | confirmed | Modal deployment documentation still describes a remote GPU worker and per-window progress/cancellation, while the checked-in deployment runs the local gateway in the web container. | `deploy/README.md:197-225` vs `deploy/modal_app.py:40-46,162-182` | Update the billing/shape section to the local-in-container architecture and remove the stale remote progress/cancellation claims. | Contract test or docs grep asserting no `remote_executor`/remote-worker claims remain, plus a mocked Modal import/startup test. |

## Details

### R2B-01 — Updater install has a post-download integrity gap (S1, confirmed)

`download_installer()` verifies the manifest size and SHA-256 before `os.replace()` (`backend/services/update_service.py:289-335`). However, `begin_install()` only validates the version, checks that the staged path exists, and checks that its resolved path remains under the updates directory (`backend/services/update_service.py:366-373`). It does not re-read the release manifest or compare the staged file's size/hash immediately before writing `update-pending.json` (`backend/services/update_service.py:375-382`). `launch.py:91-98` then launches the path from that sentinel, and the watchdog consumes it at `launch.py:1522-1529`.

A throwaway probe staged `BookVoice-Launcher.exe`, changed its bytes to `tampered`, and called `begin_install()` with the version/newer guards mocked. It returned successfully and wrote the tampered path. This is a TOCTOU/integrity failure: a local process, stale/corrupt file, or another user-writable process can replace the downloaded executable and cause execution without the release manifest check. The prior round explicitly required the checksum to be rechecked before sentinel/spawn; that requirement remains incomplete.

**Impact:** the update trust boundary is bypassed after a successful download. On a desktop where the data directory is writable by another process/account, the update action can execute a different file. Even without an attacker, a corrupted staged file is handed off rather than rejected.

**Fix / regression:** carry the expected manifest identity with the staged state or refetch it at handoff; verify exact byte count and SHA-256 and version/path containment before writing the sentinel, then repeat the same validation in the launcher immediately before `Popen`. Do not spawn if any check fails, and preserve the existing file for diagnosis or remove it. Add a fail-first test that mutates the staged file after download and asserts no sentinel and no process spawn; add a second test for a file replaced between backend exit and launcher handoff.

### R2B-02 — Preparation can race replacement/deletion (S2, confirmed)

`start_preparation()` performs `if book_id in _books_replacing` before `with _lock` (`backend/services/book_library_service.py:1440-1444`). Replacement and deletion install/remove the marker under `_lock` (`backend/services/book_library_service.py:72-80`), but the preparation path does not recheck after acquiring the lock. A replacement can therefore pass the unlocked check, pause, and have `_begin_book_mutation()` install the marker before the preparation worker is registered. The worker can then synthesize while the directory is being stopped/replaced, defeating the intended “block new preparation” policy. The throwaway probe demonstrated that manipulating the marker during the pre-lock window lets the call continue far enough to recurse/raise rather than being rejected as busy; the exact scheduling is timing-dependent, but the check-then-act window is directly present in production code.

**Impact:** a delete or archive replacement can race a newly started preparation, causing writes against a directory being removed/replaced, stale jobs, failed imports, or partial user data. The new marker logic fixes the original join-under-lock deadlock but not this registration race.

**Fix / regression:** perform the membership check while holding `_lock` and keep that lock through `_start_preparation_locked()` registration and manifest write. Alternatively add an explicit mutation generation and have the worker verify it before every write, but the atomic check/register approach is simpler. Add a barrier-controlled concurrency test for delete and `.bookvoice` replacement, asserting the preparation request receives the documented busy response and no worker/job is created.

### R2B-03 — Repeated EPUB spine entries bypass the expansion budget (S2, confirmed)

The new guard sums each unique `ZipInfo.file_size` and rejects high per-member ratios (`backend/services/book_text_extraction.py:28-42`), but `_spine_documents()` returns one document path for every `<itemref>` (`backend/services/book_text_extraction.py:243-266`), and `extract_epub()` reads and materializes a chapter for every returned path (`backend/services/book_text_extraction.py:54-63`). The declared archive total therefore does not bound the total bytes/text actually extracted. A throwaway EPUB with one 1-byte XHTML member and 2,000 identical spine references was accepted and returned 2,000 chapters. Scaling the reference count to the 20,000-entry cap can create a very large Python list and repeated parsing/allocations from a small archive.

**Impact:** a malicious EPUB can still cause substantial CPU and memory consumption despite the decompression-bomb fix. The 2 GiB upload limit does not protect against this small-input amplification.

**Fix / regression:** count actual member reads/expanded output and cap cumulative text bytes and chapter count; reject duplicate spine IDs or deduplicate documents before reading. Keep the existing central-directory checks for ordinary members. Add a test with a small repeated chapter and enough references to cross the new cumulative budget, asserting a bounded 4xx/ValueError.

### R2B-04 — Modal docs contradict the shipped deployment (S3, confirmed)

`deploy/modal_app.py:40-46,162-182` explicitly runs API and generation in the same GPU container through the local gateway. `deploy/README.md:197-203` correctly says this, but the following bullets at `216-219` still say remote progress is coarse, cancellation crosses a process boundary, and describe a worker. Those statements cannot be true for the current checked-in code and can cause operators to make incorrect billing/cancellation assumptions.

**Impact:** documentation misstates the hosted architecture and behavior; no desktop code is affected.

**Fix / regression:** rewrite those bullets to local-container progress/cancellation and add a lightweight docs contract test or grep that fails if the obsolete remote-worker terminology returns.

## Areas checked with no additional actionable gap

- Updater HTTPS-only URLs, strict version parsing, updates-directory containment, and failed partial cleanup are present and covered by the current tests. The remaining handoff integrity hole is R2B-01.
- LAN origin matching is now exact on scheme/host/port and tests cover different private hosts, ports, `.local`, and public addresses. No separate actionable gap found beyond the documented no-password LAN exposure.
- Library cancellation now marks jobs under the lock, releases it before joining, and rejoins only after workers finish. The race in registration is R2B-02; no additional join-under-lock defect was confirmed.
- EPUB XML entity/DOCTYPE/encoding guards were reviewed against the new tests; predefined entities and declared legacy encodings remain accepted. No separate actionable parser regression found beyond R2B-03.
- Modal no longer imports the removed `services.remote_execution`; the current deployment imports and returns the FastAPI app directly. The stale documentation is R2B-04.
- CI runs the backend tests and static-sync check; no actionable Python/build CI omission was confirmed in the reviewed workflow.
- Build/package staging was inspected for the prior package-copy and bundled `port_state.py` fixes. No new packaging defect was confirmed without running the prohibited build commands.

VERDICT: 4 findings (S1 1, S2 2, S3 1)
