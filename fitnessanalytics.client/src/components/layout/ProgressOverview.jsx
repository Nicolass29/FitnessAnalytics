import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowUpRight, Scale, Flame, Beef, Dumbbell } from 'lucide-react';
import { ResponsiveContainer, AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip } from 'recharts';
import { getEvaluations } from '../../service/body';
import { workoutDates } from '../../service/dates';
import { getCurrentDiet } from '../../service/nutrition';
import { getWorkoutAdherence } from '../../service/workouts';
import PageHeading from './PageHeading';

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
        const dates = workoutDates(30);
        const requests = [
            getEvaluations(signal),
            getCurrentDiet(signal),
            getWorkoutAdherence(dates[0].toISOString().slice(0, 10), dates.at(-1).toISOString().slice(0, 10), signal),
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
    const noDiet = overview?.diet.status === 'fulfilled' && !diet;
    const dietDescription = noDiet ? 'Sem dieta ativa' : 'Meta da dieta atual';
    const workoutDays = overview?.workouts.value?.completedDays;
    const metrics = [
        { title: 'Último peso', value: metricValue(latest?.weightKg, 'kg'), description: latest ? `Medido em ${fullDate.format(new Date(latest.date))}` : 'Sem pesagens', icon: Scale, to: '/peso' },
        { title: 'Calorias diárias', value: metricValue(diet?.dailyCalories, 'kcal'), description: dietDescription, icon: Flame, to: '/alimentacao' },
        { title: 'Proteína diária', value: metricValue(diet?.proteinGoalG || null, 'g'), description: dietDescription, icon: Beef, to: '/alimentacao' },
        { title: 'Dias com treino concluído', value: metricValue(workoutDays), description: 'Últimos 30 dias', icon: Dumbbell, to: '/treinos' },
    ];

    return (
        <div className="page-content">
            <PageHeading
                title="Visão geral"
                description="Seu peso mais recente, as metas da dieta e os treinos concluídos."
                actions={(
                    <Link to="/treinos" className="inline-flex items-center gap-2 rounded-xl bg-accent-fill px-4 py-2.5 text-sm font-semibold text-on-accent hover:bg-accent-hover">
                        <Dumbbell size={17} aria-hidden="true" /> Abrir treino do dia
                    </Link>
                )}
            />
            {loading && <p className="text-sm text-slate-400" role="status">Carregando indicadores…</p>}
            {hasError && <p className="text-sm text-rose-300" role="alert">Alguns indicadores não puderam ser carregados.</p>}
            <section className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4" aria-label="Indicadores">
                {metrics.map(({ title, value, description, icon: Icon, to }) => (
                    <Link key={title} to={to} className="group rounded-2xl border border-slate-800 bg-slate-900 p-4 transition-colors hover:border-accent sm:p-5">
                        <div className="flex items-center justify-between gap-3">
                            <div className="rounded-lg bg-accent-soft p-2 text-accent"><Icon size={20} aria-hidden="true" /></div>
                            <ArrowUpRight size={17} className="text-slate-500 group-hover:text-accent" aria-hidden="true" />
                        </div>
                        <p className="mt-4 text-sm font-medium text-slate-400">{title}</p>
                        <p className="mt-1 text-2xl font-semibold tracking-tight tabular-nums">{value}</p>
                        <p className="mt-2 text-sm text-slate-400">{description}</p>
                    </Link>
                ))}
            </section>
            {noDiet && (
                <section className="section-panel flex flex-wrap items-center justify-between gap-4">
                    <div>
                        <h2 className="text-lg font-semibold">Você ainda não tem uma dieta ativa</h2>
                        <p className="mt-1 text-sm text-slate-400">Configure seu plano de refeições para acompanhar as metas de calorias e proteína aqui.</p>
                    </div>
                    <Link to="/alimentacao#configurar-dieta" className="rounded-xl bg-accent-fill px-4 py-2.5 text-sm font-semibold text-on-accent hover:bg-accent-hover">
                        Configurar dieta
                    </Link>
                </section>
            )}
            <section className="section-panel">
                <h2 className="text-xl font-semibold">Evolução do peso</h2>
                {weightHistory.length > 0 && (
                    <>
                        <p className="mt-1 text-sm text-slate-400">Últimas pesagens em kg, da mais antiga à mais recente.</p>
                        <div className="mt-6 h-72 w-full">
                            <ResponsiveContainer width="100%" height="100%">
                                <AreaChart data={weightHistory} margin={{ top: 10, right: 16, left: -8 }}>
                                    <defs>
                                        <linearGradient id="weightGradient" x1="0" y1="0" x2="0" y2="1">
                                            <stop offset="0%" stopColor="var(--color-chart-weight)" stopOpacity={0.22} />
                                            <stop offset="100%" stopColor="var(--color-chart-weight)" stopOpacity={0} />
                                        </linearGradient>
                                    </defs>
                                    <CartesianGrid strokeDasharray="3 3" stroke="var(--color-slate-700)" vertical={false} />
                                    <XAxis dataKey="date" stroke="var(--color-slate-400)" tickFormatter={(date) => shortDate.format(new Date(date))} />
                                    <YAxis stroke="var(--color-slate-400)" domain={['dataMin - 1', 'dataMax + 1']} tickFormatter={(value) => number.format(value)} />
                                    <Tooltip
                                        labelFormatter={(date) => fullDate.format(new Date(date))}
                                        formatter={(value) => metricValue(value, 'kg')}
                                        contentStyle={{ backgroundColor: 'var(--color-slate-900)', borderColor: 'var(--color-slate-700)', color: 'var(--color-white)', borderRadius: '0.75rem' }}
                                        itemStyle={{ color: 'var(--color-white)' }}
                                    />
                                    <Area type="monotone" dataKey="weightKg" name="Peso" stroke="var(--color-chart-weight)" strokeWidth={2.5} fill="url(#weightGradient)" dot={{ r: 4, fill: 'var(--color-chart-weight)' }} isAnimationActive={false} />
                                </AreaChart>
                            </ResponsiveContainer>
                        </div>
                    </>
                )}
                {overview?.evaluations.status === 'fulfilled' && weightHistory.length === 0 && (
                    <Link to="/peso" className="mt-3 inline-block text-sm font-semibold text-accent underline underline-offset-4">Registrar a primeira avaliação</Link>
                )}
            </section>
        </div>
    );
}
