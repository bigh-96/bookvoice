import { useEffect } from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import PdfStage from './PdfStage';

vi.mock('react-pdf', () => ({
    Document: ({ children, onLoadSuccess }) => {
        useEffect(() => {
            onLoadSuccess?.({ numPages: 3 });
        }, [onLoadSuccess]);
        return <div data-testid="pdf-document-mock">{children}</div>;
    },
    Page: (props) => (props.pageText ? (
        <>
            {props.pageText.split(/\s+/).filter(Boolean).map((word) => (
                <span key={word}>{word}</span>
            ))}
        </>
    ) : (
        <div
            data-testid="pdf-page-mock"
            data-page-number={props.pageNumber}
            data-text-layer={String(props.renderTextLayer)}
            data-annotation-layer={String(props.renderAnnotationLayer)}
        >
            PDF page
        </div>
    )),
    pdfjs: { GlobalWorkerOptions: { workerSrc: '' } },
}));

vi.mock('pdfjs-dist/build/pdf.worker.min.mjs?url', () => ({ default: '/pdf.worker.mjs' }));

// The stage measures its viewport with ResizeObserver; jsdom has none.
globalThis.ResizeObserver = class {
    observe() {}
    disconnect() {}
};

describe('PdfStage', () => {
    it('prompts to open a PDF when no file is loaded', () => {
        render(<PdfStage file={null} pageNumber={1} displayZoom={1} />);
        expect(screen.getByText('Open a PDF to start reading.')).toBeInTheDocument();
        expect(screen.queryByTestId('pdf-document-mock')).not.toBeInTheDocument();
    });

    it('renders the Document/Page pair and reports the loaded proxy', () => {
        const onDocumentLoad = vi.fn();
        render(
            <PdfStage
                file={{ name: 'book.pdf' }}
                pageNumber={2}
                displayZoom={1.25}
                onDocumentLoad={onDocumentLoad}
            />
        );
        expect(screen.getByTestId('pdf-document-mock')).toBeInTheDocument();
        const page = screen.getByTestId('pdf-page-mock');
        expect(page).toHaveAttribute('data-page-number', '2');
        expect(page).toHaveAttribute('data-text-layer', 'true');
        expect(page).toHaveAttribute('data-annotation-layer', 'false');
        expect(onDocumentLoad).toHaveBeenCalledWith({ numPages: 3 });
    });

    it('coalesces resize bursts into a single pending measure per frame (F-44)', () => {
        let observerCallback = null;
        globalThis.ResizeObserver = class {
            constructor(cb) { observerCallback = cb; }
            observe() {}
            disconnect() {}
        };
        const pending = new Map();
        let nextHandle = 0;
        const rafSpy = vi.spyOn(globalThis, 'requestAnimationFrame').mockImplementation((fn) => {
            nextHandle += 1;
            pending.set(nextHandle, fn);
            return nextHandle;
        });
        const cafSpy = vi.spyOn(globalThis, 'cancelAnimationFrame').mockImplementation((handle) => {
            pending.delete(handle);
        });
        try {
            render(<PdfStage file={{ name: 'book.pdf' }} pageNumber={1} displayZoom={1} />);
            expect(observerCallback).toBeTruthy();
            // Dragging a window edge fires a burst of observations; the old
            // wiring measured (and re-rendered the page) synchronously per
            // one. Now at most ONE measure may be in flight per frame.
            for (let i = 0; i < 5; i += 1) observerCallback([]);
            expect(pending.size).toBe(1);
            for (const fn of pending.values()) fn();
        } finally {
            rafSpy.mockRestore();
            cafSpy.mockRestore();
            globalThis.ResizeObserver = class {
                observe() {}
                disconnect() {}
            };
        }
    });
    it('uses one roving tab stop and activates PDF words from the keyboard', async () => {
        const onWordActivate = vi.fn();
        render(
            <PdfStage
                file={{ name: 'book.pdf' }}
                pageNumber={1}
                pageText="One two three"
                displayZoom={1}
                hasMeasuredTimings
                onWordActivate={onWordActivate}
            />
        );
        await waitFor(() => expect(document.querySelectorAll('[role="option"]').length).toBe(3));
        const composite = document.querySelector('[role="listbox"]');
        const words = [...document.querySelectorAll('[role="option"]')];
        expect(composite).toHaveAttribute('tabindex', '0');
        expect(composite).toHaveAttribute('aria-activedescendant', words[0].id);
        expect(words.every((word) => word.getAttribute('tabindex') === '-1')).toBe(true);
        fireEvent.keyDown(composite, { key: 'ArrowRight' });
        fireEvent.keyDown(composite, { key: 'Enter' });
        expect(onWordActivate).toHaveBeenCalledWith('two', 1);
        fireEvent.click(words[2]);
        expect(onWordActivate).toHaveBeenCalledWith('three', 2);
    });
    it('keeps PDF word activation unavailable without measured timings', async () => {
        const onWordActivate = vi.fn();
        render(
            <PdfStage
                file={{ name: 'book.pdf' }}
                pageNumber={1}
                pageText="One two three"
                displayZoom={1}
                onWordActivate={onWordActivate}
            />
        );
        await waitFor(() => expect(document.querySelector('[role="listbox"]')).toHaveAttribute('aria-disabled', 'true'));
        expect(document.querySelectorAll('[role="option"]').length).toBe(0);
        fireEvent.keyDown(document.querySelector('[role="listbox"]'), { key: 'Enter' });
        expect(onWordActivate).not.toHaveBeenCalled();
    });
});
