import { describe, expect, it } from 'vitest';
import { createSinglePageDownload } from './pageAudioDownload';

describe('single-page audio downloads', () => {
    it('passes the prepared WAV URL through with a stable filename', () => {
        expect(createSinglePageDownload({
            bookTitle: 'My Book.pdf',
            page: 7,
            audioUrl: '/audio/page-7.wav',
        })).toEqual({
            downloadUrl: '/audio/page-7.wav',
            filename: 'My Book-page-7.wav',
        });
    });
});
