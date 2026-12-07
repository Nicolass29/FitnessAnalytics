import { useEffect, useRef, useState } from 'react';
import { ClipboardPenLine, X } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { getEvaluation, saveEvaluation } from '../../service/body';
import { toLocalDate } from '../../service/dates';

const fields = [
    { name: 'date', label: 'Data da avaliação', type: 'date', required: true },
    { name: 'weightKg', label: 'Peso (kg)', min: 20, max: 400, required: true },
    { name: 'bodyFatPct', label: 'Gordura corporal (%)', min: 1, max: 75 },
    { name: 'muscleMassKg', label: 'Massa muscular (kg)', min: 5, max: 200 },
    { name: 'waistCm', label: 'Cintura (cm)', min: 20, max: 300 },
    { name: 'bmi', label: 'IMC', min: 5, max: 99 },
    { name: 'basalMetabolism', label: 'Metabolismo basal (kcal)', min: 500, max: 6000, step: 1 }
];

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
        for (const { name } of fields) {
            const value = values.get(name);
            payload[name] = name === 'date' || value === '' ? value || null : Number(value);
        }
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
                    <fieldset disabled={saving} className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                        {fields.map(({ name, label, type = 'number', min, max, step = 0.01, required }) => (
                            <label key={name} className="block text-sm font-medium text-slate-300">
                                {label}
                                <input
                                    name={name}
                                    type={type}
                                    defaultValue={initial[name] ?? ''}
                                    min={min}
                                    max={type === 'date' ? toLocalDate() : max}
                                    step={type === 'number' ? step : undefined}
                                    required={required}
                                    className="mt-2 w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2.5 text-sm text-white outline-none focus:border-accent"
                                />
                            </label>
                        ))}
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
