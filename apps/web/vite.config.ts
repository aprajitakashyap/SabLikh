import path from 'node:path'

import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  build: {
    chunkSizeWarningLimit: 700,
    rollupOptions: {
      output: {
        manualChunks(id) {
          if (
            id.includes('@uiw/react-codemirror') ||
            id.includes('@codemirror/') ||
            id.includes('react-markdown') ||
            id.includes('remark-gfm') ||
            id.includes('rehype-highlight') ||
            id.includes('highlight.js')
          ) {
            return 'editor'
          }

          if (
            id.includes('axios') ||
            id.includes('zustand') ||
            id.includes('@tanstack/react-query') ||
            id.includes('sonner')
          ) {
            return 'app'
          }

          if (id.includes('react-router-dom')) {
            return 'router'
          }
        },
      },
    },
  },
  resolve: {
    alias: {
      '@': path.resolve(__dirname, './src'),
    },
  },
})
