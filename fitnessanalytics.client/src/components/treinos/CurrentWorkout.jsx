import { useEffect, useState } from 'react';
import { CalendarDays, CheckCircle2, Circle, Dumbbell, Plus, Send, Timer, Trash2 } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { createWorkoutSession, getWorkoutSchedule, getWorkouts } from '../../service/workouts';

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
const dateFormat = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', timeZone: 'UTC' });
const buttonClass = 'inline-flex items-center gap-2 rounded-lg bg-slate-800 px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-700 hover:text-white disabled:opacity-40';
const primaryClass = 'inline-flex items-center gap-2 rounded-lg bg-accent-fill px-4 py-2.5 text-sm font-medium text-on-accent hover:bg-accent-hover disabled:cursor-not-allowed disabled:bg-slate-800 disabled:text-slate-500';

function isCardio(exercise) {
    return exercise.type?.toLowerCase() === 'cardio';
}

function initialLogs(exercises, savedSets) {
    return Object.fromEntries(exercises.map((exercise) => {
        const cardio = isCardio(exercise);
        const fields = cardio ? cardioFields : strengthFields;
        const rows = Array.from({ length: cardio ? 1 : Math.max(1, exercise.targetSets) }, () => ({ done: false }));
        for (const set of savedSets.filter((entry) => entry.exerciseId === exercise.exerciseId)) {
            if (cardio !== (set.setNumber == null)) continue;
            const row = { done: true };
            for (const { name } of fields) {
                if (set[name] != null) row[name] = String(set[name]);
            }
            const index = cardio ? 0 : set.setNumber - 1;
            rows[Math.min(index, rows.length)] = row;
        }
        return [exercise.id, rows];
    }));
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
                    <div className="mt-1 flex flex-wrap gap-x-4 text-sm text-slate-400">
                        {target && <span>Meta de {cardio ? 'cardio' : 'musculação'} · {target}</span>}
                        {exercise.restSeconds > 0 && (
                            <span className="inline-flex items-center gap-1.5"><Timer size={13} /> Descanso {exercise.restSeconds}s</span>
                        )}
                    </div>
                    {exercise.lastSets?.length > 0 && (
                        <p className="mt-2 text-sm text-slate-400">
                            Carga anterior deste exercício · {exercise.lastSets.map((set) =>
                                `${numberFormat.format(set.weightKg)} kg × ${set.reps}`).join(' / ')}
                        </p>
                    )}
                </div>
                {rows.some((row) => row.done) && (
                    <span className="inline-flex items-center gap-1.5 rounded-md bg-success-soft px-2.5 py-1 text-sm font-medium text-success">
                        <CheckCircle2 size={14} aria-hidden="true" /> Registrado
                    </span>
                )}
            </div>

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
                                        onChange={(event) => onEdit(index, { [field.name]: event.target.value })}
                                        className="w-full rounded-lg border border-slate-700 bg-slate-950 px-2.5 py-2 text-base text-white disabled:text-slate-400"
                                    />
                                </label>
                            ))}
                        </div>
                        <div className="flex items-center gap-2">
                            <button
                                type="button"
                                aria-label={`${row.done ? 'Desfazer registro' : 'Registrar'} ${cardio ? exercise.name : `série ${index + 1} de ${exercise.name}`}`}
                                onClick={() => onToggle(index)}
                                className={row.done ? buttonClass : primaryClass}
                            >
                                <CheckCircle2 size={14} aria-hidden="true" /> {row.done ? 'Desfazer' : 'Registrar'}
                            </button>
                            {!cardio && (
                                <button
                                    type="button"
                                    disabled={rows.length <= 1}
                                    aria-label={`Remover série ${index + 1} de ${exercise.name}`}
                                    onClick={() => onUpdate((entries) => entries.filter((_, rowIndex) => rowIndex !== index))}
                                    className="rounded-lg p-2.5 text-slate-500 hover:bg-slate-800 hover:text-red-400 disabled:opacity-30"
                                >
                                    <Trash2 size={16} aria-hidden="true" />
                                </button>
                            )}
                        </div>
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
    );
}

