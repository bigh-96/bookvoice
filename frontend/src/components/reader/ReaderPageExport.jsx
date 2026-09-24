import { useEffect, useRef, useState } from 'react';
import { Download } from 'lucide-react';
import {
    exportCachedAudio,
    preparedPageAudioArchiveUrl,
} from '../../utils/api';
import { createSinglePageDownload } from '../../utils/pageAudioDownload';
import { usePopoverMenu } from '../../hooks/usePopoverMenu';

function downloadFile(url, filename) {
    const link = document.createElement('a');
    if (filename) link.download = filename;
    link.href = url;
    document.body.appendChild(link);
    link.click();
    link.remove();
}

export default function ReaderPageExport({
    book,
    profile,
    currentPage,
    numPages,
    currentPreparedAudio,
    modelReady,
    sessionId,
    toast,
}) {
    const [open, setOpen] = useState(false);
    const [showRange, setShowRange] = useState(false);
    const [startPage, setStartPage] = useState(String(currentPage));
    const [endPage, setEndPage] = useState(String(currentPage));
    const triggerRef = useRef(null);
    const popoverRef = useRef(null);

    usePopoverMenu({
        open,
        containerRef: popoverRef,
        triggerRef,
        onClose: () => setOpen(false),
    });

    useEffect(() => {
        setStartPage(String(currentPage));
        setEndPage(String(currentPage));
        setShowRange(false);
    }, [currentPage, book?.id]);

    if (!book) return null;
    const hasPreparedAudio = Boolean(currentPreparedAudio?.audioUrl);
    const disabledReason = !modelReady
        ? 'The narration model is not ready.'
        : hasPreparedAudio
            ? ''
            : `Page ${currentPage} has no prepared audio. Generate it first.`;

    const downloadCurrentPage = async () => {
        try {
            let audioUrl = currentPreparedAudio?.audioUrl;
            try {
                const exported = await exportCachedAudio(sessionId, currentPage, currentPage);
                if (exported.pages.includes(currentPage)) audioUrl = exported.audioUrl;
            } catch (error) {
                if (!audioUrl) throw error;
            }
            const file = createSinglePageDownload({
                bookTitle: book.title,
                page: currentPage,
                audioUrl,
            });
            downloadFile(file.downloadUrl, file.filename);
            toast.success(`Downloaded page ${currentPage} audio.`);
        } catch (error) {
            toast.error(error?.message || `Could not download page ${currentPage} audio.`);
        }
    };

    const downloadRange = () => {
        const start = Number(startPage);
        const end = Number(endPage);
        if (!Number.isInteger(start) || !Number.isInteger(end) || start < 1 || end < start || end > numPages) {
            toast.error('Choose a valid inclusive page range.');
            return;
        }
        downloadFile(preparedPageAudioArchiveUrl(book.id, profile?.id, start, end));
        toast.info(`Downloading pages ${start}–${end}…`);
    };

    return (
        <div className="reader-nav-menu-group reader-page-audio-options">
            <span className="reader-nav-menu-label">Page audio</span>
            <button
                type="button"
                className="btn secondary btn-compact"
                ref={triggerRef}
                aria-haspopup="true"
                aria-expanded={open}
                disabled={Boolean(disabledReason)}
                title={disabledReason || 'Download prepared page audio'}
                onClick={() => setOpen((value) => !value)}
            >
                <Download size={14} aria-hidden="true" />
                Download page audio
            </button>
            {open && (
                <div
                    className="reader-page-audio-popover"
                    role="group"
                    aria-label="Page audio export options"
                    ref={popoverRef}
                >
                    {hasPreparedAudio && (
                        <button
                            type="button"
                            className="btn secondary btn-compact"
                            onClick={downloadCurrentPage}
                        >
                            Download this page (WAV)
                        </button>
                    )}
                    <button
                        type="button"
                        className="btn secondary btn-compact"
                        onClick={() => setShowRange(true)}
                    >
                        Download a range (ZIP)
                    </button>
                    {showRange && (
                        <div className="reader-export-range">
                            <label>
                                Start page
                                <input
                                    type="number"
                                    min={1}
                                    max={numPages || 1}
                                    value={startPage}
                                    onChange={(event) => setStartPage(event.target.value)}
                                />
                            </label>
                            <label>
                                End page
                                <input
                                    type="number"
                                    min={1}
                                    max={numPages || 1}
                                    value={endPage}
                                    onChange={(event) => setEndPage(event.target.value)}
                                />
                            </label>
                            <button
                                type="button"
                                className="btn primary btn-compact"
                                onClick={downloadRange}
                            >
                                Download range ZIP
                            </button>
                        </div>
                    )}
                </div>
            )}
        </div>
    );
}
