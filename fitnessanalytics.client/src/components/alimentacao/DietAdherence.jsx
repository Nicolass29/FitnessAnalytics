
import { CalendarDays, CheckCircle2, TrendingUp, Utensils } from 'lucide-react';
import {
    ResponsiveContainer,
    BarChart,
    Bar,
    Cell,
    XAxis,
    YAxis,
    CartesianGrid,
    Tooltip,
} from 'recharts';

import { shortDayLabel, shortWeekday } from '../../service/dates';

export default function DietAdherence({ adherence, error, loading, disabled, onRetry }) {
    if (!adherence?.daily?.length) {
        return (
            <section className="section-panel">
                <h2 className="flex items-center gap-2 text-xl font-bold text-white">
                    <TrendingUp size={21} className="text-accent" aria-hidden="true" />
                    Adesão à dieta
                </h2>
                {loading && <p role="status" className="mt-4 text-sm text-slate-400">Carregando adesão…</p>}
                {!loading && error && (
                    <div className="mt-4 flex flex-wrap items-center gap-3 text-sm">
                        <p role="alert" className="text-red-400">{error}</p>
                        <button type="button" onClick={onRetry} disabled={disabled} className="text-accent underline disabled:opacity-50">
                            Tentar novamente
                        </button>
                    </div>
                )}
                {!loading && !error && (
                    <p className="mt-4 text-sm text-slate-400">
                        Os indicadores aparecem quando a dieta ativa tem refeições planejadas.
                    </p>
                )}
            </section>
        );
    }

    const today = adherence.daily.find(day => day.isToday)?.date ?? adherence.to;
    const week = adherence.daily.map(day => day.date > today ? { ...day, completed: null } : day);
    const { eligibleDays = 0, completedDays = 0, percent = null } = adherence.summary ?? {};
    return (
        <section className="section-panel">

            {/* Cabeçalho */}
            <div className="mb-6">
                <div className="flex items-center gap-2">
                    <TrendingUp size={21} className="text-accent" />

                    <h2 className="text-xl font-bold text-white">
                        Adesão à dieta
                    </h2>
                </div>

                <p className="mt-1 text-sm text-slate-400">
                    A adesão considera os dias com todas as refeições registradas. Hoje entra no cálculo ao concluir a última refeição.
                </p>
            </div>

            {/* Indicadores */}
            <div className="mb-6 grid grid-cols-1 gap-4 sm:grid-cols-3">

                {/* Percentual */}
                <div className="summary-item p-4">
                    <div className="flex items-center justify-between gap-2">
                        <p className="text-sm text-slate-400">
                            Adesão semanal
                        </p>

                        <TrendingUp size={18} className="text-accent" />
                    </div>

                    <p className="metric-value mt-3 text-accent">
                        {percent === null ? '—' : `${percent}%`}
                    </p>

                    <div className="mt-3 h-2 overflow-hidden rounded-full bg-slate-800">
                        <div
                            className="h-full rounded-full bg-accent-fill"
                            style={{ width: `${percent ?? 0}%` }}
                        />
                    </div>
                </div>

                {/* Concluídas */}
                <div className="summary-item p-4">
                    <div className="flex items-center justify-between gap-2">
                        <p className="text-sm text-slate-400">
                            Dias com dieta concluída
                        </p>

                        <CheckCircle2 size={18} className="text-accent" />
                    </div>

                    <p className="metric-value mt-3">
                        {completedDays}
                        <span className="ml-1 text-base font-normal text-slate-500">
                            / {eligibleDays}
                        </span>
                    </p>

                </div>

                {/* Pendentes */}
                <div className="summary-item p-4">
                    <div className="flex items-center justify-between gap-2">
                        <p className="text-sm text-slate-400">
                            Dias com dieta pendente
                        </p>

                        <Utensils size={18} className="text-amber-400" />
                    </div>

                    <p className="metric-value mt-3">
                        {eligibleDays - completedDays}
                    </p>

                </div>

            </div>

            {/* Gráfico */}
            <div className="summary-item p-4">

                <div className="mb-5 flex flex-col justify-between gap-3 sm:flex-row sm:items-center">
                    <div>
                        <h3 className="font-semibold text-white">
                            Refeições por dia
                        </h3>

                        <p className="mt-1 text-sm text-slate-500">
                            Acompanhe a semana de segunda a domingo.
                        </p>
                    </div>

                    <div className="flex flex-wrap items-center gap-4 text-sm">
                        <div className="flex items-center gap-2">
                            <span className="h-2.5 w-2.5 rounded-sm bg-chart-plan" />
                            <span className="text-slate-400">Planejadas</span>
                        </div>

                        <div className="flex items-center gap-2">
                            <span className="h-2.5 w-2.5 rounded-sm bg-chart-muscle" />
                            <span className="text-slate-400">Concluídas</span>
                        </div>
                    </div>
                </div>

                <div className="h-56 w-full sm:h-64">
                    <ResponsiveContainer width="100%" height="100%">
                        <BarChart
                            data={week}
                            margin={{ top: 10, right: 10, left: -20, bottom: 0 }}
                            barGap={8}
                        >
                            <CartesianGrid
                                strokeDasharray="3 3"
                                stroke="var(--color-slate-800)"
                                vertical={false}
                            />

                            <XAxis
                                dataKey="date"
                                tickFormatter={day => shortWeekday(day)}
                                interval={0}
                                stroke="var(--color-slate-500)"
                                tickLine={false}
                                axisLine={false}
                                tick={{ fontSize: 12 }}
                            />

                            <YAxis
                                stroke="var(--color-slate-500)"
                                tickLine={false}
                                axisLine={false}
                                allowDecimals={false}
                                tick={{ fontSize: 12 }}
                            />

                            <Tooltip
                                labelFormatter={day => `${day === today ? 'Hoje · ' : ''}${shortWeekday(day)} ${shortDayLabel(day)}`}
                                cursor={{ fill: 'var(--color-slate-700)', opacity: 0.2 }}
                                contentStyle={{
                                    backgroundColor: 'var(--color-slate-900)',
                                    border: '1px solid var(--color-slate-700)',
                                    borderRadius: '8px',
                                    color: 'var(--color-white)',
                                }}
                                labelStyle={{ color: 'var(--color-slate-300)' }}
                            />

                            <Bar
                                dataKey="planned"
                                name="Planejadas"
                                fill="var(--color-chart-plan)"
                                radius={[4, 4, 0, 0]}
                            >
                                {week.map(day => (
                                    <Cell key={day.date} stroke={day.isToday ? 'var(--color-accent)' : undefined}
                                        strokeWidth={day.isToday ? 2 : 0} fillOpacity={day.date > today ? 0.4 : 1} />
                                ))}
                            </Bar>

                            <Bar
                                dataKey="completed"
                                name="Concluídas"
                                fill="var(--color-chart-muscle)"
                                radius={[4, 4, 0, 0]}
                            />
                        </BarChart>
                    </ResponsiveContainer>
                </div>

            </div>

            {/* Período */}
            <div className="mt-4 flex items-center gap-2 text-sm text-slate-500">
                <CalendarDays size={15} />
                <span>{shortDayLabel(adherence.from)} a {shortDayLabel(adherence.to)}</span>
                <span className="font-semibold text-accent">Hoje · {shortWeekday(today)} {shortDayLabel(today)}</span>
            </div>

        </section>
    );
}
