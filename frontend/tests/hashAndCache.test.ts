import { describe, expect, it } from 'vitest';
import { cyrb53 } from '../src/utils/hash';
import { LruCache } from '../src/utils/lruCache';

describe('cyrb53 fast 53-bit hash', () => {
    it('produces deterministic base36 digests for identical inputs', () => {
        const input = 'int main() { return 0; }';
        const first = cyrb53(input);
        const second = cyrb53(input);

        expect(first).toBe(second);
        expect(first.length).toBeGreaterThan(0);
    });

    it('produces distinct digests for single-character mutations (avalanche property)', () => {
        const hashA = cyrb53('E = mc^2');
        const hashB = cyrb53('E = mc^3');

        expect(hashA).not.toBe(hashB);
    });

    it('respects custom seed values and handles empty or Unicode strings', () => {
        const defaultSeed = cyrb53('NppOmniMark', 0);
        const customSeed = cyrb53('NppOmniMark', 42);
        const emptyHash = cyrb53('');
        const unicodeHash = cyrb53('∇ × B = μ₀J + μ₀ε₀ ∂E/∂t 🚀');

        expect(defaultSeed).not.toBe(customSeed);
        expect(emptyHash).toBeTruthy();
        expect(unicodeHash).toBeTruthy();
        expect(emptyHash).not.toBe(unicodeHash);
    });
});

describe('LruCache<K, V> O(1) eviction and telemetry', () => {
    it('rejects invalid capacities', () => {
        expect(() => new LruCache<string, number>(0)).toThrow(RangeError);
        expect(() => new LruCache<string, number>(-5)).toThrow(RangeError);
    });

    it('evicts the least recently used entry when capacity is exceeded', () => {
        const cache = new LruCache<string, string>(3);

        cache.set('k1', 'v1');
        cache.set('k2', 'v2');
        cache.set('k3', 'v3');
        expect(cache.size).toBe(3);

        // Inserting k4 should evict k1 (oldest)
        cache.set('k4', 'v4');
        expect(cache.size).toBe(3);
        expect(cache.get('k1')).toBeUndefined();
        expect(cache.get('k2')).toBe('v2');
        expect(cache.get('k3')).toBe('v3');
        expect(cache.get('k4')).toBe('v4');
    });

    it('promotes accessed keys to most-recently-used on get(), but not on peek()', () => {
        const cache = new LruCache<string, number>(2);

        cache.set('a', 1);
        cache.set('b', 2);

        // Access 'a' via get() so 'b' becomes the least recently used
        expect(cache.get('a')).toBe(1);

        // Peek at 'b' without promoting it
        expect(cache.peek('b')).toBe(2);

        // Insert 'c': 'b' must be evicted while 'a' remains cached
        cache.set('c', 3);
        expect(cache.peek('b')).toBeUndefined();
        expect(cache.get('a')).toBe(1);
        expect(cache.get('c')).toBe(3);
    });

    it('tracks hits, misses, and hitRate accurately', () => {
        const cache = new LruCache<string, string>(4);

        expect(cache.hitRate).toBe(0);

        cache.set('eq1', '<span class="katex">1</span>');
        expect(cache.get('eq1')).toBe('<span class="katex">1</span>'); // hit 1
        expect(cache.get('eq1')).toBe('<span class="katex">1</span>'); // hit 2
        expect(cache.get('eq_missing')).toBeUndefined(); // miss 1
        expect(cache.get('eq1')).toBe('<span class="katex">1</span>'); // hit 3

        const stats = cache.getStats();
        expect(stats.hits).toBe(3);
        expect(stats.misses).toBe(1);
        expect(stats.hitRate).toBeCloseTo(75, 5);
        expect(stats.size).toBe(1);
        expect(stats.capacity).toBe(4);

        cache.clear(true);
        expect(cache.size).toBe(0);
        expect(cache.hits).toBe(0);
        expect(cache.misses).toBe(0);
    });
});
