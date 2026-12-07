import { useEffect, useState } from 'react';
import { CalendarDays, TrendingUp } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { toLocalDate } from '../../service/dates';
import { getWorkoutAdherence } from '../../service/workouts';

const dateFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });
const weekdayFormat = new Intl.DateTimeFormat('pt-BR', { weekday: 'short' });
const percentageFormat = new Intl.NumberFormat('pt-BR', { style: 'percent', maximumFractionDigits: 1 });

function workoutLabel(name) {
    const labeledWorkout = name.trim().match(/^treino\s+([a-z]\d*)(?=\s*[-–—:]|$)/i);
    const code = labeledWorkout?.[1] ?? name.trim().match(/^[a-z]\d*$/i)?.[0];
    return code ? code.toUpperCase() : name;
}

function lastSevenDays() {
    const today = new Date();
    return Array.from({ length: 7 }, (_, index) => {
        const day = new Date(today);
        day.setDate(today.getDate() + index - 6);
        return {
            date: toLocalDate(day),
            label: dateFormat.format(day),
            weekday: weekdayFormat.format(day),
            isToday: index === 6,
        };
    });
}

export function WorkoutWeek({ days }) {
    return (
        <ul className="grid grid-cols-2 gap-2 sm:grid-cols-4 xl:grid-cols-7" aria-label="Treinos concluídos por dia">
            {days.map(({ date, label, weekday, isToday, record }) => (
                <li key={date} className="min-w-0 rounded-xl border border-slate-800 bg-slate-950/50 px-3 py-3">
                    <time dateTime={date} className="mb-2 block text-sm font-semibold">
                        {label} <span className="font-normal text-slate-400">{isToday ? 'Hoje' : weekday}</span>
                    </time>
                    {record?.completedWorkouts?.length > 0 ? (
                        <div className="flex flex-wrap gap-1.5">
                            {record.completedWorkouts.map((name) => (
                                <span key={name} title={name} className="max-w-full rounded-md bg-success-soft px-2 py-0.5 text-sm font-semibold break-words text-success">
                                    <span aria-hidden="true">{workoutLabel(name)}</span>
                                    <span className="sr-only">{name} concluído</span>
                                </span>
                            ))}
                        </div>
                    ) : (
                        <p className="text-sm text-slate-400">
                            {record?.isCompleted ? 'Concluído' : record ? 'Parcial' : 'Sem registro'}
                        </p>
                    )}
                </li>
            ))}
        </ul>
    );
}

export default function WorkoutAdherence({ revision }) {
    const [data, setData] = useState(null);
    const [loadError, setLoadError] = useState('');
    const [attempt, setAttempt] = useState(0);

    useEffect(() => {
        const controller = new AbortController();
        const days = lastSevenDays();

        getWorkoutAdherence(days[0].date, days.at(-1).date, controller.signal)
            .then((response) => {
                if (controller.signal.aborted) return;
                const recordedDays = new Map(response.days.map((day) => [day.date, day]));
                setData({
                    ...response,
                    days: days.map((day) => ({
                        ...day,
                        record: recordedDays.get(day.date),
                    })),
                });
                setLoadError('');
            })
            .catch((error) => {
                if (!controller.signal.aborted) {
                    setLoadError(getApiError(error, 'Não foi possível carregar a adesão ao treino.'));
                }
            });

        return () => controller.abort();
    }, [revision, attempt]);

    return (
        <section className="section-panel">
            <header className="mb-5 flex flex-wrap items-start justify-between gap-3">
                <div>
                    <h2 className="text-xl font-semibold">Histórico de treinos</h2>
                    <p className="mt-1 text-sm text-slate-400">Veja qual treino você concluiu em cada dia.</p>
                </div>
                <span className="inline-flex items-center gap-2 rounded-lg bg-accent-soft px-3 py-1.5 text-sm font-medium text-accent">
                    <CalendarDays size={16} aria-hidden="true" /> Últimos 7 dias
                </span>
            </header>

            {loadError && (
                <div role="alert" className="mb-4 flex flex-wrap items-center gap-3 text-sm text-red-400">
                    {loadError}
                    <button
                        type="button"
                        onClick={() => setAttempt((value) => value + 1)}
                        className="rounded-lg bg-slate-800 px-3 py-2 text-slate-300 hover:bg-slate-700"
                    >
                        Tentar novamente
                    </button>
                </div>
            )}
            {!data && !loadError && <p role="status" className="text-sm text-slate-400">Carregando adesão…</p>}

            {data && (
                <>
                    <div className="mb-5 flex flex-wrap items-center gap-x-4 gap-y-1 rounded-xl bg-accent-soft px-4 py-3">
                        <TrendingUp size={20} className="text-accent" aria-hidden="true" />
                        <p className="text-sm text-slate-400">
                            <strong className="mr-2 text-lg font-semibold text-accent">
                                {percentageFormat.format(data.adherencePercentage / 100)}
                            </strong>
                            de adesão
                        </p>
                        <p className="text-sm text-slate-400">{data.completedDays} de {data.totalDays} dias com treino concluído</p>
                    </div>

                    <WorkoutWeek days={data.days} />
                </>
            )}
        </section>
    );
}
