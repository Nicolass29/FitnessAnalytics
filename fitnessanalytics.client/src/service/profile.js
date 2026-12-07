import { api } from './Api';

export async function getProfile(signal) {
    const { data } = await api.get('/api/users/me', { signal });
    return data;
}

export async function updateProfile(profile) {
    const { data } = await api.put('/api/users/me', profile);
    return data;
}
