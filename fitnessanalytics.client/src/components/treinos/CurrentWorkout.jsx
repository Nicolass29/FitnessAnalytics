import { useEffect, useState } from 'react';
import { CalendarDays, CheckCircle2, Circle, Dumbbell, Send } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { createWorkoutSession, getWorkoutSchedule, getWorkouts } from '../../service/workouts';

import ExerciseLog from './ExerciseLog';
import { initialLogs, readActivity } from './workoutLog';

const numberFormat = new Intl.NumberFormat('pt-BR');
const dateFormat = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', timeZone: 'UTC' });
const buttonClass = 'inline-flex items-center gap-2 rounded-lg bg-slate-800 px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-700 hover:text-white disabled:opacity-40';
const primaryClass = 'inline-flex items-center gap-2 rounded-lg bg-accent-fill px-4 py-2.5 text-sm font-medium text-on-accent hover:bg-accent-hover disabled:cursor-not-allowed disabled:bg-slate-800 disabled:text-slate-500';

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
                        <h2 className="text-xl font-semibold">{workout?.name || 'Treino do dia'}</h2>
                        {workout?.focus && <p className="text-sm text-slate-400">{workout.focus}</p>}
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

            {feedback && (
                <p role={feedback.error ? 'alert' : 'status'} className={`my-4 text-sm ${feedback.error ? 'text-red-400' : 'text-success'}`}>
                    {feedback.text}
                </p>
            )}

            {schedule?.workouts.length > 0 && <WorkoutSequence schedule={schedule} activeId={activeWorkoutId} onSelect={setSelectedWorkoutId} />}

            {workout && (
                <fieldset disabled={saving || loading} className="mt-5 min-w-0">
                    <div className="space-y-4">
                        {workout.exercises.map((exercise, index) => (
                            <ExerciseLog
                                key={`${draftKey}/${exercise.id}`}
                                initiallyOpen={index === 0}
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
                    <dl className="my-5 grid grid-cols-2 gap-3 sm:grid-cols-3">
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
