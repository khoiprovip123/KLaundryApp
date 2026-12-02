import { defineConfig } from 'vite';
import path from 'path';

// https://vitejs.dev/config/
export default defineConfig({
	resolve: {
		alias: {
			'@': path.resolve(__dirname, './src'),
		},
	},
	server: {
		// Dev local: FE gọi /api cùng origin, vite proxy sang backend
		// (Khớp applicationUrl http://localhost:5207 trong launchSettings.json)
		proxy: {
			'/api': {
				target: 'http://localhost:5207',
				changeOrigin: true,
			},
		},
	},
});
