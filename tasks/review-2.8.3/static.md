# Static analysis — BookVoice 2.8.3

HEAD: `c752d11`

Process cleanup: no matching leftover scanner processes found.

Time-box: every command is capped at 300 seconds; no build, desktop compile, or restricted paths touched.

## Python analyzer install

`python -m pip install --user ruff bandit vulture`: succeeded; packages already installed (`ruff 0.16.8`, `bandit 1.9.4`, `vulture 2.16`).

`pip-audit`: skipped intentionally per request (torch/CUDA resolution hang risk).


## Ruff

Command exit: 1; 275 findings. Totals by rule: B008=3, B904=7, B905=2, F401=34, F541=2, F811=1, F821=7, F823=1, F841=6, PLW0602=3, PLW0603=17, PLW1510=7, PLW2901=7, S101=53, S104=9, S105=2, S110=22, S113=6, S310=29, S314=1, S324=4, S603=38, S606=2, S607=12

F*, B*, PLE*, PLW*, and non-test S1xx-S6xx findings (each tagged):

- backend\generate_voices.py:19:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\generate_voices.py:20:13: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\main.py:21:1: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\routes\books.py:78:42: B008 Do not perform function call `File` in argument defaults; instead, perform the call within the function, or read the default from a module-level singleton variable — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\routes\studio.py:254:24: B008 Do not perform function call `File` in argument defaults; instead, perform the call within the function, or read the default from a module-level singleton variable — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\routes\voices.py:156:24: B008 Do not perform function call `File` in argument defaults; instead, perform the call within the function, or read the default from a module-level singleton variable — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\alignment_service.py:298:27: B905 `zip()` without an explicit `strict=` parameter — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\alignment_service.py:358:9: PLW2901 `for` loop variable `start` overwritten by assignment target — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\alignment_service.py:359:9: PLW2901 `for` loop variable `end` overwritten by assignment target — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\alignment_service.py:378:12: PLW0603 Using the global statement to update `_whisper_model` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\book_text_extraction.py:181:16: S314 Using `xml` to parse untrusted data is known to be vulnerable to XML attacks; use `defusedxml` equivalents — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\services\media_tools.py:60:15: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\services\media_tools.py:83:17: B904 Within an `except` clause, raise exceptions with `raise ... from err` or `raise ... from None` to distinguish them from errors in exception handling — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\media_tools.py:87:17: B904 Within an `except` clause, raise exceptions with `raise ... from err` or `raise ... from None` to distinguish them from errors in exception handling — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\ocr_service.py:20:12: PLW0603 Using the global statement to update `_reader` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\ocr_service.py:20:21: PLW0603 Using the global statement to update `_reader_langs` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\downloads.py:8:8: F401 [*] `time` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\downloads.py:12:29: F401 [*] `.voice_profiles._source_record` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\downloads.py:71:5: S606 Starting a process without a shell — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\services\studio_service\manifest.py:15:8: F401 [*] `shutil` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\manifest.py:19:8: F401 [*] `uuid` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\manifest.py:21:25: F401 [*] `contextvars.copy_context` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\media.py:9:8: F401 [*] `re` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\media.py:138:13: F841 Local variable `channels` is assigned to but never used — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\narration.py:4:8: F401 [*] `copy` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\projects.py:8:21: F401 [*] `pathlib.Path` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\recordings.py:10:8: F401 [*] `time` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\recordings.py:11:21: F401 [*] `pathlib.Path` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\repair.py:7:8: F401 [*] `re` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\voice_profiles.py:15:20: F401 [*] `.media._extract_edit_audio` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\studio_service\voice_profiles.py:15:41: F401 [*] `.media._run_media_tool` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\conversion.py:193:9: PLW2901 `for` loop variable `span_start` overwritten by assignment target — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\conversion.py:194:9: PLW2901 `for` loop variable `span_end` overwritten by assignment target — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\conversion.py:277:12: PLW0602 Using global for `_vc_model` but no assignment is done — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\conversion.py:277:23: PLW0602 Using global for `_vc_model_device` but no assignment is done — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\conversion.py:277:41: PLW0602 Using global for `_vc_source_s3gen` but no assignment is done — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\conversion.py:425:21: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:21:37: F401 [*] `services.config_service.app_version` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:79:13: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:381:9: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:398:12: PLW0603 Using the global statement to update `_model` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:398:12: PLW0603 Using the global statement to update `_model` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:398:12: PLW0603 Using the global statement to update `_model` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:398:12: PLW0603 Using the global statement to update `_model` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\model.py:398:20: PLW0603 Using the global statement to update `_model_type` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\queue.py:37:12: PLW0603 Using the global statement to update `_tts_seq` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\queue.py:71:12: PLW0603 Using the global statement to update `_tts_job_queue` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\queue.py:71:28: PLW0603 Using the global statement to update `_tts_worker_started` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\queue.py:136:12: PLW0603 Using the global statement to update `_generation_token` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\streaming.py:14:21: F401 [*] `pathlib.Path` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\synth.py:34:5: F401 [*] `services.path_utils.validate_text_length` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\synth.py:42:5: F401 [*] `.queue.TtsPriority` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\synth.py:327:9: PLW2901 `for` loop variable `sentence` overwritten by assignment target — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\synth.py:362:13: PLW2901 `for` loop variable `w` overwritten by assignment target — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\tts_service\synth.py:368:12: PLW0603 Using the global statement to update `_last_cleanup` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- backend\services\update_service.py:149:10: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\services\update_service.py:249:10: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\services\update_service.py:315:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\services\update_service.py:421:5: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- backend\services\voice_profile_service.py:43:18: S324 Probable use of insecure hash functions in `hashlib`: `sha1` — **likely-real** — undefined/unused or security-relevant code needs review.
- build.py:183:14: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- build.py:224:12: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- build.py:320:9: B904 Within an `except` clause, raise exceptions with `raise ... from err` or `raise ... from None` to distinguish them from errors in exception handling — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- build.py:563:13: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- build.py:564:17: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- build.py:693:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- build.py:749:22: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- build_msi.py:106:14: S324 Probable use of insecure hash functions in `hashlib`: `sha1` — **likely-real** — undefined/unused or security-relevant code needs review.
- build_msi.py:111:20: S324 Probable use of insecure hash functions in `hashlib`: `sha1` — **likely-real** — undefined/unused or security-relevant code needs review.
- build_msi.py:115:19: S324 Probable use of insecure hash functions in `hashlib`: `sha1` — **likely-real** — undefined/unused or security-relevant code needs review.
- build_msi.py:311:5: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- build_msi.py:365:5: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:94:5: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:168:9: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:198:9: PLW2901 `for` loop variable `candidate` overwritten by assignment target — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:279:13: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:573:13: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:573:13: PLW1510 `subprocess.run` without explicit `check` argument — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:612:13: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:612:13: PLW1510 `subprocess.run` without explicit `check` argument — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:613:17: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:710:16: S104 Possible binding to all interfaces — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:823:17: B904 Within an `except` clause, raise exceptions with `raise ... from err` or `raise ... from None` to distinguish them from errors in exception handling — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:886:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:1021:5: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1054:9: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1058:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:1058:9: PLW1510 `subprocess.run` without explicit `check` argument — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1059:13: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1068:5: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1357:24: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:1579:31: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:1638:29: S606 Starting a process without a shell — **likely-real** — undefined/unused or security-relevant code needs review.
- launch.py:1667:13: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1672:13: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1687:17: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launch.py:1706:13: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- launcher_app.py:178:5: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\audit_a11y.py:29:8: F401 [*] `os` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\audit_a11y.py:31:8: F401 [*] `subprocess` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\audit_a11y.py:33:8: F401 [*] `tempfile` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\audit_a11y.py:62:9: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\audit_a11y.py:179:18: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\audit_a11y.py:217:5: F841 Local variable `digest` is assigned to but never used — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\benchmark.py:61:13: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\benchmark.py:112:5: F841 Local variable `started` is assigned to but never used — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\benchmark.py:119:13: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\check_static_sync.py:93:37: B905 `zip()` without an explicit `strict=` parameter — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\make_fixtures.py:17:8: F401 [*] `hashlib` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\measure_vram.py:13:17: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\measure_vram.py:22:9: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\prepare_alignment_model.py:42:12: F401 [*] `torch` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\prepare_release_assets.py:72:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\setup_bootstrapper.py:164:24: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\setup_bootstrapper.py:165:17: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\setup_bootstrapper.py:206:10: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\setup_bootstrapper.py:234:10: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\setup_bootstrapper.py:318:12: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:61:12: PLW0603 Using the global statement to update `PASS` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\simulate_app.py:61:18: PLW0603 Using the global statement to update `FAIL` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\simulate_app.py:86:15: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:88:18: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:132:9: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\simulate_app.py:140:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:140:9: PLW1510 `subprocess.run` without explicit `check` argument — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\simulate_app.py:140:24: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\simulate_app.py:143:9: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\simulate_app.py:174:12: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:626:31: F821 Undefined name `args` — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:627:25: F821 Undefined name `args` — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:628:34: F821 Undefined name `args` — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\simulate_app.py:662:16: F821 Undefined name `args` — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_api.py:17:22: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_api.py:47:16: S113 Probable use of `requests` call without timeout — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_api.py:57:16: S113 Probable use of `requests` call without timeout — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_api.py:67:16: S113 Probable use of `requests` call without timeout — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_api.py:89:16: S113 Probable use of `requests` call without timeout — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_api.py:103:16: S113 Probable use of `requests` call without timeout — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_cloning_api.py:16:22: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_cloning_api.py:46:24: S113 Probable use of `requests` call without timeout — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_exe.py:23:8: F401 [*] `os` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_exe.py:97:18: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:110:12: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:112:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:125:12: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:127:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:147:12: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:154:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:228:12: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:231:38: F821 Undefined name `url` — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:247:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:247:9: PLW1510 `subprocess.run` without explicit `check` argument — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_exe.py:248:13: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_exe.py:284:14: F821 Undefined name `server_log_path` — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:285:20: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:297:27: F821 Undefined name `server_log_path` — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:313:21: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_exe.py:313:21: PLW1510 `subprocess.run` without explicit `check` argument — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_exe.py:314:25: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_gapless_browser.py:42:8: F401 [*] `os` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_gapless_browser.py:46:8: F401 [*] `tempfile` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_gapless_browser.py:129:9: F841 Local variable `body` is assigned to but never used — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_launch.py:6:8: F401 [*] `os` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_launch.py:62:19: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_launch.py:63:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_launch.py:118:20: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:9:8: F401 [*] `os` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_studio.py:47:12: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:49:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:68:12: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:78:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:86:12: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:88:14: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:176:12: PLW0603 Using the global statement to update `PASS` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_studio.py:176:18: PLW0603 Using the global statement to update `FAIL` is discouraged — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_studio.py:208:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:224:13: B904 Within an `except` clause, raise exceptions with `raise ... from err` or `raise ... from None` to distinguish them from errors in exception handling — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_studio.py:236:23: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:258:33: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:378:21: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:396:17: F823 Local variable `PASS` referenced before assignment — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\smoke_studio.py:411:25: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\smoke_studio.py:415:25: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\stage_embed_python.py:53:5: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\stage_embed_python.py:142:13: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\stage_embed_python.py:142:13: PLW1510 `subprocess.run` without explicit `check` argument — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\stage_media_tools.py:71:17: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\stage_runtime_bundle.py:110:17: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\stage_runtime_bundle.py:111:21: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\tools\generate_voices.py:5:8: F401 [*] `shutil` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\tools\generate_voices.py:25:9: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\tools\generate_voices.py:26:13: S607 Starting a process with a partial executable path — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\vendor\axe.py:40:25: F541 [*] f-string without any placeholders — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\vendor\axe.py:44:25: F541 [*] f-string without any placeholders — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\vendor\fetch.py:28:5: F401 [*] `axe.expected_hash_path` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- scripts\vendor\fetch.py:36:15: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\vendor\fetch.py:37:10: S310 Audit URL open for permitted schemes. Allowing use of `file:` or custom schemes is often unexpected. — **likely-real** — undefined/unused or security-relevant code needs review.
- scripts\verify_alignment.py:120:9: S101 Use of `assert` detected — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- serve_bookvoice.py:30:8: F401 [*] `socket` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- serve_bookvoice.py:36:8: F401 [*] `urllib.request` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- serve_bookvoice.py:53:8: F811 [*] Redefinition of unused `port_state` from line 49: `port_state` redefined here — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- serve_bookvoice.py:164:15: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- serve_bookvoice.py:552:9: B904 Within an `except` clause, raise exceptions with `raise ... from err` or `raise ... from None` to distinguish them from errors in exception handling — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- serve_bookvoice.py:557:9: B904 Within an `except` clause, raise exceptions with `raise ... from err` or `raise ... from None` to distinguish them from errors in exception handling — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- tests\test_build_release.py:437:9: F841 Local variable `project` is assigned to but never used — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- tests\test_path_utils.py:10:5: F401 [*] `services.path_utils.MAX_PAGE_INDEX` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- tests\test_security.py:4:8: F401 [*] `re` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- tests\test_voices_upload_offloop.py:13:8: F401 [*] `os` imported but unused — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- tests\test_voices_upload_offloop.py:58:9: F841 Local variable `loop` is assigned to but never used — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- tunnel.py:239:13: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.
- tunnel.py:250:28: S603 `subprocess` call: check for execution of untrusted input — **likely-real** — undefined/unused or security-relevant code needs review.
- tunnel.py:325:13: S110 `try`-`except`-`pass` detected, consider logging the exception — **likely-false-positive** — rule is broad; verify intentional control/tooling context.

