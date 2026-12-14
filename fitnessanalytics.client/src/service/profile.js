import { api } from './Api';

export async function getProfile(signal) {
    const { data } = await api.get('/api/users/me', { signal });
    return data;
}

export async function updateProfile(profile) {
    const { data } = await api.put('/api/users/me', profile);
    return data;
}

export async function uploadProfilePhoto(photo) {
    const form = new FormData();
    form.append('file', photo, photo.type === 'image/png' ? 'perfil.png' : 'perfil.jpg');
    const { data } = await api.put('/api/users/me/photo', form);
    return data;
}
