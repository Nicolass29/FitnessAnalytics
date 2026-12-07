import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Scale, Flame, Beef, Dumbbell } from 'lucide-react';
import { ResponsiveContainer, AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip } from 'recharts';
import { getEvaluations } from '../../service/body';
import { toLocalDate } from '../../service/dates';
import { getCurrentDiet } from '../../service/nutrition';
import { getWorkoutAdherence } from '../../service/workouts';

const number = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 });
const shortDate = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', timeZone: 'UTC' });
const fullDate = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeZone: 'UTC' });

function metricValue(value, unit = '') {
    return value == null ? '—' : [number.format(value), unit].filter(Boolean).join(' ');
}

export default function ProgressOverview() {
    const [overview, setOverview] = useState(null);

    useEffect(() => {
        const controller = new AbortController();
        const { signal } = controller;
        const today = new Date();
        const start = new Date(today);
        start.setDate(today.getDate() - 29);
        const requests = [
            getEvaluations(signal),
            getCurrentDiet(signal),
            getWorkoutAdherence(toLocalDate(start), toLocalDate(today), signal),
        ];

        Promise.allSettled(requests).then(([evaluations, diet, workouts]) => {
            if (!signal.aborted) setOverview({ evaluations, diet, workouts });
        });
        return () => controller.abort();
    }, []);

    const loading = overview === null;
    const hasError = overview && Object.values(overview).some((result) => result.status === 'rejected');
    const weightHistory = (overview?.evaluations.value ?? []).slice(0, 8).reverse();
    const latest = weightHistory.at(-1);
    const diet = overview?.diet.value;
    const workoutDays = overview?.workouts.value?.days.length;
    const metrics = [
        { title: 'Peso atual', value: metricValue(latest?.weightKg, 'kg'), description: latest ? fullDate.format(new Date(latest.date)) : 'Última avaliação', icon: Scale, to: '/peso' },
        { title: 'Calorias diárias', value: metricValue(diet?.dailyCalories ?? null, 'kcal'), description: 'Meta da dieta atual', icon: Flame, to: '/alimentacao' },
        { title: 'Proteína diária', value: metricValue(diet?.proteinGoalG || null, 'g'), description: 'Meta da dieta atual', icon: Beef, to: '/alimentacao' },
        { title: 'Dias com treino', value: metricValue(workoutDays), description: 'Últimos 30 dias', icon: Dumbbell, to: '/treinos' },
    ];

    return (
        <div className="min-h-[calc(100vh-90px)] space-y-6 bg-slate-950 p-4 sm:p-8">
            <div>
                <h1 className="text-2xl font-bold text-white">Resumo do seu progresso</h1>
                <p className="mt-1 text-sm text-slate-400">Acompanhe suas avaliações, metas e treinos registrados.</p>
            </div>
            {loading && <p className="text-sm text-slate-400" role="status">Carregando indicadores…</p>}
            {hasError && <p className="text-sm text-rose-300" role="alert">Alguns indicadores não puderam ser carregados.</p>}
            <section className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4" aria-label="Indicadores">
                {metrics.map(({ title, value, description, icon: Icon, to }) => (
                    <Link key={title} to={to} className="rounded-2xl border border-slate-800 bg-slate-900 p-5 hover:border-emerald-500/50">
                        <div className="flex items-center justify-between gap-2">
                            <p className="text-sm text-slate-400">{title}</p>
                            <div className="rounded-xl bg-emerald-500/10 p-2 text-emerald-400">
                                <Icon size={20} aria-hidden="true" />
                            </div>
                        </div>
                        <p className="mt-4 text-2xl font-bold text-white">{value}</p>
                        <p className="mt-2 text-xs text-slate-400">{description}</p>
                    </Link>
                ))}
            </section>
            <section className="rounded-2xl border border-slate-800 bg-slate-900 p-6">
                <h2 className="font-semibold text-white">Evolução do peso</h2>
                {weightHistory.length > 0 && (
                    <>
                        <p className="mt-1 text-sm text-slate-400">Até oito pesagens recentes.</p>
                        <div className="mt-6 h-72 w-full">
                            <ResponsiveContainer width="100%" height="100%">
                                <AreaChart data={weightHistory} margin={{ top: 10, right: 16, left: -8 }}>
                                    <defs>
                                        <linearGradient id="weightGradient" x1="0" y1="0" x2="0" y2="1">
                                            <stop offset="0%" stopColor="#10b981" stopOpacity={0.25} />
                                            <stop offset="100%" stopColor="#10b981" stopOpacity={0} />
                                        </linearGradient>
                                    </defs>
                                    <CartesianGrid strokeDasharray="3 3" stroke="var(--color-slate-700)" vertical={false} />
                                    <XAxis dataKey="date" stroke="var(--color-slate-400)" tickFormatter={(date) => shortDate.format(new Date(date))} />
                                    <YAxis stroke="var(--color-slate-400)" domain={['dataMin - 1', 'dataMax + 1']} tickFormatter={(value) => number.format(value)} />
                                    <Tooltip
                                        labelFormatter={(date) => fullDate.format(new Date(date))}
                                        formatter={(value) => metricValue(value, 'kg')}
                                        contentStyle={{ backgroundColor: 'var(--color-slate-950)', borderColor: 'var(--color-slate-700)', color: 'var(--color-white)', borderRadius: '0.75rem' }}
                                    />
                                    <Area type="monotone" dataKey="weightKg" name="Peso" stroke="#10b981" strokeWidth={2.5} fill="url(#weightGradient)" dot={{ r: 4, fill: '#10b981' }} isAnimationActive={false} />
                                </AreaChart>
                            </ResponsiveContainer>
                        </div>
                    </>
                )}
                {overview?.evaluations.status === 'fulfilled' && weightHistory.length === 0 && (
                    <Link to="/peso" className="mt-3 inline-block text-sm text-emerald-400 hover:underline">Registrar a primeira avaliação</Link>
                )}
            </section>
        </div>
    );
}