### npm audit --omit=dev
Counts: info=0, low=0, moderate=0, high=0, critical=0, total=0
Advisory packages: none
### npm audit (all)
Counts: info=0, low=0, moderate=2, high=2, critical=0, total=4
Advisory packages: @vitest/mocker, nanoid, undici, vitest

### PSScriptAnalyzer
5 warnings, 0 errors in scripts/kill_stale_bookvoice.ps1 (PSUseSingularNouns lines 62,85; PSUseSupportsShouldProcess line 122; PSUseShouldProcessForStateChangingFunctions line 119; PSAvoidUsingEmptyCatchBlock line 136). Each is **likely-false-positive** — script-specific naming/state-change behavior; review if API compatibility is required.

## Bandit

Command timed out after 300 seconds; no findings captured.


## Knip

Command exit 1: 2 unused files (frontend/public/theme-boot.js, frontend/src/hooks/usePageNarration.js); 1 unlisted dependency (pdfjs-dist in frontend/src/components/reader/PdfStage.jsx); 6 unused exports (Toast.jsx COALESCE_MS/EXIT_MS; useTheme.js MODES/isKnownPalette/isKnownMode; useUpdateCheck.js default; api.js API_BASE_URL/AUDIO_BASE_URL/GenerationSupersededError/getStudioJob; pageAudioZip.js safeExportFilename; pdfHighlight.js clearPdfHighlights); 1 duplicate export (useUpdateCheck.js: useUpdateCheck/default). All **likely-real** for unused-code hygiene; verify intended exports and package manifest before removal.

