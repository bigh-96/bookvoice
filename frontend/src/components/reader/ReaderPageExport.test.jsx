import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import ReaderPageExport from './ReaderPageExport';

const api = vi.hoisted(() => ({
    exportCachedAudio: vi.fn(),
    getPreparedPage: vi.fn(),
}));

vi.mock('../../utils/api', async (importOriginal) => ({
    ...(await importOriginal()),
    ...api,
}));

const toast = {
    info: vi.fn(),
    success: vi.fn(),
    error: vi.fn(),
};

function renderExport() {
    return render(
        <ReaderPageExport
            book={{ id: 'book/one', title: 'Reader Book' }}
            profile={{ id: 'profile/one' }}
            currentPage={1}
            numPages={3}
            currentPreparedAudio={{ audioUrl: '/api/books/book-one/profiles/profile-one/pages/1/audio' }}
            modelReady
            sessionId="session-1"
            toast={toast}
        />,
    );
}

describe('ReaderPageExport', () => {
    afterEach(() => {
        vi.restoreAllMocks();
        vi.clearAllMocks();
        vi.unstubAllGlobals();
    });

    it('navigates directly to the backend range archive without loading or buffering pages', async () => {
        api.getPreparedPage.mockRejectedValue(new Error('client-side range loading is forbidden'));
        const fetchMock = vi.fn();
        vi.stubGlobal('fetch', fetchMock);
        const clickedLinks = [];
        vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function captureClick() {
            clickedLinks.push(this.href);
        });

        renderExport();
        fireEvent.click(screen.getByRole('button', { name: 'Download page audio' }));
        fireEvent.click(screen.getByRole('button', { name: 'Download a range (ZIP)' }));
        fireEvent.click(screen.getByRole('button', { name: 'Download range ZIP' }));

        await waitFor(() => expect(clickedLinks).toHaveLength(1));
        expect(clickedLinks[0]).toContain(
            '/api/books/book%2Fone/profiles/profile%2Fone/page-audio?start_page=1&end_page=1',
        );
        expect(api.getPreparedPage).not.toHaveBeenCalled();
        expect(fetchMock).not.toHaveBeenCalled();
        expect(toast.error).not.toHaveBeenCalled();
    });
});
