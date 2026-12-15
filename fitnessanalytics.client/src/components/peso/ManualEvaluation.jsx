import { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { getEvaluation, saveEvaluation } from '../../service/body';
import { toLocalDate } from '../../service/dates';
import { circumferences } from './circumferences';

const fields = [
    { name: 'date', label: 'Data da avaliação', type: 'date', required: true },
    { name: 'weightKg', label: 'Peso (kg)', min: 20, max: 400, required: true },
    { name: 'ageYears', label: 'Idade na data da avaliação (anos)', min: 0, max: 130, step: 1 },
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

export default function EvaluationDialog({ id, today, date = toLocalDate(), onChooseAnotherDate, onClose, onSaved }) {
    const dialog = useRef(null);
    const [initial, setInitial] = useState(id == null ? { date } : null);
    const [error, setError] = useState('');
    const [saving, setSaving] = useState(false);
    const title = today ? 'Completar avaliação de hoje' : id == null ? 'Nova avaliação' : 'Editar avaliação';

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
                    className="field-control mt-2" />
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
                    <fieldset disabled={saving} className="space-y-5">
                        <div className="grid gap-4 sm:grid-cols-2">{fields.slice(0, 2).map(renderField)}</div>
                        {initial.isProfileWeightOnly && (
                            <p className="text-sm text-slate-400">O peso veio do seu perfil. Acrescente as medidas que você tiver.</p>
                        )}
                        <details open={Boolean(today && initial.isProfileWeightOnly)} onInvalidCapture={event => { event.currentTarget.open = true; }} className="rounded-lg border border-slate-700 p-3">
                            <summary className="cursor-pointer font-semibold">Circunferências</summary>
                            <div className="mt-3 grid gap-4 sm:grid-cols-2">{circumferenceFields.map(renderField)}</div>
                        </details>
                        <details onInvalidCapture={event => { event.currentTarget.open = true; }} className="rounded-lg border border-slate-700 p-3">
                            <summary className="cursor-pointer font-semibold">Composição corporal</summary>
                            <p className="mt-1 text-sm text-slate-400">Informe a idade na data da avaliação para estimar a taxa metabólica basal. Você pode salvar com os campos opcionais vazios.</p>
                            <div className="mt-3 grid gap-4 sm:grid-cols-2">
                                {fields.slice(2).map(renderField)}
                                <label className="block text-sm font-medium text-slate-300">Biotipo para a estimativa de TMB
                                    <select name="bodyType" defaultValue={initial.bodyType ?? ''} className="field-control mt-2">
                                        <option value="">Mesomorfo (padrão)</option>
                                        <option value="ectomorfo">Ectomorfo</option>
                                        <option value="mesomorfo">Mesomorfo</option>
                                        <option value="endomorfo">Endomorfo</option>
                                    </select>
                                </label>
                            </div>
                        </details>
                    </fieldset>
                    <div className="mt-6 flex flex-wrap justify-end gap-3">
                        {onChooseAnotherDate && (
                            <button type="button" disabled={saving} onClick={onChooseAnotherDate} className="button-secondary sm:mr-auto">
                                Registrar outra data
                            </button>
                        )}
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
