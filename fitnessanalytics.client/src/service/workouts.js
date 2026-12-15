import { api, downloadFile } from './Api';

export async function getWorkouts(signal) {
    const { data } = await api.get('/api/workouts/bringAll', { signal });
    return data;
}

export async function createWorkoutSession(session) {
    const { data } = await api.post('/api/workout-sessions', session);
    return data;
}

export async function getWorkoutSchedule(signal) {
    const { data } = await api.get('/api/workout-sessions/schedule', { signal });
    return data;
}

export async function getWorkoutAdherence(startDate, endDate, signal) {
    const { data } = await api.get('/api/workout-sessions/adherence', {
        params: { startDate, endDate },
        signal,
    });
    return data;
}

export async function downloadWorkoutTemplate() {
    const response = await api.get('/api/workouts/export/template', { responseType: 'blob' });
    downloadFile(response, 'Modelo_Importacao_Treinos.xlsx');
}

async function uploadWorkout(path, file) {
    const form = new FormData();
    form.append('file', file);
    const { data } = await api.post(path, form);
    return data;
}

export function previewWorkoutImport(file, linkId) {
    return uploadWorkout(linkId ? `/api/professional/${linkId}/workout/import/preview` : '/api/workouts/import/preview', file);
}

export function importWorkouts(file, linkId) {
    return uploadWorkout(linkId ? `/api/professional/${linkId}/workout/import` : '/api/workouts/import', file);
}
