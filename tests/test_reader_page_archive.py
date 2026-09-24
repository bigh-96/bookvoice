from __future__ import annotations

import asyncio
import io
import json
import os
import struct
import sys
import tempfile
import unittest
import wave
import zipfile
from pathlib import Path
from unittest.mock import patch
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parents[1]
BACKEND = ROOT / "backend"
if str(BACKEND) not in sys.path:
    sys.path.insert(0, str(BACKEND))

from fastapi import FastAPI, HTTPException  # noqa: E402
from fastapi.testclient import TestClient  # noqa: E402

from routes import books as book_routes  # noqa: E402
from services import book_library_service as library  # noqa: E402


def valid_wav_bytes(marker: int = 0) -> bytes:
    payload = io.BytesIO()
    with wave.open(payload, "wb") as output:
        output.setnchannels(1)
        output.setsampwidth(2)
        output.setframerate(24_000)
        output.writeframes(struct.pack("<h", marker) * 2_400)
    return payload.getvalue()


class _BoundedReader:
    def __init__(self, handle, read_sizes):
        self._handle = handle
        self._read_sizes = read_sizes

    def read(self, size=-1):
        if size is None or size < 0:
            raise AssertionError("unbounded archive read")
        self._read_sizes.append(size)
        return self._handle.read(size)

    def __enter__(self):
        return self

    def __exit__(self, *_args):
        self._handle.close()

    def __getattr__(self, name):
        return getattr(self._handle, name)


class ReaderPageArchiveTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.previous = os.environ.get("DATA_DIR")
        os.environ["DATA_DIR"] = self.temp.name
        library._jobs.clear()
        library._archives.clear()
        app = FastAPI()
        app.include_router(book_routes.router, prefix="/api/books")
        self.client = TestClient(app)

    def tearDown(self):
        if self.previous is None:
            os.environ.pop("DATA_DIR", None)
        else:
            os.environ["DATA_DIR"] = self.previous
        self.temp.cleanup()

    def _book_with_audio(self, *, prepared_pages: tuple[int, ...] = (1, 2), page_count: int = 3):
        book = library.import_pdf(b"%PDF fixture", "Reader Book.pdf")
        for page in range(1, page_count + 1):
            library.save_page(book["id"], page, f"Page {page}", page_count)
        profile = library.profile_id("Aria", "en")
        for page in prepared_pages:
            source = Path(self.temp.name) / f"source-{page}.wav"
            source.write_bytes(valid_wav_bytes(page))
            library.mark_page_audio(book["id"], profile, page, source, [], 0.1, "Aria", "en")
            source.unlink()
        return book, profile

    def test_streams_stored_pages_manifest_and_attachment_without_artifacts(self):
        book, profile = self._book_with_audio()
        before = sorted(path.relative_to(self.temp.name) for path in Path(self.temp.name).rglob("*"))

        read_sizes = []
        real_open = Path.open

        def bounded_open(path, *args, **kwargs):
            handle = real_open(path, *args, **kwargs)
            if path.name.startswith("page-") and path.suffix == ".wav":
                return _BoundedReader(handle, read_sizes)
            return handle

        with patch.object(Path, "open", new=bounded_open), patch.object(
            Path, "read_bytes", side_effect=AssertionError("whole-file read")
        ):
            response = self.client.get(
                f"/api/books/{book['id']}/profiles/{profile}/page-audio",
                params={"start_page": 1, "end_page": 2},
            )

        self.assertEqual(response.status_code, 200, response.text)
        self.assertEqual(response.headers["content-type"], "application/zip")
        disposition = response.headers["content-disposition"]
        self.assertTrue(disposition.startswith("attachment;"))
        self.assertIn("Reader Book-pages-1-2.zip", unquote(disposition))
        with zipfile.ZipFile(io.BytesIO(response.content)) as bundle:
            self.assertIsNone(bundle.testzip())
            self.assertEqual(bundle.namelist(), ["page-1.wav", "page-2.wav", "manifest.json"])
            self.assertTrue(all(info.compress_type == zipfile.ZIP_STORED for info in bundle.infolist()))
            self.assertEqual(bundle.read("page-1.wav"), valid_wav_bytes(1))
            manifest_bytes = bundle.read("manifest.json")
            manifest = json.loads(manifest_bytes)
        expected_manifest = {
            "bookTitle": "Reader Book",
            "pageCount": 2,
            "startPage": 1,
            "endPage": 2,
            "exportedAt": manifest["exportedAt"],
        }
        self.assertEqual(manifest, expected_manifest)
        self.assertRegex(manifest["exportedAt"], r"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$")
        self.assertEqual(
            manifest_bytes,
            json.dumps(expected_manifest, indent=2, ensure_ascii=False).encode("utf-8"),
        )
        self.assertTrue(read_sizes)
        self.assertLessEqual(max(read_sizes), library.FILE_CHUNK_BYTES)
        after = sorted(path.relative_to(self.temp.name) for path in Path(self.temp.name).rglob("*"))
        self.assertEqual(after, before)

    def test_rejects_invalid_ranges_profiles_and_unsafe_book_ids(self):
        book, profile = self._book_with_audio()
        base = f"/api/books/{book['id']}/profiles/{profile}/page-audio"
        for params in (
            {"start_page": 2, "end_page": 1},
            {"start_page": 0, "end_page": 1},
            {"start_page": 1, "end_page": 4},
        ):
            with self.subTest(params=params):
                response = self.client.get(base, params=params)
                self.assertEqual(response.status_code, 400, response.text)

        response = self.client.get(
            f"/api/books/{book['id']}/profiles/unsafe-profile/page-audio",
            params={"start_page": 1, "end_page": 1},
        )
        self.assertEqual(response.status_code, 400, response.text)
        with self.assertRaises(HTTPException) as raised:
            asyncio.run(
                book_routes.download_prepared_page_archive(
                    "../book", profile, 1, 1
                )
            )
        self.assertEqual(raised.exception.status_code, 400)

    def test_rejects_a_range_when_any_page_is_not_prepared(self):
        book, profile = self._book_with_audio(prepared_pages=(1,))
        response = self.client.get(
            f"/api/books/{book['id']}/profiles/{profile}/page-audio",
            params={"start_page": 1, "end_page": 2},
        )
        self.assertEqual(response.status_code, 409, response.text)
        self.assertIn("page 2", response.text.lower())

    def test_rejects_a_member_changed_after_archive_preflight(self):
        book, profile = self._book_with_audio(prepared_pages=(1,))
        audio = library.page_audio_path(book["id"], profile, 1)
        archive = library.prepare_page_audio_archive(book["id"], profile, 1, 1)
        changed = bytearray(valid_wav_bytes(1))
        changed[-2:] = b"\xff\x7f"
        audio.write_bytes(changed)

        with self.assertRaisesRegex(RuntimeError, "changed while streaming"):
            list(library.iter_prepared_page_audio_archive(archive))

    def test_zip64_records_cover_large_members_and_offsets(self):
        large = library._StoredZipEntry(
            "page-1.wav", 0x1_0000_0000, 0x1234_5678, data=b""
        )
        manifest = library._StoredZipEntry("manifest.json", 2, 0xABCD_EF01, data=b"{}")
        entries, central_size, central_offset, needs_zip64 = library._plan_stored_zip(
            [large, manifest], dos_time=0, dos_date=0
        )
        self.assertTrue(entries[0].zip64_sizes)
        self.assertTrue(entries[1].zip64_offset)
        self.assertGreater(central_offset, 0xFFFF_FFFF)
        self.assertTrue(needs_zip64)

        local = library._stored_zip_local_header(entries[0])
        self.assertEqual(struct.unpack_from("<H", local, 4)[0], 45)
        self.assertEqual(struct.unpack_from("<II", local, 18), (0xFFFF_FFFF, 0xFFFF_FFFF))
        name_length, extra_length = struct.unpack_from("<HH", local, 26)
        extra = local[30 + name_length:30 + name_length + extra_length]
        self.assertEqual(struct.unpack_from("<HHQQ", extra), (1, 16, 0x1_0000_0000, 0x1_0000_0000))

        central = library._stored_zip_central_record(entries[1])
        self.assertEqual(struct.unpack_from("<H", central, 6)[0], 45)
        self.assertEqual(struct.unpack_from("<I", central, 42)[0], 0xFFFF_FFFF)
        name_length, extra_length = struct.unpack_from("<HH", central, 28)
        extra = central[46 + name_length:46 + name_length + extra_length]
        self.assertEqual(struct.unpack_from("<H", extra)[0], 1)
        self.assertEqual(struct.unpack_from("<Q", extra, 4)[0], entries[1].local_offset)

        end_record, locator = library._stored_zip_end_records(
            len(entries), central_size, central_offset
        )
        self.assertEqual(end_record[:4], b"PK\x06\x06")
        self.assertEqual(locator[:4], b"PK\x06\x07")
        self.assertEqual(
            struct.unpack_from("<Q", locator, 8)[0], central_offset + central_size
        )


if __name__ == "__main__":
    unittest.main()
