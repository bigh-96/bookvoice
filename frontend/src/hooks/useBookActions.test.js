import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useBookActions } from './useBookActions';

vi.mock('../utils/api', () => ({
    bookAudiobookContentUrl: vi.fn(() => '/content/audiobook'),
    cancelBookAudiobook: vi.fn(),
    cancelBookPreparation: vi.fn(),
    createBookArchive: vi.fn(),
    createBookAudiobook: vi.fn(),
    createBookPreparation: vi.fn(),
    getBookAudiobook: vi.fn(),
    getBookPreparation: vi.fn(),
}));

import {
    createBookPreparation,
    getBookPreparation,
} from '../utils/api';

function deferred() {
    let resolve;
    const promise = new Promise((settle) => {
        resolve = settle;
    });
    return { promise, resolve };
}

describe('useBookActions', () => {
    beforeEach(() => {
        vi.useFakeTimers();
        vi.clearAllMocks();
    });

    afterEach(() => {
        vi.useRealTimers();
    });

    it('does not resurrect preparation after a newer poll completes', async () => {
        createBookPreparation.mockResolvedValue({
            id: 'prepare-1',
            status: 'RUNNING',
            completedPages: [],
            totalPages: 8,
        });
        const staleRunning = deferred();
        getBookPreparation
            .mockImplementationOnce(() => staleRunning.promise)
            .mockResolvedValueOnce({ status: 'COMPLETED', completedPages: Array(8).fill(true) });
        const toast = { success: vi.fn(), error: vi.fn() };
        const { result } = renderHook(() => useBookActions({
            toast,
            getVoiceId: () => 'voice-1',
            getLanguageId: () => 'en',
        }));

        await act(async () => result.current.prepareBook({ id: 'book-1', title: 'One', pageCount: 8 }));
        act(() => vi.advanceTimersByTime(1500));
        act(() => vi.advanceTimersByTime(1500));
        await act(async () => Promise.resolve());
        expect(result.current.jobs['book-1']).toBeUndefined();

        await act(async () => staleRunning.resolve({
            status: 'RUNNING',
            completedPages: Array(2).fill(true),
            totalPages: 8,
        }));

        expect(result.current.jobs['book-1']).toBeUndefined();
        expect(toast.success).toHaveBeenCalledTimes(2);
    });
});
