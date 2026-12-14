/// <reference types="vitest" />
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig({
  plugins: [vue()],
  server: {
    // In development, forward /api to the ASP.NET Core API.
    proxy: { '/api': 'http://localhost:5080', '/health': 'http://localhost:5080' }
  },
  test: { environment: 'node' }
})
