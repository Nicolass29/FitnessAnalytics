import { api, downloadFile } from './Api';

const evaluations = '/api/evaluations';

export async function getEvaluations(signal, limit) {
    return (await api.get(evaluations, { signal, params: { limit } })).data;
}

export async function getEvaluation(id, signal) {
    return (await api.get(`${evaluations}/${id}`, { signal })).data;
}

export async function getEvaluationSummary(signal) {
    return (await api.get(`${evaluations}/summary`, { signal })).data;
}

export async function getEvaluationEvolution(months = 6, signal) {
    return (await api.get(`${evaluations}/evolution`, { params: { months }, signal })).data;
}

export async function getBodyAnalysis(signal) {
    return (await api.get('/api/body-analysis', { signal })).data;
}

export async function saveEvaluation(evaluation, id) {
    const response = id == null
        ? await api.post(evaluations, evaluation)
        : await api.put(`${evaluations}/${id}`, evaluation);
    return response.data;
}

export async function deleteEvaluation(id) {
    await api.delete(`${evaluations}/${id}`);
}

export async function downloadEvaluationTemplate() {
    const response = await api.get(`${evaluations}/import/template`, { responseType: 'blob' });
    downloadFile(response, 'Modelo_Avaliacoes.xlsx');
}

export async function uploadEvaluationSpreadsheet(file, preview, signal) {
    const data = new FormData();
    data.append('file', file);
    const route = preview ? '/import/preview' : '/import';
    return (await api.post(`${evaluations}${route}`, data, { signal })).data;
}
