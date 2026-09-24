import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import TextEditor from './TextEditor';
import { ToastProvider } from './Toast';
import { translateText } from '../utils/api';

vi.mock('../utils/api', () => ({
    translateText: vi.fn(),
}));

describe('TextEditor translation', () => {
    beforeEach(() => {
        vi.clearAllMocks();
    });

    it('ignores a late translation after the text is edited', async () => {
        let resolveTranslation;
        translateText.mockReturnValue(new Promise((resolve) => { resolveTranslation = resolve; }));
        render(
            <ToastProvider>
                <TextEditor
                    initialText="Hello"
                    onNarrate={vi.fn()}
                    targetLanguage="ar"
                    onTranslateChange={vi.fn()}
                />
            </ToastProvider>
        );

        fireEvent.click(screen.getByRole('button', { name: 'Translate to Arabic' }));
        const editor = screen.getByLabelText('Extracted text');
        expect(editor).toBeDisabled();
        // Simulate an edit event that crossed the render boundary after the
        // request began; the generation guard still has to protect the text.
        editor.disabled = false;
        fireEvent.change(editor, { target: { value: 'Hello, edited' } });
        resolveTranslation({ translatedText: 'مرحبا' });

        await waitFor(() => expect(screen.getByRole('button', { name: 'Translate to Arabic' })).toBeEnabled());
        expect(editor).toHaveValue('Hello, edited');
    });

    it('ignores a late translation from the previous initialText page', async () => {
        let resolveTranslation;
        translateText.mockReturnValue(new Promise((resolve) => { resolveTranslation = resolve; }));
        const { rerender } = render(
            <ToastProvider>
                <TextEditor
                    initialText="First page"
                    onNarrate={vi.fn()}
                    targetLanguage="ar"
                    onTranslateChange={vi.fn()}
                />
            </ToastProvider>
        );

        fireEvent.click(screen.getByRole('button', { name: 'Translate to Arabic' }));
        rerender(
            <ToastProvider>
                <TextEditor
                    initialText="Second page"
                    onNarrate={vi.fn()}
                    targetLanguage="ar"
                    onTranslateChange={vi.fn()}
                />
            </ToastProvider>
        );
        expect(screen.getByLabelText('Extracted text')).toHaveValue('Second page');
        resolveTranslation({ translatedText: 'الصفحة الأولى' });

        await waitFor(() => expect(screen.getByRole('button', { name: 'Translate to Arabic' })).toBeEnabled());
        expect(screen.getByLabelText('Extracted text')).toHaveValue('Second page');
    });

    it('applies translatedText and explains the data boundary', async () => {
        translateText.mockResolvedValue({ translatedText: 'مرحبا' });
        render(
            <ToastProvider>
                <TextEditor
                    initialText="Hello"
                    onNarrate={vi.fn()}
                    targetLanguage="ar"
                    onTranslateChange={vi.fn()}
                />
            </ToastProvider>
        );

        fireEvent.click(screen.getByRole('button', { name: 'Translate to Arabic' }));

        await waitFor(() => expect(screen.getByLabelText('Extracted text')).toHaveValue('مرحبا'));
        expect(translateText).toHaveBeenCalledWith('Hello', 'ar');
        expect(screen.getByText(/selected text is sent to Google Translate/i)).toHaveTextContent(
            'OCR, TTS, and Voice Studio remain local. No telemetry.'
        );
    });
});
