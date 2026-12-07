import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';
import { env } from 'node:process';
import { fileURLToPath, URL } from 'node:url';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';
import { defineConfig, loadEnv } from 'vite';
import { viteSingleFile } from 'vite-plugin-singlefile';

function getHttpsOptions() {
    const folder = env.APPDATA ? join(env.APPDATA, 'ASP.NET', 'https') : join(homedir(), '.aspnet', 'https');
    const cert = join(folder, 'fitnessanalytics.client.pem');
    const key = join(folder, 'fitnessanalytics.client.key');
    if (!existsSync(cert) || !existsSync(key)) {
        mkdirSync(folder, { recursive: true });
        execFileSync('dotnet', ['dev-certs', 'https', '--export-path', cert, '--format', 'Pem', '--no-password'], { stdio: 'inherit' });
    }
    return { cert: readFileSync(cert), key: readFileSync(key) };
}

export default defineConfig(({ command, mode, isPreview }) => {
    const settings = loadEnv(mode, process.cwd());
    const useHttps = settings.VITE_DEV_HTTPS !== 'false';
    const defaultTarget = useHttps ? 'https://localhost:7112' : 'http://localhost:5032';
    const aspnetTarget = env.ASPNETCORE_HTTPS_PORT
        ? `https://localhost:${env.ASPNETCORE_HTTPS_PORT}`
        : env.ASPNETCORE_URLS?.split(';')[0];
    const proxy = {
        '/api': {
            target: settings.VITE_API_PROXY_TARGET || aspnetTarget || defaultTarget,
            secure: false,
            changeOrigin: true,
        },
    };

    return {
        plugins: [react(), tailwindcss(), viteSingleFile()],
        base: './',
        resolve: {
            alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
        },
        server: {
            proxy,
            port: Number(env.DEV_SERVER_PORT || 61869),
            strictPort: true,
            https: command === 'serve' && !isPreview && useHttps ? getHttpsOptions() : undefined,
        },
        preview: { proxy },
    };
});
