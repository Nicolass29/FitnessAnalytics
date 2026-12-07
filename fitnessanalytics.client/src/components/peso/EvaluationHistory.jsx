import { useState } from 'react';
import { CalendarDays, ChevronDown, ChevronUp, Pencil, Trash2 } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { deleteEvaluation } from '../../service/body';
import { formatEvaluationDate, formatMeasurement } from './format';

const fields = [
    { key: 'weightKg', label: 'Peso corporal', unit: 'kg' },
    { key: 'bodyFatPct', label: 'Gordura corporal', unit: '%' },
    { key: 'muscleMassKg', label: 'Massa muscular', unit: 'kg' },
    { key: 'waistCm', label: 'Cintura', unit: 'cm' },
    { key: 'bmi', label: 'IMC' },
    { key: 'basalMetabolism', label: 'Metabolismo basal', unit: 'kcal' }
];

export default function EvaluationHistory({ evaluations, onEdit, onDelete }) {
    const [expandedId, setExpandedId] = useState(evaluations[0]?.id ?? null);

    return (
        <section>
            <h2 className="mb-5 text-xl font-bold text-white">Histórico de avaliações</h2>
            {evaluations.length === 0 ? (
                <p className="rounded-xl border border-slate-800 bg-slate-900 p-5 text-sm text-slate-400">Nenhuma avaliação registrada.</p>
            ) : (
                <div className="space-y-3">
                    {evaluations.map(evaluation => (
                        <EvaluationEntry
                            key={evaluation.id}
                            evaluation={evaluation}
                            expanded={expandedId === evaluation.id}
                            onExpand={() => setExpandedId(expandedId === evaluation.id ? null : evaluation.id)}
                            onEdit={onEdit}
                            onDelete={onDelete}
                        />
                    ))}
                </div>
            )}
        </section>
    );
}

function EvaluationEntry({ evaluation, expanded, onExpand, onEdit, onDelete }) {
    const [confirming, setConfirming] = useState(false);
    const [deleting, setDeleting] = useState(false);
    const [deleted, setDeleted] = useState(false);
    const [error, setError] = useState('');
    const date = formatEvaluationDate(evaluation.date);

    async function handleDelete() {
        setDeleting(true);
        setError('');
        try {
            await deleteEvaluation(evaluation.id);
            setDeleted(true);
            onDelete('Avaliação excluída.');
        } catch (error) {
            setError(getApiError(error, 'Não foi possível excluir a avaliação.'));
        } finally {
            setDeleting(false);
        }
    }

    if (deleted) return null;

    return (
        <article className="overflow-hidden rounded-xl border border-slate-800 bg-slate-900">
            <button type="button" aria-expanded={expanded} onClick={onExpand} className="flex w-full items-center justify-between p-5 text-left hover:bg-slate-800/50">
                <div>
                    <div className="flex items-center gap-2">
                        <CalendarDays size={16} className="text-emerald-400" />
                        <span className="font-semibold text-white">{date}</span>
                    </div>
                    <p className="mt-2 text-sm text-slate-400">{formatMeasurement(evaluation.weightKg, 'kg')}</p>
                </div>
                {expanded ? <ChevronUp className="text-slate-400" /> : <ChevronDown className="text-slate-400" />}
            </button>
            {expanded && (
                <div className="space-y-4 border-t border-slate-800 p-5">
                    <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
                        {fields.map(({ key, label, unit }) => (
                            <div key={key} className="rounded-lg bg-slate-800/60 p-3">
                                <p className="text-xs text-slate-400">{label}</p>
                                <p className="mt-1 font-semibold text-white">{formatMeasurement(evaluation[key], unit)}</p>
                            </div>
                        ))}
                    </div>

                    {error && <p role="alert" className="text-sm text-rose-400">{error}</p>}
                    {confirming ? (
                        <div className="flex flex-wrap items-center gap-3">
                            <p className="text-sm text-slate-300">Excluir a avaliação de {date}?</p>
                            <button type="button" onClick={handleDelete} disabled={deleting} className="rounded-lg bg-rose-500/15 px-3 py-2 text-sm font-medium text-rose-300 hover:bg-rose-500/25 disabled:opacity-60">
                                {deleting ? 'Excluindo…' : 'Confirmar exclusão'}
                            </button>
                            <button type="button" disabled={deleting} onClick={() => setConfirming(false)} className="text-sm text-slate-300 hover:text-white">Cancelar</button>
                        </div>
                    ) : (
                        <div className="flex flex-wrap items-center gap-4">
                            <button type="button" onClick={() => onEdit(evaluation.id)} className="inline-flex items-center gap-2 text-sm font-medium text-sky-400 hover:text-sky-300">
                                <Pencil size={16} /> Editar avaliação
                            </button>
                            <button type="button" onClick={() => setConfirming(true)} className="inline-flex items-center gap-2 text-sm font-medium text-rose-400 hover:text-rose-300">
                                <Trash2 size={16} /> Excluir avaliação
                            </button>
                        </div>
                    )}
                </div>
            )}
        </article>
    );
}
