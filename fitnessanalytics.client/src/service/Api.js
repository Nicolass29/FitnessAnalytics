import axios from 'axios';

export const api = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL || '/',
    timeout: 30000,
    withCredentials: true,
});

export function getApiError(error, fallback = 'Não foi possível concluir a solicitação.') {
    const data = error?.response?.data;
    const validation = Object.values(data?.errors ?? {}).flat()
        .filter((message) => typeof message === 'string' && message.trim());
    if (validation.length) {
        return validation.join(' ');
    }

    if (typeof data === 'string' && data.trim() && !data.trimStart().startsWith('<')) {
        return data;
    }

    return data?.detail || data?.message || fallback;
}

export function downloadFile(response, fallbackFilename) {
    const disposition = response.headers['content-disposition'] ?? '';
    const encoded = disposition.match(/filename\*=UTF-8''([^;]+)/i)?.[1];
    const filename = disposition.match(/filename="?([^";]+)/i)?.[1];
    const url = URL.createObjectURL(response.data);
    const link = document.createElement('a');
    link.href = url;
    link.download = encoded ? decodeURIComponent(encoded) : (filename || fallbackFilename);
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}
