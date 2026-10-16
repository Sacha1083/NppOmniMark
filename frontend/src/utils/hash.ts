/**
 * Fast, high-distribution 53-bit non-cryptographic string hash (cyrb53).
 * Used to compute deterministic content digests (`data-render-hash`) for KaTeX equations,
 * Mermaid diagrams, and syntax-highlighted code blocks so unchanged DOM subtrees can be
 * short-circuited in O(1) during incremental DOM reconciliation.
 *
 * @param str Input string to hash.
 * @param seed Optional 32-bit seed (defaults to 0).
 * @returns Compact base-36 string representation of the 53-bit hash.
 */
export function cyrb53(str: string, seed = 0): string {
  let h1 = 0xdeadbeef ^ seed;
  let h2 = 0x41c6ce57 ^ seed;

  for (let i = 0, ch = 0; i < str.length; i++) {
    ch = str.charCodeAt(i);
    h1 = Math.imul(h1 ^ ch, 2654435761);
    h2 = Math.imul(h2 ^ ch, 1597334677);
  }

  h1 = Math.imul(h1 ^ (h1 >>> 16), 2246822507);
  h1 ^= Math.imul(h2 ^ (h2 >>> 13), 3266489909);
  h2 = Math.imul(h2 ^ (h2 >>> 16), 2246822507);
  h2 ^= Math.imul(h1 ^ (h1 >>> 13), 3266489909);

  const hash53 = 4294967296 * (2097151 & h2) + (h1 >>> 0);
  return hash53.toString(36);
}
