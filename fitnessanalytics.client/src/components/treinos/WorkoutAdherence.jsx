import { useEffect, useState } from 'react';
import { CalendarDays, CheckCircle2, Dumbbell, TrendingUp } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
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
                const recordedDays = new Map(response.days.map((day) => [day.date, day]));
                setData({
                    ...response,
                    days: days.map((day) => ({
                        ...day,
                        plannedSets: recordedDays.get(day.date)?.plannedSets ?? 0,
                        completedSets: recordedDays.get(day.date)?.completedSets ?? 0,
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
                            ['Atividades planejadas', data.totalPlannedSets, Dumbbell],
                            ['Atividades concluídas', data.totalCompletedSets, CheckCircle2],
                        ].map(([label, value, Icon]) => (
                            <div key={label} className="rounded-xl border border-slate-800 bg-slate-800/40 p-4">
                                <dt className="flex items-center justify-between gap-2 text-sm text-slate-400">
                                    {label} <Icon size={18} className="text-emerald-400" />
                                </dt>
                                <dd className="mt-3 text-3xl font-bold text-white">{value}</dd>
                            </div>
                        ))}
                    </dl>

                    {data.totalCompletedSets > 0 || data.totalPlannedSets > 0 ? (
                        <div className="rounded-xl border border-slate-800 bg-slate-800/30 p-4">
                            <h3 className="mb-1 font-semibold text-white">Atividades por dia</h3>
                            <p className="mb-4 text-xs text-slate-400">Cada série de musculação ou registro de cardio conta como uma atividade.</p>
                            <div className="mb-3 flex flex-wrap gap-4 text-xs">
                                <span className="inline-flex items-center gap-2 text-slate-400">
                                    <span className="h-2.5 w-2.5 rounded-sm bg-slate-500" /> Planejadas
                                </span>
                                <span className="inline-flex items-center gap-2 text-slate-400">
                                    <span className="h-2.5 w-2.5 rounded-sm bg-emerald-500" /> Concluídas
                                </span>
                            </div>
                            <div className="h-64 w-full min-w-0">
                                <ResponsiveContainer width="100%" height="100%" initialDimension={{ width: 320, height: 256 }}>
                                    <BarChart data={data.days} margin={{ top: 10, right: 10, left: -20, bottom: 0 }} barGap={8}>
                                        <CartesianGrid strokeDasharray="3 3" stroke="#334155" vertical={false} />
                                        <XAxis dataKey="label" stroke="#94a3b8" tickLine={false} axisLine={false} tick={{ fontSize: 12 }} />
                                        <YAxis stroke="#94a3b8" tickLine={false} axisLine={false} allowDecimals={false} tick={{ fontSize: 12 }} />
                                        <Tooltip
                                            cursor={{ fill: '#334155', opacity: 0.2 }}
                                            contentStyle={{ background: '#0f172a', border: '1px solid #334155', borderRadius: 8 }}
                                            itemStyle={{ color: '#e2e8f0' }}
                                            labelStyle={{ color: '#e2e8f0' }}
                                        />
                                        <Bar dataKey="plannedSets" name="Planejadas" fill="#64748b" radius={[4, 4, 0, 0]} />
                                        <Bar dataKey="completedSets" name="Concluídas" fill="#10b981" radius={[4, 4, 0, 0]} />
                                    </BarChart>
                                </ResponsiveContainer>
                            </div>
                        </div>
                    ) : (
                        <p className="text-sm text-slate-400">Nenhum treino registrado no período.</p>
                    )}
                </>
            )}
        </section>
    );
}
