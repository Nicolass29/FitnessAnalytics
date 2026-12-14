import { useEffect, useRef, useState } from 'react';
import { ClipboardPenLine, X } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { getEvaluation, saveEvaluation } from '../../service/body';
import { toLocalDate } from '../../service/dates';
import { circumferences } from './circumferences';

const fields = [
    { name: 'date', label: 'Data da avaliação', type: 'date', required: true },
    { name: 'weightKg', label: 'Peso (kg)', min: 20, max: 400, required: true },
    { name: 'bodyFatPct', label: 'Gordura corporal (%)', min: 1, max: 75 },
    { name: 'leanMassKg', label: 'Massa magra (kg)', min: 0, max: 400 },
    { name: 'fatMassKg', label: 'Massa gorda (kg)', min: 0, max: 400 },
    { name: 'muscleMassKg', label: 'Massa muscular (kg)', min: 5, max: 200 },
    { name: 'bmi', label: 'IMC', min: 5, max: 99 },
    { name: 'basalMetabolism', label: 'Metabolismo basal (kcal)', min: 500, max: 6000, step: 1 }
];
const circumferenceFields = circumferences.map(({ key, label, min }) => ({
    name: key, label: `${label} (cm)`, min, max: 300,
}));

export default function ManualEvaluation({ onNew }) {
    return (
        <div className="rounded-2xl border border-slate-800 bg-slate-900 p-5">
            <div className="mb-4 flex items-center gap-3">
                <div className="rounded-lg bg-accent-soft p-2">
                    <ClipboardPenLine className="text-accent" size={22} />
                </div>
                <div>
                    <h2 className="font-semibold">Cadastro manual</h2>
                    <p className="text-sm text-slate-400">Registre uma avaliação feita em casa ou em consulta.</p>
                </div>
            </div>
            <button type="button" onClick={onNew} className="rounded-lg bg-accent-fill px-5 py-2.5 text-sm font-semibold text-on-accent hover:bg-accent-hover">
                Nova avaliação
            </button>
        </div>
    );
}

export function EvaluationDialog({ id, onClose, onSaved }) {
    const dialog = useRef(null);
    const [initial, setInitial] = useState(id == null ? { date: toLocalDate() } : null);
    const [error, setError] = useState('');
    const [saving, setSaving] = useState(false);
    const title = id == null ? 'Nova avaliação' : 'Editar avaliação';

    useEffect(() => {
        const element = dialog.current;
        element.showModal();
        return () => element.close();
    }, []);

    useEffect(() => {
        if (id == null) return;
        const controller = new AbortController();
        getEvaluation(id, controller.signal)
            .then(evaluation => {
                if (!controller.signal.aborted) setInitial(evaluation);
            })
            .catch(error => {
                if (!controller.signal.aborted) setError(getApiError(error, 'Não foi possível carregar a avaliação.'));
            });
        return () => controller.abort();
    }, [id]);

    async function handleSubmit(event) {
        event.preventDefault();
        const values = new FormData(event.currentTarget);
        const payload = {};
        for (const { name } of [...fields, ...circumferenceFields]) {
            const value = values.get(name);
            payload[name] = name === 'date' || value === '' ? value || null : Number(value);
        }
        payload.bodyType = values.get('bodyType') || null;
        setSaving(true);
        setError('');
        try {
            await saveEvaluation(payload, id);
            onSaved(id == null ? 'Avaliação registrada.' : 'Avaliação atualizada.');
        } catch (error) {
            setError(getApiError(error, 'Não foi possível salvar a avaliação.'));
        } finally {
            setSaving(false);
        }
    }

    function renderField({ name, label, type = 'number', min, max, step = 0.01, required }) {
        const isEstimated = initial.estimatedFields?.includes(name);
        return (
            <label key={name} className="block text-sm font-medium text-slate-300">
                {label}
                <input name={name} type={type}
                    defaultValue={isEstimated ? '' : initial[name] ?? ''}
                    placeholder={isEstimated ? `Estimativa atual: ${initial[name]}` : undefined}
                    min={min} max={type === 'date' ? toLocalDate() : max}
                    step={type === 'number' ? step : undefined} required={required}
                    className="mt-2 w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2.5 text-sm text-white outline-none focus:border-accent" />
            </label>
        );
    }

    return (
        <dialog
            ref={dialog}
            aria-labelledby="evaluation-title"
            onCancel={event => {
                event.preventDefault();
                if (!saving) onClose();
            }}
            className="fixed inset-0 m-auto max-h-[90vh] w-[calc(100%-2rem)] max-w-2xl overflow-y-auto rounded-2xl border border-slate-700 bg-slate-900 p-6 text-white shadow-xl backdrop:bg-black/70"
        >
            <div className="mb-6 flex items-center justify-between gap-3">
                <h2 id="evaluation-title" className="text-xl font-bold">{title}</h2>
                <button type="button" onClick={onClose} disabled={saving} className="rounded-lg p-2 text-slate-400 hover:bg-slate-800 hover:text-white" aria-label="Fechar formulário">
                    <X size={20} />
                </button>
            </div>

            {!initial && !error && <p role="status" className="text-sm text-slate-400">Carregando avaliação…</p>}
            {error && <p role="alert" className="mb-4 rounded-lg bg-rose-500/10 p-3 text-sm text-rose-300">{error}</p>}
            {initial && (
                <form onSubmit={handleSubmit}>
                    <fieldset disabled={saving} className="space-y-5">
                        <div className="grid gap-4 sm:grid-cols-2">{fields.slice(0, 2).map(renderField)}</div>
                        <details open className="rounded-lg border border-slate-700 p-3">
                            <summary className="cursor-pointer font-semibold">Circunferências</summary>
                            <div className="mt-3 grid gap-4 sm:grid-cols-2">{circumferenceFields.map(renderField)}</div>
                        </details>
                        <div>
                            <h3 className="font-semibold">Composição corporal</h3>
                            <p className="mt-1 text-sm text-slate-400">Deixe os campos vazios para calcular estimativas quando houver dados suficientes.</p>
                            <div className="mt-3 grid gap-4 sm:grid-cols-2">
                                {fields.slice(2).map(renderField)}
                                <label className="block text-sm font-medium text-slate-300">Biotipo para a estimativa de TMB
                                    <select name="bodyType" defaultValue={initial.bodyType ?? ''} className="mt-2 w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2.5">
                                        <option value="">Mesomorfo (padrão)</option>
                                        <option value="ectomorfo">Ectomorfo</option>
                                        <option value="mesomorfo">Mesomorfo</option>
                                        <option value="endomorfo">Endomorfo</option>
                                    </select>
                                </label>
                            </div>
                        </div>
                    </fieldset>
                    <div className="mt-6 flex justify-end gap-3">
                        <button type="button" onClick={onClose} disabled={saving} className="rounded-lg border border-slate-700 px-4 py-2.5 text-sm text-slate-300 hover:bg-slate-800">
                            Cancelar
                        </button>
                        <button type="submit" disabled={saving} className="rounded-lg bg-accent-fill px-5 py-2.5 text-sm font-semibold text-on-accent hover:bg-accent-hover disabled:opacity-60">
                            {saving ? 'Salvando…' : 'Salvar avaliação'}
                        </button>
                    </div>
                </form>
            )}
        </dialog>
    );
}
