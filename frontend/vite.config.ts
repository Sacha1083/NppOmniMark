import { defineConfig, type Plugin } from 'vite';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

/**
 * Custom Vite plugin that ensures 100% offline-first KaTeX typography:
 * 1. Strips legacy .woff and .ttf font sources from katex.min.css before Vite's CSS
 *    pipeline runs, leaving only modern .woff2 fonts (supported natively by WebView2).
 * 2. Copies all .woff2 files from node_modules/katex/dist/fonts/ into <outDir>/fonts/.
 */
function katexOfflineFontsPlugin(outDirPaths: string[]): Plugin {
  return {
    name: 'npp-omnimark-katex-offline-fonts',
    enforce: 'pre',
    transform(code, id) {
      if (id.includes('katex') && id.endsWith('.css')) {
        const woff2OnlyCss = code.replace(
          /url\(["']?fonts\/([^)"']+\.woff2)["']?\)\s*format\(["']woff2["']\)\s*,\s*url\(["']?fonts\/[^)"']+\.woff["']?\)\s*format\(["']woff["']\)\s*,\s*url\(["']?fonts\/[^)"']+\.ttf["']?\)\s*format\(["']truetype["']\)/g,
          'url(fonts/$1) format("woff2")'
        );
        return {
          code: woff2OnlyCss,
          map: null
        };
      }
      return null;
    },
    closeBundle() {
      const katexFontsDir = path.resolve(__dirname, 'node_modules/katex/dist/fonts');
      if (!fs.existsSync(katexFontsDir)) {
        return;
      }

      const woff2Files = fs
        .readdirSync(katexFontsDir)
        .filter((file) => file.endsWith('.woff2'));

      for (const targetOutDir of outDirPaths) {
        const destFontsDir = path.resolve(targetOutDir, 'fonts');
        fs.mkdirSync(destFontsDir, { recursive: true });

        for (const fontFile of woff2Files) {
          fs.copyFileSync(
            path.join(katexFontsDir, fontFile),
            path.join(destFontsDir, fontFile)
          );
        }
      }
    }
  };
}

const primaryAssetsDir = path.resolve(__dirname, '../NppOmniMark/assets');

export default defineConfig({
  base: './',
  plugins: [katexOfflineFontsPlugin([primaryAssetsDir])],
  build: {
    outDir: primaryAssetsDir,
    emptyOutDir: true,
    sourcemap: false,
    target: 'es2022',
    chunkSizeWarningLimit: 3500,
    assetsDir: 'bundles',
    rollupOptions: {
      output: {
        entryFileNames: 'bundles/[name].js',
        chunkFileNames: 'bundles/[name]-[hash].js',
        assetFileNames: (assetInfo) => {
          if (assetInfo.name && assetInfo.name.endsWith('.woff2')) {
            return 'fonts/[name][extname]';
          }
          return 'bundles/[name][extname]';
        }
      }
    }
  }
});
