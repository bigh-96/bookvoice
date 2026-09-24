import { useCallback, useEffect, useState } from 'react';
import { listPreparedBooks } from '../../utils/api';

/**
 * Prepared-book library state.
 *
 * The pre-migration viewer owned `libraryBooks`, `libraryPending`, the
 * `useEffect` that loads the list on mount, and the polling-style
 * `updatePreparedProgress` side effect. This hook lifts the *list* out
 * (refresh, isLoading, setList) and leaves the per-book progress sync
 * to the consumer — different books need different progress fields, and
 * the consumer's throttle/visibility-flush lives in `useReaderProgress`.
 *
 * @param {object} [args]
 * @param {(error: Error) => void} [args.onError]  Toast-style handler for
 *   load failures. The hook does not call `toast` directly so it stays
 *   independent of the toast system.
 *
 * @returns {{
 *   books: object[],
 *   isLoading: boolean,
 *   refresh: () => Promise<void>,
 *   setBooks: (next: object[]) => void,
 * }}
 */
export function usePreparedLibrary({ onError } = {}) {
    const [books, setBooks] = useState([]);
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState(null);

    const refresh = useCallback(async () => {
        setIsLoading(true);
        setError(null);
        try {
            const next = await listPreparedBooks();
            setBooks(Array.isArray(next) ? next : []);
            return next;
        } catch (loadError) {
            const err = loadError instanceof Error ? loadError : new Error(String(loadError));
            setError(err);
            if (onError) onError(err);
            return null;
        } finally {
            setIsLoading(false);
        }
    }, [onError]);

    useEffect(() => {
        let cancelled = false;
        (async () => {
            try {
                const next = await listPreparedBooks();
                if (cancelled) return;
                setBooks(Array.isArray(next) ? next : []);
                setError(null);
            } catch (loadError) {
                if (cancelled) return;
                const err = loadError instanceof Error ? loadError : new Error(String(loadError));
                setError(err);
                if (onError) onError(err);
            } finally {
                if (!cancelled) setIsLoading(false);
            }
        })();
        return () => { cancelled = true; };
        // The initial fetch runs once on mount; later updates go through
        // the returned `refresh` function.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, []);

    return { books, isLoading, error, refresh, retry: refresh, setBooks };
}
