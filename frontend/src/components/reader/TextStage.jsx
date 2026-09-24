import { useRovingWordFocus } from '../../hooks/reader/useRovingWordFocus';

/**
 * TextStage — the plain-text book view (EPUB / TXT / MD).
 *
 * The page text comes from props (resolved by `useReaderPageLifecycle` in
 * the parent); this component is a presentational wrapper that applies
 * the displayZoom and provides a sensible paper-and-ink reading column.
 *
 * Paragraph structure: the page text is split on blank-line boundaries
 * (one or more blank lines between non-empty lines). A single newline
 * inside a paragraph is preserved as a soft wrap (CSS does the visual
 * wrapping); the structural break is the blank line. Real <p> elements
 * get real paragraph margins and selection behaviour; `text-indent` and
 * `text-align` continue to work for first-line styling.
 */
function splitParagraphs(text) {
    return String(text || '')
        .split(/\n\s*\n+/)
        .map((para) => para.replace(/\n+/g, ' ').trim())
        .filter((para) => para.length > 0);
}

export default function TextStage({ text, pageNumber, numPages, displayZoom, isLoading, currentWord, onWordActivate }) {
    const paragraphs = splitParagraphs(text);
    const words = paragraphs.flatMap((paragraph) => paragraph.split(/\s+/).filter(Boolean));
    const instructionId = `text-page-${pageNumber}-word-instructions`;
    const { activeIndex, handleKeyDown, setActiveIndex } = useRovingWordFocus({
        count: words.length,
        followIndex: currentWord,
        onActivate: (index) => onWordActivate?.(words[index]),
    });

    // Loading the next page must not look like an empty result. Render a
    // skeleton while the page is being resolved; show the empty state only
    // when the fetch has completed and the page is genuinely empty. (F-09.)
    if (isLoading) {
        return (
            <div
                className="text-page-column text-page-column--loading"
                data-testid="reader-page-skeleton"
                aria-busy="true"
                aria-label={`Loading page ${pageNumber} of ${numPages}`}
            >
                <div className="skeleton skeleton--block" aria-hidden="true" />
                <div className="skeleton skeleton--block" aria-hidden="true" />
                <div className="skeleton skeleton--block skeleton--short" aria-hidden="true" />
            </div>
        );
    }
    if (!text) {
        return (
            <div className="text-page-empty" role="status" data-testid="reader-page-empty">
                <p>No text for page {pageNumber} yet.</p>
            </div>
        );
    }
    let runningIndex = 0;
    return (
        <>
            <span id={instructionId} className="sr-only">
                Use arrow keys to move between words, Home or End to jump, and Enter or Space to pronounce.
            </span>
            <div
                className="text-page-column"
                style={{ zoom: displayZoom }}
                role="listbox"
                tabIndex={0}
                aria-label={`Pronunciation controls for page ${pageNumber} of ${numPages}`}
                aria-describedby={instructionId}
                aria-activedescendant={words.length ? `text-page-${pageNumber}-word-${activeIndex}` : undefined}
                onKeyDown={handleKeyDown}
            >
                {paragraphs.map((paragraph, paragraphIndex) => {
                    const paragraphWords = paragraph.split(/\s+/).filter(Boolean);
                    const paragraphStart = runningIndex;
                    runningIndex += paragraphWords.length;
                    return (
                        <p key={paragraphIndex}>
                            {paragraphWords.map((word, wordIndex) => {
                                const globalIndex = paragraphStart + wordIndex;
                                const isCurrent = Number.isFinite(currentWord) && globalIndex === currentWord;
                                const isActive = globalIndex === activeIndex;
                                return (
                                    <button
                                        type="button"
                                        key={`${paragraphIndex}-${wordIndex}`}
                                        id={`text-page-${pageNumber}-word-${globalIndex}`}
                                        role="option"
                                        tabIndex={-1}
                                        aria-selected={isActive}
                                        className={`reader-word${isCurrent ? ' is-current-word' : ''}${isActive ? ' is-roving-active' : ''}`}
                                        onClick={() => {
                                            setActiveIndex(globalIndex);
                                            onWordActivate?.(word);
                                        }}
                                        aria-label={`Pronounce ${word}`}
                                    >
                                        {word}
                                        {wordIndex < paragraphWords.length - 1 ? ' ' : ''}
                                    </button>
                                );
                            })}
                        </p>
                    );
                })}
            </div>
        </>
    );
}
