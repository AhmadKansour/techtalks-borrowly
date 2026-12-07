import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: './src/__tests__/setupTests.js',
  },
  server: {
    proxy: {
      '/api': {
        target: 'http://localhost:5195',
        changeOrigin: true,
      },
      '/hubs': {
        target: 'http://localhost:5195',
        changeOrigin: true,
        ws: true,
      },
    },
  },
})
