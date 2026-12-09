import { useId, useState } from 'react';
import { CheckCircle2, ChevronDown, Plus, Timer, Trash2 } from 'lucide-react';
import { cardioFields, isCardio, readActivity, strengthFields } from './workoutLog';

const numberFormat = new Intl.NumberFormat('pt-BR');
const buttonClass = 'inline-flex items-center gap-2 rounded-lg bg-slate-800 px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-700 hover:text-white disabled:opacity-40';
const primaryClass = 'inline-flex items-center gap-2 rounded-lg bg-accent-fill px-4 py-2.5 text-sm font-medium text-on-accent hover:bg-accent-hover disabled:cursor-not-allowed disabled:bg-slate-800 disabled:text-slate-500';

export default function ExerciseLog({ exercise, rows, onEdit, onToggle, onUpdate, initiallyOpen = true }) {
    const [open, setOpen] = useState(initiallyOpen);
    const [error, setError] = useState(null);
    const panelId = useId();
    const cardio = isCardio(exercise);
    const completed = rows.filter((row) => row.done).length;
    const lastSet = exercise.lastSets?.at(-1);
    const fields = cardio ? cardioFields : strengthFields;
    const target = cardio
        ? [
            [exercise.targetDurationSeconds, 's'],
            [exercise.targetDistanceKm, ' km'],
            [exercise.targetSpeedKmh, ' km/h'],
            [exercise.targetInclinePercent, '%'],
        ].filter(([value]) => value != null)
            .map(([value, unit]) => `${numberFormat.format(value)}${unit}`).join(' · ')
        : `${exercise.targetSets} × ${exercise.targetReps} rep.`;

    function toggle(index) {
        try {
            if (!rows[index].done) readActivity(exercise, rows[index], index);
            setError(null);
            onToggle(index);
        } catch (validationError) {
            setError({ index, text: validationError.message });
        }
    }

    return (
        <div className="rounded-lg border border-slate-800">
            <h3>
                <button type="button" aria-expanded={open} aria-controls={panelId}
                    onClick={() => setOpen(!open)}
                    className="flex min-h-12 w-full items-center justify-between gap-2 px-4 py-3 text-left font-semibold">
                    {exercise.name}
                    <ChevronDown size={18} className={open ? 'rotate-180' : ''} aria-hidden="true" />
                </button>
            </h3>
            <dl className="flex flex-wrap gap-x-5 gap-y-2 px-4 pb-3 text-sm">
                <div><dt className="text-slate-400">{cardio ? 'Meta de cardio' : 'Planejado'}</dt><dd>{target || '1 atividade'}</dd></div>
                {!cardio && <div><dt className="text-slate-400">Última carga</dt><dd>{lastSet ? `${numberFormat.format(lastSet.weightKg)} kg` : 'Sem registro'}</dd></div>}
                <div><dt className="text-slate-400">{cardio ? 'Atividades concluídas' : 'Séries concluídas'}</dt><dd aria-live="polite">{completed} de {rows.length}</dd></div>
            </dl>
            <div id={panelId} hidden={!open} className="border-t border-slate-800">
                {exercise.restSeconds > 0 && (
                    <p className="flex items-center gap-1.5 px-4 pt-3 text-sm text-slate-400"><Timer size={14} /> Descanso de {exercise.restSeconds}s</p>
                )}
                {exercise.lastSets?.length > 0 && (
                    <p className="px-4 pt-2 text-sm text-slate-400">Sessão anterior · {exercise.lastSets.map((set) =>
                        `S${set.setNumber}: ${numberFormat.format(set.weightKg)} kg × ${set.reps}`).join(' / ')}</p>
                )}
                <ul className="divide-y divide-slate-800">
                    {rows.map((row, index) => (
                        <li key={index} className={`grid items-end gap-3 px-4 py-3 ${cardio ? 'xl:grid-cols-[1fr_auto]' : 'lg:grid-cols-[auto_1fr_auto]'}`}>
                            {!cardio && <p className="self-center text-sm font-semibold">Série {index + 1}</p>}
                            <div className={`grid grid-cols-2 gap-3 ${cardio ? 'sm:grid-cols-4' : 'max-w-md'}`}>
                                {fields.map((field) => (
                                    <label key={field.name} className="grid min-w-0 content-end gap-1 text-sm text-slate-400">
                                        <span>{field.label}{field.optional ? ' (opcional)' : ''}</span>
                                        <input
                                            type="text"
                                            inputMode={field.positiveInteger ? 'numeric' : 'decimal'}
                                            aria-label={cardio ? `${field.label} de ${exercise.name}` : `${field.label} da série ${index + 1} de ${exercise.name}`}
                                            value={row[field.name] ?? ''}
                                            disabled={row.done}
                                            onChange={(event) => {
                                                setError(null);
                                                onEdit(index, { [field.name]: event.target.value });
                                            }}
                                            className="w-full rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-2 text-base text-white disabled:text-slate-400"
                                        />
                                    </label>
                                ))}
                            </div>
                            <div className="flex items-center gap-2">
                                <button
                                    type="button"
                                    aria-label={`${row.done ? 'Desfazer' : cardio ? 'Registrar cardio' : 'Concluir'} ${cardio ? exercise.name : `série ${index + 1} de ${exercise.name}`}`}
                                    onClick={() => toggle(index)}
                                    className={`min-h-11 ${row.done ? buttonClass : primaryClass}`}
                                >
                                    <CheckCircle2 size={16} aria-hidden="true" /> {row.done ? 'Desfazer' : cardio ? 'Registrar cardio' : 'Concluir série'}
                                </button>
                                {!cardio && (
                                    <button
                                        type="button"
                                        disabled={rows.length <= 1}
                                        aria-label={`Remover série ${index + 1} de ${exercise.name}`}
                                        onClick={() => {
                                            setError(null);
                                            onUpdate((entries) => entries.filter((_, rowIndex) => rowIndex !== index));
                                        }}
                                        className="rounded-lg p-2.5 text-slate-500 hover:bg-slate-800 hover:text-red-400 disabled:opacity-30"
                                    >
                                        <Trash2 size={16} aria-hidden="true" />
                                    </button>
                                )}
                            </div>
                            {error?.index === index && <p role="alert" className="col-span-full text-sm text-red-400">{error.text}</p>}
                        </li>
                    ))}
                </ul>

                {!cardio && (
                    <div className="border-t border-slate-800 px-4 py-3">
                        <button type="button" onClick={() => onUpdate((entries) => [...entries, { done: false }])} className={buttonClass}>
                            <Plus size={13} /> Adicionar série
                        </button>
                    </div>
                )}
            </div>
        </div>
    );
}
