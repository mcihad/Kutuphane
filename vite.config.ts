import { defineConfig } from 'vite'
import tailwindcss from '@tailwindcss/vite'
import { resolve } from 'path'

export default defineConfig({
    plugins: [
        tailwindcss(),
    ],
    build: {
        outDir: 'wwwroot',
        emptyOutDir: false,
        rollupOptions: {
            input: {
                main: resolve(__dirname, 'frontend/src/main.ts')
            },
            output: {
                entryFileNames: 'js/app.js',
                chunkFileNames: 'js/[name].js',
                assetFileNames: (assetInfo) => {
                    if (assetInfo.name?.endsWith('.css')) {
                        return 'css/app.css';
                    }
                    return 'css/[name].[ext]';
                }
            }
        }
    }
})