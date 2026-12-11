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
        <div className="section-panel">
            <div className="mb-4 flex items-center gap-3">
                <div className="metric-icon">
                    <ClipboardPenLine size={22} aria-hidden="true" />
                </div>
                <div>
                    <h2 className="font-semibold">Cadastro manual</h2>
                    <p className="text-sm text-slate-400">Registre uma avaliação feita em casa ou em consulta.</p>
                </div>
            </div>
            <button type="button" onClick={onNew} className="button-primary">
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
            className="section-panel fixed inset-0 m-auto max-h-[90vh] w-[calc(100%-2rem)] max-w-2xl overflow-y-auto text-white shadow-xl backdrop:bg-black/65"
        >
            <div className="mb-6 flex items-center justify-between gap-3">
                <h2 id="evaluation-title" className="text-2xl font-bold tracking-tight">{title}</h2>
                <button type="button" onClick={onClose} disabled={saving} className="grid size-11 shrink-0 place-items-center rounded-xl text-slate-400 hover:bg-slate-950 hover:text-white" aria-label="Fechar formulário">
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
                                    className="field-control mt-2"
                                />
                            </label>
                        ))}
                    </fieldset>
                    <div className="mt-6 flex flex-wrap justify-end gap-3">
                        <button type="button" onClick={onClose} disabled={saving} className="button-secondary">
                            Cancelar
                        </button>
                        <button type="submit" disabled={saving} className="button-primary">
                            {saving ? 'Salvando…' : 'Salvar avaliação'}
                        </button>
                    </div>
                </form>
            )}
        </dialog>
    );
}
