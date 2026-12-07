import { useEffect, useState } from 'react';
import { CheckCircle2, Dumbbell, Plus, Send, Timer, Trash2 } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { toLocalDate } from '../../service/dates';
import { createWorkoutSession, getWorkouts } from '../../service/workouts';

const strengthFields = [
    { name: 'weightKg', label: 'Carga (kg)', limit: 9999.99 },
    { name: 'reps', label: 'Repetições', positiveInteger: true },
];

const cardioFields = [
    { name: 'durationSeconds', label: 'Duração (s)', positiveInteger: true },
    { name: 'distanceKm', label: 'Distância (km)', optional: true },
    { name: 'averageSpeedKmh', label: 'Velocidade média (km/h)', optional: true },
    { name: 'inclinePercent', label: 'Inclinação (%)', optional: true },
];

const numberFormat = new Intl.NumberFormat('pt-BR');
const buttonClass = 'inline-flex items-center gap-2 rounded-lg bg-slate-800 px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-700 hover:text-white disabled:opacity-40';
const primaryClass = 'inline-flex items-center gap-2 rounded-lg bg-emerald-500 px-4 py-2.5 text-sm font-medium text-on-accent hover:bg-emerald-400 disabled:cursor-not-allowed disabled:bg-slate-800 disabled:text-slate-500';

function isCardio(exercise) {
    return exercise.type?.toLowerCase() === 'cardio';
}

function initialLogs(exercises) {
    return Object.fromEntries(exercises.map((exercise) => [
        exercise.id,
        Array.from({ length: isCardio(exercise) ? 1 : Math.max(1, exercise.targetSets) }, () => ({ done: false })),
    ]));
}

function readActivity(exercise, row, index) {
    const cardio = isCardio(exercise);
    const data = { exerciseId: exercise.exerciseId };

    for (const field of cardio ? cardioFields : strengthFields) {
        const raw = row[field.name]?.trim() ?? '';
        if (!raw && field.optional) continue;

        const value = Number(raw.replace(',', '.'));
        const numberPattern = field.positiveInteger ? /^\d+$/ : /^(?:\d+(?:[.,]\d+)?|[.,]\d+)$/;
        const validRange = field.positiveInteger
            ? value > 0 && value <= 2147483647
            : Number.isFinite(value) && value <= (field.limit ?? Infinity);
        if (!numberPattern.test(raw) || !validRange) {
            throw new Error(`Informe um valor válido para ${field.label.toLowerCase()}.`);
        }
        if (field.name === 'weightKg' && (raw.split(/[,.]/)[1]?.length ?? 0) > 2) {
            throw new Error('Informe uma carga com até duas casas decimais.');
        }

        data[field.name] = value;
    }

    if (!cardio) data.setNumber = index + 1;
    return data;
}

