import { api } from './Api';

export async function getProfile(signal) {
    const { data } = await api.get('/api/users/me', { signal });
    return data;
}

export async function updateProfile(profile) {
    const { data } = await api.put('/api/users/me', profile);
    return data;
}

export async function uploadProfilePhoto(file) {
    const image = await createImageBitmap(file);
    try {
        const scale = Math.min(1, 1024 / Math.max(image.width, image.height));
        const canvas = document.createElement('canvas');
        canvas.width = Math.max(1, Math.round(image.width * scale));
        canvas.height = Math.max(1, Math.round(image.height * scale));
        canvas.getContext('2d').drawImage(image, 0, 0, canvas.width, canvas.height);

        const type = /\.png$/i.test(file.name) ? 'image/png' : 'image/jpeg';
        const photo = await new Promise((resolve) => canvas.toBlob(resolve, type, 0.9));
        if (!photo) throw new Error('Não foi possível preparar a foto.');

        const form = new FormData();
        form.append('file', photo, file.name);
        const { data } = await api.put('/api/users/me/photo', form);
        return data;
    } finally {
        image.close();
    }
}
