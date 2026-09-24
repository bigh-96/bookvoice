export function safeExportFilename(value, fallback = 'book') {
    const title = String(value || fallback)
        .replace(/\.(pdf|epub|txt|md)$/i, '')
        .replace(/[<>:"/\\|?*]/g, '-');
    const printable = [...title]
        .filter((character) => character.charCodeAt(0) >= 32)
        .join('')
        .replace(/[. ]+$/g, '')
        .trim();
    return printable || fallback;
}

export function pageAudioFilename(bookTitle, page) {
    return `${safeExportFilename(bookTitle)}-page-${page}.wav`;
}

/** Pass through a canonical single-page WAV URL without fetching or repackaging it. */
export function createSinglePageDownload({ bookTitle, page, audioUrl }) {
    if (!audioUrl) throw new Error(`Page ${page} has no prepared audio.`);
    return {
        downloadUrl: audioUrl,
        filename: pageAudioFilename(bookTitle, page),
    };
}
