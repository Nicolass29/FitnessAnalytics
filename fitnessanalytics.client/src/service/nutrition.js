import { api, downloadFile } from './Api';

async function getOptional(path, signal, params) {
    const response = await api.get(path, {
        signal,
        params,
        validateStatus: (status) => status === 200 || status === 404,
    });
    return response.status === 404 ? null : response.data;
}

export function getCurrentDiet(signal) {
    return getOptional('/api/diet/current', signal);
}

export function getMealAdherence(days = 7, signal) {
    return getOptional('/api/meal-logs/adherence', signal, { days });
}

export async function completeMeal(mealId) {
    const response = await api.post(`/api/meals/${mealId}/complete`);
    return response.data;
}

export async function undoMealCompletion(mealId) {
    await api.delete(`/api/meals/${mealId}/complete`);
}

export async function downloadDietTemplate() {
    const response = await api.get('/api/DietSpreadsheet/template', { responseType: 'blob' });
    downloadFile(response, 'ModeloDieta.xlsx');
}

export async function exportCurrentDiet() {
    const response = await api.get('/api/diets/current/export', { responseType: 'blob' });
    downloadFile(response, 'MinhaDieta.xlsx');
}

async function uploadDiet(path, file) {
    const form = new FormData();
    form.append('file', file);
    const response = await api.post(path, form);
    return response.data;
}

export function previewDietImport(file) {
    return uploadDiet('/api/DietSpreadsheet/import/preview', file);
}

export function importDiet(file) {
    return uploadDiet('/api/DietSpreadsheet', file);
}