## Vulture

Command exit 1 after 300-second cap: Vulture recursed through backend/.venv and failed with a traceback (plus pydub SyntaxWarnings); no dead-code findings captured. These are **likely-false-positive** for this scan because the command traversed an unintended virtualenv.

## Hygiene

Tracked files over 5 MB: 4 (tools/wix/sdk/vs2017/lib/x64/dutil.lib 5,414,606 bytes; tools/wix/sdk/vs2015/lib/x64/dutil.lib 5,371,030; tools/wix/sdk/vs2017/lib/x86/dutil.lib 5,361,642; tools/wix/sdk/vs2015/lib/x86/dutil.lib 5,331,586). These are bundled tool libraries, **likely-false-positive** for repository hygiene concern.

Tracked files matching .env/.pem/.key/secret: none.

## Tool totals (current)

- Ruff: 275 findings (210 listed under requested filter).
- PLE rules: 0 findings.
- Vulture: exit 1 after 300s cap; 0 findings captured (unintended backend/.venv traversal).
- npm audit prod: 0; all: 4 (2 moderate, 2 high).
- Knip: 2 unused files, 1 unlisted dependency, 6 unused exports, 1 duplicate export.
- PSScriptAnalyzer: 5 warnings, 0 errors.
- Hygiene: 4 files >5 MB; 0 secret-name matches.
- Bandit: timed out after 300s; 0 findings captured.
