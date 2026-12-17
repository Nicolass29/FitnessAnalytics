import { api, downloadFile } from './Api';

export async function getCurrentDiet(signal) {
    const { data } = await api.get('/api/diet/current', { signal });
    return data ?? null;
}

export async function getMealAdherence(signal) {
    const { data } = await api.get('/api/meal-logs/adherence', { signal, params: { currentWeek: true } });
    return data ?? null;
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
    if (response.headers['content-type']?.includes('application/json')) return false;
    downloadFile(response, 'MinhaDieta.xlsx');
    return true;
}

async function uploadDiet(path, file) {
    const form = new FormData();
    form.append('file', file);
    const response = await api.post(path, form);
    return response.data;
}

export function previewDietImport(file, linkId) {
    return uploadDiet(linkId ? `/api/professional/${linkId}/diet/import/preview` : '/api/DietSpreadsheet/import/preview', file);
}

export function importDiet(file, linkId) {
    return uploadDiet(linkId ? `/api/professional/${linkId}/diet/import` : '/api/DietSpreadsheet', file);
}
