import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// L2 (D141): the web client, built into dist/ and served by the Host from its own origin (Technical Architecture §18).
export default defineConfig({
  plugins: [react()],
  base: '/',
  // The two catalogs are most of the bundle (generated from the .resx files); it is served locally, so one file is fine.
  build: { outDir: 'dist', sourcemap: false, target: 'es2022', assetsInlineLimit: 0, chunkSizeWarningLimit: 900 },
});
