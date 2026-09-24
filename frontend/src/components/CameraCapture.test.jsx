import React, { StrictMode } from 'react';
import { act, render, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import CameraCapture from './CameraCapture';

const originalMediaDevices = Object.getOwnPropertyDescriptor(navigator, 'mediaDevices');

function setMediaDevices(value) {
    Object.defineProperty(navigator, 'mediaDevices', {
        value,
        configurable: true,
        writable: true,
    });
}

function deferred() {
    let resolve;
    const promise = new Promise((settle) => {
        resolve = settle;
    });
    return { promise, resolve };
}

describe('CameraCapture', () => {
    beforeEach(() => {
        vi.restoreAllMocks();
    });

    afterEach(() => {
        if (originalMediaDevices) {
            Object.defineProperty(navigator, 'mediaDevices', originalMediaDevices);
        } else {
            delete navigator.mediaDevices;
        }
    });

    it('stops a camera stream that resolves after unmount', async () => {
        let resolveStream;
        const streamPromise = new Promise((resolve) => {
            resolveStream = resolve;
        });
        const track = { stop: vi.fn() };
        setMediaDevices({ getUserMedia: vi.fn().mockReturnValue(streamPromise) });

        const { unmount } = render(<CameraCapture onCapture={vi.fn()} />);
        unmount();
        await act(async () => resolveStream({
            getTracks: () => [track],
            getVideoTracks: () => [track],
        }));

        await waitFor(() => expect(track.stop).toHaveBeenCalledOnce());
    });

    it('rejects a Strict Mode setup A stream after setup B acquires', async () => {
        const first = deferred();
        const second = deferred();
        const firstTrack = { stop: vi.fn() };
        const secondTrack = { stop: vi.fn() };
        const firstStream = {
            getTracks: () => [firstTrack],
            getVideoTracks: () => [firstTrack],
        };
        const secondStream = {
            getTracks: () => [secondTrack],
            getVideoTracks: () => [secondTrack],
        };
        setMediaDevices({
            getUserMedia: vi.fn()
                .mockReturnValueOnce(first.promise)
                .mockReturnValueOnce(second.promise),
        });

        const { container } = render(
            <StrictMode>
                <CameraCapture onCapture={vi.fn()} />
            </StrictMode>,
        );
        await act(async () => {
            second.resolve(secondStream);
            await second.promise;
        });
        expect(container.querySelector('video').srcObject).toBe(secondStream);

        await act(async () => {
            first.resolve(firstStream);
            await first.promise;
        });

        expect(firstTrack.stop).toHaveBeenCalledOnce();
        expect(container.querySelector('video').srcObject).toBe(secondStream);
    });
});