export default function CurrentWorkout({ revision, onSessionSaved }) {
    const [data, setData] = useState(null);
    const [draft, setDraft] = useState(null);
    const [attempt, setAttempt] = useState(0);
    const [loadError, setLoadError] = useState('');
    const [feedback, setFeedback] = useState(null);
    const [saving, setSaving] = useState(false);
    const [selectedWorkoutId, setSelectedWorkoutId] = useState(null);


    useEffect(() => {
        const controller = new AbortController();
        Promise.all([getWorkouts(controller.signal), getWorkoutSchedule(controller.signal)])
            .then(([workouts, schedule]) => {
                if (controller.signal.aborted) return;
                setData({ workouts, schedule, revision, attempt });
                setLoadError('');
            })
            .catch((error) => {
                if (!controller.signal.aborted) {
                    setLoadError(getApiError(error, 'Não foi possível carregar os treinos.'));
                }
            });
        return () => controller.abort();
    }, [revision, attempt]);

    const schedule = data?.schedule;
    const activeWorkoutId = selectedWorkoutId ?? schedule?.availableWorkoutId;
    const workout = data?.workouts.find((item) => item.id === activeWorkoutId);
    const draftKey = workout && `${schedule.date}/${workout.versionId}`;
    const serverLogs = workout && initialLogs(workout.exercises, schedule.savedSets);
    const logs = workout && (draft?.key === draftKey ? draft.logs : serverLogs);
    const loading = data?.revision !== revision || data?.attempt !== attempt;
    const rows = workout ? workout.exercises.flatMap((exercise) => logs[exercise.id]) : [];
    const completedRows = rows.filter((row) => row.done);
    const completedExercises = workout?.exercises.filter((exercise) =>
        logs[exercise.id].some((row) => row.done)).length ?? 0;
    const canComplete = completedExercises > 0 && completedExercises === workout.exercises.length;
    const volume = completedRows
        .filter((row) => row.weightKg != null)
        .reduce((sum, row) => sum + Number(row.weightKg.replace(',', '.')) * Number(row.reps), 0);

    function updateRows(exerciseId, update) {
        setDraft((current) => {
            const byExercise = current?.key === draftKey ? current.logs : serverLogs;
            return {
                key: draftKey,
                logs: {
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
        if (!workout || loading || saving || !completedRows.length) return;
        setSaving(true);
        setFeedback(null);
        try {
            const sets = workout.exercises.flatMap((exercise) =>
                logs[exercise.id].flatMap((row, index) =>
                    row.done ? [readActivity(exercise, row, index)] : []));
            const result = await createWorkoutSession({
                workoutId: workout.id,
                workoutVersionId: workout.versionId,
                date: schedule.date,
                sets,
            });

            setDraft(null);
            if (!result.finishedAt) {
                setFeedback({ text: 'Registro parcial salvo. Você pode continuar este treino hoje.' });
            }
            onSessionSaved();
        } catch (error) {
            setFeedback({ error: true, text: getApiError(error, 'Não foi possível salvar o treino.') });
            if (error.response?.status === 409) onSessionSaved();
        } finally {
            setSaving(false);
        }
    }

    return (
        <section className="section-panel">
            <header className="mb-5 flex flex-wrap items-start justify-between gap-4">
                <div className="flex items-center gap-3">
                    <div className="rounded-xl bg-accent-soft p-2.5 text-accent"><Dumbbell size={22} aria-hidden="true" /></div>
                    <div>
                        <h2 className="text-xl font-semibold">Treino do dia</h2>
                        {workout && <p className="text-sm text-slate-400">{workout.name}{workout.focus && ` · ${workout.focus}`}</p>}
                    </div>
                </div>
                {schedule && (
                    <time dateTime={schedule.date} className="inline-flex items-center gap-2 rounded-lg bg-slate-950 px-3 py-2 text-sm text-slate-400">
                        <CalendarDays size={16} aria-hidden="true" /> {dateFormat.format(new Date(schedule.date))}
                    </time>
                )}
            </header>
            {loadError && (
                <div className="mb-3 flex flex-wrap items-center gap-3 text-sm text-red-400" role="alert">
                    {loadError}
                    <button type="button" onClick={() => setAttempt((value) => value + 1)} className={buttonClass}>Tentar novamente</button>
                </div>
            )}
            {!schedule && !loadError && <p role="status" className="text-sm text-slate-400">Buscando seu treino do dia…</p>}
            {schedule?.workouts.length === 0 && !schedule.recordedWorkoutName && (
                <p className="text-sm text-slate-400">Importe uma planilha de treino para começar.</p>
            )}
            {schedule?.isDayCompleted && (
                <div role="status" className="mb-5 flex items-start gap-3 rounded-xl bg-success-soft p-4 text-success">
                    <CheckCircle2 size={20} className="mt-0.5 shrink-0" aria-hidden="true" />
                    <div>
                        <p className="font-semibold">{schedule.recordedWorkoutName} concluído hoje</p>
                        <p className="text-sm">O próximo treino fica disponível amanhã.</p>
                    </div>
                </div>
            )}
            {schedule && !schedule.isDayCompleted && !workout && schedule.workouts.length > 0 && (
                <p className="mb-5 text-sm text-slate-400">Nenhum treino está disponível para registro hoje.</p>
            )}
            {schedule?.workouts.length > 0 && (
                <WorkoutSequence schedule={schedule} activeId={activeWorkoutId} onSelect={setSelectedWorkoutId} />
            )}

            {feedback && (
                <p role={feedback.error ? 'alert' : 'status'} className={`my-4 text-sm ${feedback.error ? 'text-red-400' : 'text-success'}`}>
                    {feedback.text}
                </p>
            )}

            {workout && (
                <fieldset disabled={saving || loading} className="mt-5 min-w-0">
                    <dl className="mb-5 grid grid-cols-2 gap-3 sm:grid-cols-3">
                        {[
                            ['Exercícios concluídos', `${completedExercises} de ${workout.exercises.length}`],
                            ['Séries e cardios registrados', `${completedRows.length} de ${rows.length}`],
                            ['Volume total', `${numberFormat.format(volume)} kg`],
                        ].map(([label, value]) => (
                            <div key={label} className="rounded-lg bg-slate-800/70 p-3">
                                <dt className="text-sm text-slate-400">{label}</dt>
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

                    <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-slate-800 pt-4">
                        <p className="text-sm text-slate-400">Registre pelo menos uma atividade de cada exercício para concluir o treino.</p>
                        <button type="button" onClick={finishWorkout} disabled={saving || !completedRows.length} className={primaryClass}>
                            <Send size={14} /> {saving ? 'Salvando…' : canComplete ? 'Finalizar treino' : 'Salvar treino parcial'}
                        </button>
                    </div>
                </fieldset>
            )}
        </section>
    );
}

function WorkoutSequence({ schedule, activeId, onSelect }) {
    const completed = schedule.workouts.filter((workout) => workout.isCompleted).length;
    return (
        <section className="rounded-xl border border-slate-800 bg-slate-950/55 p-4" aria-label="Sequência de treinos">
            <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
                <h3 className="font-semibold">Sua sequência</h3>
                <p className="text-sm text-slate-400">{completed} de {schedule.workouts.length} concluídos no ciclo</p>
            </div>
            <ol className="flex flex-wrap gap-2">
                {schedule.workouts.map(({ id, name, isCompleted }) => {
                    const selected = id === activeId;
                    const suggested = id === schedule.availableWorkoutId;
                    const Icon = isCompleted ? CheckCircle2 : Circle;
                    return (
                        <li key={id}>
                            <button
                                type="button"
                                aria-pressed={selected}
                                onClick={() => onSelect(id)}
                                className={`flex items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-sm ${selected
                                    ? 'bg-accent-soft font-semibold text-accent'
                                    : isCompleted ? 'bg-success-soft text-success' : 'text-slate-400 hover:bg-slate-800'}`}
                            >
                                <Icon size={15} aria-hidden="true" />
                                {name}
                                {suggested && <span className="text-xs">Sugerido</span>}
                            </button>
                        </li>
                    );
                })}
            </ol>
        </section>
    );
}
