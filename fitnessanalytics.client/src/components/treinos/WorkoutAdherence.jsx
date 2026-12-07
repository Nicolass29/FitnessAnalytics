import { useEffect, useState } from 'react';
import { CalendarDays, CheckCircle2, Circle, Dumbbell, TrendingUp } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { toLocalDate } from '../../service/dates';
import { getWorkoutAdherence } from '../../service/workouts';

const dateFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });
const percentageFormat = new Intl.NumberFormat('pt-BR', { style: 'percent', maximumFractionDigits: 2 });

function lastSevenDays() {
    const today = new Date();
    return Array.from({ length: 7 }, (_, index) => {
        const day = new Date(today);
        day.setDate(today.getDate() + index - 6);
        return { date: toLocalDate(day), label: dateFormat.format(day) };
    });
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
                const completedDates = new Set(response.days.filter((day) => day.isCompleted).map((day) => day.date));
                setData({
                    ...response,
                    days: days.map((day) => ({
                        ...day,
                        completed: completedDates.has(day.date),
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
        <section className="rounded-xl border border-slate-800 bg-slate-900 p-5">
            <div className="mb-5 flex items-center justify-between gap-3">
                <div className="flex items-center gap-2">
                    <TrendingUp size={21} className="text-emerald-400" />
                    <h2 className="text-xl font-bold text-white">Adesão ao treino</h2>
                </div>
                <span className="inline-flex items-center gap-1.5 text-xs text-slate-400">
                    <CalendarDays size={15} /> Últimos 7 dias
                </span>
            </div>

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
                    <dl className="mb-5 grid gap-4 sm:grid-cols-3">
                        {[
                            ['Adesão semanal', percentageFormat.format(data.adherencePercentage / 100), TrendingUp],
                            ['Dias no período', data.totalDays, Dumbbell],
                            ['Dias com treino concluído', data.completedDays, CheckCircle2],
                        ].map(([label, value, Icon]) => (
                            <div key={label} className="rounded-xl border border-slate-800 bg-slate-800/40 p-4">
                                <dt className="flex items-center justify-between gap-2 text-sm text-slate-400">
                                    {label} <Icon size={18} className="text-emerald-400" />
                                </dt>
                                <dd className="mt-3 text-3xl font-bold text-white">{value}</dd>
                            </div>
                        ))}
                    </dl>

                    <div className="rounded-xl border border-slate-800 bg-slate-800/30 p-4">
                        <h3 className="mb-1 font-semibold text-white">Conclusão por dia</h3>
                        <p className="mb-4 text-xs text-slate-400">
                            O dia conta quando você finaliza uma sessão com todos os exercícios registrados. A quantidade de séries pode variar.
                        </p>
                        <ul className="grid grid-cols-4 gap-2 sm:grid-cols-7" aria-label="Treinos concluídos por dia">
                            {data.days.map(({ date, label, completed }) => {
                                const Icon = completed ? CheckCircle2 : Circle;
                                return (
                                    <li key={date} className={`grid justify-items-center gap-1 rounded-lg p-2 text-xs ${completed ? 'bg-emerald-500/10 text-emerald-400' : 'bg-slate-800 text-slate-400'}`}>
                                        <Icon size={17} aria-hidden="true" />
                                        <time dateTime={date}>{label}</time>
                                        <span className="sr-only">{completed ? 'Treino concluído' : 'Sem treino concluído'}</span>
                                    </li>
                                );
                            })}
                        </ul>
                    </div>
                </>
            )}
        </section>
    );
}
