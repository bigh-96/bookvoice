# Findings index — 2026-09-24 review of v2.8.3 (`d787d4b`)

Stable IDs index the three review reports in this directory. Severity: **S1**
user-visible breakage/security, **S2** major gap/regression, **S3** polish,
accessibility, or hygiene. All findings were remediated on the review branch;
`fixed` means the listed implementation commit is present in `master`.

| ID | Sev | Finding | Primary location | Fixing commit(s) | Status |
|---|---|---|---|---|---|
| B-01 | S1 | Updater accepted unchecked versions and paths outside the updates directory. | `backend/services/update_service.py`; `backend/routes/updates.py`; `launch.py` | `09f0c0d`, `fa67aa0` | fixed |
| B-02 | S1 | Modal deployment referenced removed remote-execution code. | `deploy/modal_app.py`; `backend/services/generation_gateway.py` | `b9861e6`, `3d587ef` | fixed |
| B-03 | S2 | EPUB imports lacked decompression/resource expansion caps. | `backend/routes/books.py`; `backend/services/book_text_extraction.py` | `7562b00` | fixed |
| B-04 | S2 | Preparation stop/join could deadlock while holding the library lock. | `backend/services/book_library_service.py` | `c752d11` | fixed |
| B-05 | S2 | LAN mode trusted arbitrary private origins and ignored host ports. | `backend/services/security.py`; `launch.py` | `092faf5`, `69cc32f` | fixed |
| B-06 | S2 | Failed updater downloads left partials and permitted racing retries. | `backend/services/update_service.py` | `b1b3b90` | fixed |
| B-07 | S3 | Chunked bootstrap manifests bypassed the size limit. | `scripts/setup_bootstrapper.py` | `1916eb7` | fixed |
| F-01 | S1 | Range ZIP export retained all WAVs and allocated a second full buffer. | `frontend/src/components/reader/ReaderPageExport.jsx`; `frontend/src/utils/pageAudioZip.js` | `8be539e` | fixed |
| F-02 | S1 | Camera/microphone promises could install live streams after unmount. | `frontend/src/components/CameraCapture.jsx`; `frontend/src/components/StudioRecorder.jsx` | `489fdca` | fixed |
| F-03 | S2 | Overlapping book-action polls could resurrect terminal jobs. | `frontend/src/hooks/useBookActions.js` | `51f5bcc` | fixed |
| F-04 | S2 | Concurrent text search could return a later page instead of the first match. | `frontend/src/hooks/reader/useServerPageText.js` | `6956047` | fixed |
| F-05 | S2 | Reader page/audio loads were not request-scoped. | `frontend/src/components/reader/Reader.jsx`; `frontend/src/hooks/reader/useReaderNarration.js` | `bc15638` | fixed |
| F-06 | S2 | Late Scanner translation could overwrite current edits or page text. | `frontend/src/components/TextEditor.jsx` | `c8fe1b2` | fixed |
| F-07 | S2 | Voice Studio project opening was last-response-wins. | `frontend/src/components/VoiceStudio.jsx` | `135e05f` | fixed |
| F-08 | S2 | Home/Library load failures were rendered as an empty library. | `frontend/src/App.jsx`; `frontend/src/hooks/reader/usePreparedLibrary.js` | `454fc57` | fixed |
| F-09 | S2 | README claimed media-key support while the integration was orphaned. | `README.md`; `frontend/src/utils/mediaSession.js` | `07ccab4` | fixed |
| F-10 | S2 | Word pronunciation was not keyboard-accessible and had excessive tab stops. | `frontend/src/components/reader/PdfStage.jsx`; `TextStage.jsx`; `pdfHighlight.js` | `a94e6d9` | fixed |
| D-01 | S2 | Cross-install activation used per-install IPC files and lost requests. | `desktop/BookVoice.App/Backend/SingleInstance.cs`; `App.xaml.cs`; `MainWindow.xaml.cs` | `8329cc6`, `3850a9e`, `46d4658`, `99924f8` | fixed |
| D-02 | S2 | Window close synchronously disposed the backend on the UI thread. | `desktop/BookVoice.App/MainWindow.xaml.cs`; `BackendHost.cs` | `e26e37b`, `05f783b`, `1ab3371` | fixed |
| D-03 | S2 | Restartable early backend exits were mislabeled fatal. | `desktop/BookVoice.App/Backend/BackendHost.cs` | `94863f8` | fixed |
| D-04 | S2 | Unregister could remove another application's `.bookvoice` choice. | `desktop/BookVoice.App/Backend/BookVoiceFileAssociation.cs` | `2a0701b` | fixed |
| D-05 | S3 | Graceful backend shutdown leaked the process wrapper. | `desktop/BookVoice.App/Backend/BackendHost.cs` | `94863f8` | fixed |
| D-06 | S3 | WebView host background disagreed with the frontend Night token. | `desktop/BookVoice.App/MainWindow.xaml`; `frontend/src/styles/tokens.css` | `38dced0` | fixed |
| S-01 | S3 | `simulate_app.py` referenced undefined `args`. | `scripts/simulate_app.py` | `6718cb1` | fixed |
| S-02 | S3 | `smoke_exe.py` had undefined names in executable flows. | `scripts/smoke_exe.py` | `5ff7563` | fixed |
| S-03 | S3 | Studio smoke counters could be referenced before initialization. | `scripts/smoke_studio.py` | `b951362`, `2707b49` | fixed |
| S-04 | S2 | EPUB XML entity handling accepted unsafe entity subsets/encodings. | `backend/services/book_text_extraction.py` | `607a254`, `1aa2868`, `89985e4` | fixed |
| S-05 | S3 | Unused Python imports/code produced dead-code findings. | `serve_bookvoice.py`; `backend/services` | `28665f0` | fixed |
| S-06 | S1 | Update/bootstrap URLs did not consistently require HTTPS. | `backend/services/update_service.py`; `scripts/setup_bootstrapper.py` | `8ac94a8`, `1916eb7` | fixed |
| S-07 | S3 | Non-security SHA-1 uses lacked explicit intent. | `backend/services/voice_profile_service.py`; `build_msi.py` | `0cca751` | fixed |
| S-08 | S3 | PowerShell stale-process stop errors were silently swallowed. | `scripts/kill_stale_bookvoice.ps1` | `cd0a09f` | fixed |
| S-09 | S3 | Knip reported dead files/exports and the HTML-loaded boot script. | `frontend/` | `74b40db`, `6c9e129` | fixed |
| S-10 | S3 | `pdfjs-dist` was used directly without being declared directly. | `frontend/package.json`; `PdfStage.jsx` | `3078b15` | fixed |
| S-11 | S2 | Development dependency advisories were reported. | `frontend/package-lock.json`; `frontend/package.json` | `4132a19` | fixed |

## Director follow-ups

- B-04 race window: cancellation/join ordering was bounded and retryable in
  `c752d11`.
- B-05 host-port parsing: exact origin handling and URL parsing are in
  `092faf5` and `69cc32f`.
- S-04 DOCTYPE/entity refinements: `1aa2868` and `89985e4`.
- D-01 per-user atomic election and continuously available current-user pipe:
  `8329cc6`, `3850a9e`, and `99924f8`.
- D-02 hide-on-close shutdown: `e26e37b` and `05f783b`.
