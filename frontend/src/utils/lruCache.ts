/**
 * Snapshot of cache performance telemetry exposed to the diagnostic HUD.
 */
export interface CacheStats {
  readonly hits: number;
  readonly misses: number;
  readonly size: number;
  readonly capacity: number;
  readonly hitRate: number;
}

/**
 * Generic O(1) Least-Recently-Used (LRU) cache backed by a JavaScript Map.
 * Preserves insertion order to evict the least recently accessed entry when capacity is exceeded,
 * while tracking hit/miss telemetry for real-time HUD diagnostics.
 */
export class LruCache<K, V> {
  private readonly store = new Map<K, V>();
  private readonly maxCapacity: number;
  private hitCount = 0;
  private missCount = 0;

  /**
   * @param capacity Maximum number of entries retained in the cache before LRU eviction.
   */
  constructor(capacity: number) {
    if (capacity <= 0 || !Number.isFinite(capacity)) {
      throw new RangeError(`Invalid LruCache capacity: ${capacity}`);
    }
    this.maxCapacity = Math.floor(capacity);
  }

  /** Total cache hits since initialization or last reset. */
  public get hits(): number {
    return this.hitCount;
  }

  /** Total cache misses since initialization or last reset. */
  public get misses(): number {
    return this.missCount;
  }

  /** Current number of entries in the cache. */
  public get size(): number {
    return this.store.size;
  }

  /** Configured maximum capacity of the cache. */
  public get capacity(): number {
    return this.maxCapacity;
  }

  /** Hit rate percentage in the range [0, 100]. */
  public get hitRate(): number {
    const total = this.hitCount + this.missCount;
    return total === 0 ? 0 : (this.hitCount / total) * 100;
  }

  /**
   * Retrieves an entry by key and promotes it to most-recently-used position.
   * Increments hit/miss counters accordingly.
   */
  public get(key: K): V | undefined {
    if (!this.store.has(key)) {
      this.missCount++;
      return undefined;
    }

    const value = this.store.get(key)!;
    // Re-insert to promote key to the newest position in Map iteration order
    this.store.delete(key);
    this.store.set(key, value);
    this.hitCount++;
    return value;
  }

  /**
   * Checks whether a key exists without altering LRU order or telemetry counters.
   */
  public peek(key: K): V | undefined {
    return this.store.get(key);
  }

  /**
   * Inserts or updates an entry, evicting the oldest entry if capacity is exceeded.
   */
  public set(key: K, value: V): void {
    if (this.store.has(key)) {
      this.store.delete(key);
    } else if (this.store.size >= this.maxCapacity) {
      const oldestKey = this.store.keys().next().value;
      if (oldestKey !== undefined) {
        this.store.delete(oldestKey);
      }
    }
    this.store.set(key, value);
  }

  /**
   * Evicts all entries from the cache.
   * @param resetTelemetry Whether to also reset hit/miss counters.
   */
  public clear(resetTelemetry = false): void {
    this.store.clear();
    if (resetTelemetry) {
      this.hitCount = 0;
      this.missCount = 0;
    }
  }

  /**
   * Returns an immutable telemetry snapshot for the diagnostic HUD.
   */
  public getStats(): CacheStats {
    return {
      hits: this.hitCount,
      misses: this.missCount,
      size: this.store.size,
      capacity: this.maxCapacity,
      hitRate: this.hitRate
    };
  }
}