function ExerciseLog({ exercise, rows, onEdit, onToggle, onUpdate }) {
    const cardio = isCardio(exercise);
    const fields = cardio ? cardioFields : strengthFields;
    const target = cardio
        ? [
            [exercise.targetDurationSeconds, 's'],
            [exercise.targetDistanceKm, ' km'],
            [exercise.targetSpeedKmh, ' km/h'],
            [exercise.targetInclinePercent, '%'],
        ].filter(([value]) => value != null)
            .map(([value, unit]) => `${numberFormat.format(value)}${unit}`).join(' · ')
        : `${exercise.targetSets} × ${exercise.targetReps}`;

    return (
        <div className="rounded-lg border border-slate-800">
            <div className="flex flex-wrap items-start justify-between gap-2 border-b border-slate-800 px-4 py-3">
                <div>
                    <h3 className="font-medium text-white">{exercise.name}</h3>
                    <div className="mt-1 flex flex-wrap gap-x-4 text-xs text-slate-400">
                        {target && <span>Meta de {cardio ? 'cardio' : 'musculação'} · {target}</span>}
                        {exercise.restSeconds > 0 && (
                            <span className="inline-flex items-center gap-1.5"><Timer size={13} /> Descanso {exercise.restSeconds}s</span>
                        )}
                    </div>
                    {exercise.lastSets?.length > 0 && (
                        <p className="mt-2 text-xs text-slate-400">
                            Última sessão · {exercise.lastSets.map((set) =>
                                `${numberFormat.format(set.weightKg)} kg × ${set.reps}`).join(' / ')}
                        </p>
                    )}
                </div>
                {rows.some((row) => row.done) && (
                    <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-500/10 px-2.5 py-1 text-xs font-medium text-emerald-400">
                        <CheckCircle2 size={13} /> Concluído
                    </span>
                )}
            </div>

            <div className="overflow-x-auto">
                <table className="w-full min-w-[420px] text-left">
                    <thead>
                        <tr className="border-b border-slate-800 text-xs text-slate-400">
                            {!cardio && <th scope="col" className="px-4 py-3 font-medium">Série</th>}
                            {fields.map((field) => (
                                <th key={field.name} scope="col" className="px-4 py-3 font-medium">
                                    {field.label} {field.optional && '(opcional)'}
                                </th>
                            ))}
                            <th scope="col" className="px-4 py-3 text-center font-medium">Registro</th>
                            {!cardio && <th scope="col"><span className="sr-only">Remover</span></th>}
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map((row, index) => (
                            <tr key={index} className="border-b border-slate-800/70 last:border-b-0">
                                {!cardio && <th scope="row" className="px-4 py-3 text-sm font-medium text-white">{index + 1}</th>}
                                {fields.map((field) => (
                                    <td key={field.name} className="px-4 py-3">
                                        <input
                                            type="text"
                                            inputMode={field.positiveInteger ? 'numeric' : 'decimal'}
                                            aria-label={cardio ? `${field.label} de ${exercise.name}` : `${field.label} da série ${index + 1} de ${exercise.name}`}
                                            value={row[field.name] ?? ''}
                                            disabled={row.done}
                                            onChange={(event) => onEdit(index, { [field.name]: event.target.value })}
                                            className="w-24 rounded-lg border border-slate-700 bg-slate-800 px-2.5 py-2 text-sm text-white focus:border-emerald-500 focus:outline-none disabled:text-slate-400"
                                        />
                                    </td>
                                ))}
                                <td className="px-4 py-3 text-center">
                                    <button
                                        type="button"
                                        aria-label={`${row.done ? 'Desfazer registro' : 'Registrar'} ${cardio ? exercise.name : `série ${index + 1} de ${exercise.name}`}`}
                                        onClick={() => onToggle(index)}
                                        className={row.done ? buttonClass : primaryClass}
                                    >
                                        <CheckCircle2 size={13} /> {row.done ? 'Desfazer' : 'Registrar'}
                                    </button>
                                </td>
                                {!cardio && (
                                    <td className="px-4 py-3">
                                        <button
                                            type="button"
                                            disabled={rows.length <= 1}
                                            aria-label={`Remover série ${index + 1} de ${exercise.name}`}
                                            onClick={() => onUpdate((entries) => entries.filter((_, rowIndex) => rowIndex !== index))}
                                            className="rounded-lg p-2 text-slate-500 hover:bg-slate-800 hover:text-red-400 disabled:opacity-30"
                                        >
                                            <Trash2 size={15} />
                                        </button>
                                    </td>
                                )}
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>

            {!cardio && (
                <div className="border-t border-slate-800 px-4 py-3">
                    <button type="button" onClick={() => onUpdate((entries) => [...entries, { done: false }])} className={buttonClass}>
                        <Plus size={13} /> Adicionar série
                    </button>
                </div>
            )}
        </div>
    );
}

export default function CurrentWorkout({ revision, onSessionSaved }) {
    const [workouts, setWorkouts] = useState(null);
    const [activeId, setActiveId] = useState(null);
    const [drafts, setDrafts] = useState({});
    const [attempt, setAttempt] = useState(0);
    const [loadError, setLoadError] = useState('');
    const [feedback, setFeedback] = useState(null);
    const [saving, setSaving] = useState(false);

    useEffect(() => {
        const controller = new AbortController();
        getWorkouts(controller.signal)
            .then((items) => {
                if (controller.signal.aborted) return;
                setWorkouts(items);
                setLoadError('');
                setDrafts((current) => Object.fromEntries(items
                    .filter((item) => current[item.versionId])
                    .map((item) => [item.versionId, current[item.versionId]])));
            })
            .catch((error) => {
                if (!controller.signal.aborted) {
                    setLoadError(getApiError(error, 'Não foi possível carregar os treinos.'));
                }
            });
        return () => controller.abort();
    }, [revision, attempt]);

    const workout = workouts?.find((item) => item.id === activeId) ?? workouts?.[0];
    const logs = workout && (drafts[workout.versionId] ?? initialLogs(workout.exercises));
    const rows = workout ? workout.exercises.flatMap((exercise) => logs[exercise.id]) : [];
    const completedRows = rows.filter((row) => row.done);
    const completedExercises = workout?.exercises.filter((exercise) =>
        logs[exercise.id].some((row) => row.done)).length ?? 0;
    const canComplete = completedExercises > 0 && completedExercises === workout.exercises.length;
    const volume = completedRows
        .filter((row) => row.weightKg != null)
        .reduce((sum, row) => sum + Number(row.weightKg.replace(',', '.')) * Number(row.reps), 0);

    function updateRows(exerciseId, update) {
        setDrafts((current) => {
            const byExercise = current[workout.versionId] ?? initialLogs(workout.exercises);
            return {
                ...current,
                [workout.versionId]: {
                    ...byExercise,
                    [exerciseId]: update(byExercise[exerciseId]),
                },
            };
        });
        setFeedback(null);
    }

    function editRow(exerciseId, index, values) {
        updateRows(exerciseId, (entries) => entries.map((row, rowIndex) =>
            rowIndex === index ? { ...row, ...values } : row));
    }

    function toggleRow(exercise, index) {
        const row = logs[exercise.id][index];
        if (!row.done) {
            try {
                readActivity(exercise, row, index);
            } catch (error) {
                setFeedback({ error: true, text: error.message });
                return;
            }
        }
        editRow(exercise.id, index, { done: !row.done });
    }

    async function finishWorkout() {
        if (!workout || saving || !completedRows.length) return;
        setSaving(true);
        setFeedback(null);
        try {
            const sets = workout.exercises.flatMap((exercise) =>
                logs[exercise.id].flatMap((row, index) =>
                    row.done ? [readActivity(exercise, row, index)] : []));
            const now = new Date();
            const result = await createWorkoutSession({
                workoutId: workout.id,
                workoutVersionId: workout.versionId,
                date: toLocalDate(now),
                finishedAt: now.toISOString(),
                sets,
            });

            setDrafts((current) => {
                const remaining = { ...current };
                delete remaining[workout.versionId];
                return remaining;
            });
            setFeedback({ text: canComplete
                ? `Treino concluído com ${result.totalSets} atividades registradas.`
                : `Treino parcial salvo com ${result.totalSets} atividades registradas.` });
            onSessionSaved();
        } catch (error) {
            setFeedback({ error: true, text: getApiError(error, 'Não foi possível salvar o treino.') });
        } finally {
            setSaving(false);
        }
    }

    return (
        <section className="rounded-xl border border-slate-800 bg-slate-900 p-5">
            <div className="mb-5 flex items-center gap-2">
                <Dumbbell size={20} className="text-emerald-400" />
                <h2 className="text-xl font-bold text-white">Treino atual</h2>
            </div>
            {loadError && (
                <div className="mb-3 flex flex-wrap items-center gap-3 text-sm text-red-400" role="alert">
                    {loadError}
                    <button type="button" onClick={() => setAttempt((value) => value + 1)} className={buttonClass}>Tentar novamente</button>
                </div>
            )}
            {!workouts && !loadError && <p role="status" className="text-sm text-slate-400">Carregando treinos…</p>}
            {workouts?.length === 0 && <p className="text-sm text-slate-400">Importe uma planilha de treino para começar.</p>}

            {workout && (
                <fieldset disabled={saving} className="min-w-0">
                    <div className="mb-5 flex flex-wrap gap-2">
                        {workouts.map((item) => (
                            <button
                                type="button"
                                key={item.id}
                                aria-pressed={item.id === workout.id}
                                onClick={() => {
                                    setActiveId(item.id);
                                    setFeedback(null);
                                }}
                                className={item.id === workout.id ? primaryClass : buttonClass}
                            >
                                {item.name}
                            </button>
                        ))}
                    </div>

                    <dl className="mb-5 grid grid-cols-2 gap-3 sm:grid-cols-4">
                        {[
                            ['Foco', workout.focus ?? '—'],
                            ['Exercícios concluídos', `${completedExercises} de ${workout.exercises.length}`],
                            ['Atividades registradas', `${completedRows.length} de ${rows.length}`],
                            ['Volume total', `${numberFormat.format(volume)} kg`],
                        ].map(([label, value]) => (
                            <div key={label} className="rounded-lg bg-slate-800/70 p-3">
                                <dt className="text-xs text-slate-400">{label}</dt>
                                <dd className="mt-1 font-medium text-white">{value}</dd>
                            </div>
                        ))}
                    </dl>

                    <div className="space-y-4">
                        {workout.exercises.map((exercise) => (
                            <ExerciseLog
                                key={exercise.id}
                                exercise={exercise}
                                rows={logs[exercise.id]}
                                onEdit={(index, values) => editRow(exercise.id, index, values)}
                                onToggle={(index) => toggleRow(exercise, index)}
                                onUpdate={(update) => updateRows(exercise.id, update)}
                            />
                        ))}
                    </div>

                    {feedback && (
                        <p role={feedback.error ? 'alert' : 'status'} className={`mt-4 text-sm ${feedback.error ? 'text-red-400' : 'text-emerald-400'}`}>
                            {feedback.text}
                        </p>
                    )}

                    <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-slate-800 pt-4">
                        <p className="text-xs text-slate-400">Registre pelo menos uma atividade de cada exercício para concluir o treino.</p>
                        <button type="button" onClick={finishWorkout} disabled={saving || !completedRows.length} className={primaryClass}>
                            <Send size={14} /> {saving ? 'Salvando…' : canComplete ? 'Finalizar treino' : 'Salvar treino parcial'}
                        </button>
                    </div>
                </fieldset>
            )}
        </section>
    );
}
