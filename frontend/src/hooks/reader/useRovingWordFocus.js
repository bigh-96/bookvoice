import { useCallback, useEffect, useState } from 'react';

const clamp = (value, count) => {
    if (count <= 0) return 0;
    return Math.max(0, Math.min(count - 1, value));
};

/**
 * Shared keyboard model for word pronunciation composites. The composite owns
 * focus; active descendants move without adding every word to the tab order.
 */
export function useRovingWordFocus({ count, onActivate, followIndex = -1 }) {
    const [activeIndex, setActiveIndexState] = useState(() => clamp(followIndex, count));

    const setActiveIndex = useCallback((index) => {
        setActiveIndexState((current) => {
            if (index === 'first') return 0;
            if (index === 'last') return Math.max(0, count - 1);
            if (index === 'next') return clamp(current + 1, count);
            if (index === 'previous') return clamp(current - 1, count);
            return clamp(index, count);
        });
    }, [count]);

    useEffect(() => {
        if (followIndex >= 0) setActiveIndex(followIndex);
    }, [followIndex, setActiveIndex]);

    useEffect(() => {
        setActiveIndexState((current) => clamp(current, count));
    }, [count]);

    const handleKeyDown = useCallback((event) => {
        const movement = {
            ArrowRight: 'next',
            ArrowDown: 'next',
            ArrowLeft: 'previous',
            ArrowUp: 'previous',
            Home: 'first',
            End: 'last',
        }[event.key];
        if (movement) {
            event.preventDefault();
            setActiveIndex(movement);
            return;
        }
        if (event.key === 'Enter' || event.key === ' ') {
            event.preventDefault();
            onActivate?.(activeIndex);
        }
    }, [activeIndex, onActivate, setActiveIndex]);

    return {
        activeIndex: clamp(activeIndex, count),
        handleKeyDown,
        setActiveIndex,
    };
}
