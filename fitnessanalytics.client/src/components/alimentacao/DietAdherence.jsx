
import { CalendarDays, CheckCircle2, TrendingUp, Utensils } from 'lucide-react';
import {
    ResponsiveContainer,
    BarChart,
    Bar,
    XAxis,
    YAxis,
    CartesianGrid,
    Tooltip,
} from 'recharts';

const dateLabel = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });

function formatDate(date) {
    return dateLabel.format(new Date(`${date}T00:00:00`));
}

export default function DietAdherence({ adherence, error, loading, disabled, onRetry }) {
    if (!adherence) {
        return (
            <section className="rounded-xl border border-slate-800 bg-slate-900 p-5">
                <h2 className="flex items-center gap-2 text-xl font-bold text-white">
                    <TrendingUp size={21} className="text-emerald-400" aria-hidden="true" />
                    Adesão à dieta
                </h2>
                {loading && <p role="status" className="mt-4 text-sm text-slate-400">Carregando adesão…</p>}
                {!loading && error && (
                    <div className="mt-4 flex flex-wrap items-center gap-3 text-sm">
                        <p role="alert" className="text-red-400">{error}</p>
                        <button type="button" onClick={onRetry} disabled={disabled} className="text-emerald-400 underline disabled:opacity-50">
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

    const { planned, completed, pending, percent } = adherence.summary;
    return (
        <section className="rounded-xl border border-slate-800 bg-slate-900 p-5">

            {/* Cabeçalho */}
            <div className="mb-6">
                <div className="flex items-center gap-2">
                    <TrendingUp size={21} className="text-emerald-400" />

                    <h2 className="text-xl font-bold text-white">
                        Adesão à dieta
                    </h2>
                </div>

                <p className="mt-1 text-sm text-slate-400">
                    Os indicadores consideram os dias encerrados. O gráfico inclui as refeições de hoje.
                </p>
            </div>

            {/* Indicadores */}
            <div className="mb-6 grid grid-cols-1 gap-4 sm:grid-cols-3">

                {/* Percentual */}
                <div className="rounded-xl border border-slate-800 bg-slate-800/40 p-4">
                    <div className="flex items-center justify-between">
                        <p className="text-sm text-slate-400">
                            Adesão semanal
                        </p>

                        <TrendingUp size={18} className="text-emerald-400" />
                    </div>

                    <p className="mt-3 text-3xl font-bold text-emerald-400">
                        {percent === null ? '—' : `${percent}%`}
                    </p>

                    <div className="mt-3 h-2 overflow-hidden rounded-full bg-slate-700">
                        <div
                            className="h-full rounded-full bg-emerald-500 transition-all"
                            style={{ width: `${percent ?? 0}%` }}
                        />
                    </div>
                </div>

                {/* Concluídas */}
                <div className="rounded-xl border border-slate-800 bg-slate-800/40 p-4">
                    <div className="flex items-center justify-between">
                        <p className="text-sm text-slate-400">
                            Refeições realizadas
                        </p>

                        <CheckCircle2 size={18} className="text-emerald-400" />
                    </div>

                    <p className="mt-3 text-3xl font-bold text-white">
                        {completed}
                        <span className="ml-1 text-base font-normal text-slate-500">
                            / {planned}
                        </span>
                    </p>

                    <p className="mt-2 text-xs text-slate-500">
                        Refeições concluídas na semana
                    </p>
                </div>

                {/* Pendentes */}
                <div className="rounded-xl border border-slate-800 bg-slate-800/40 p-4">
                    <div className="flex items-center justify-between">
                        <p className="text-sm text-slate-400">
                            Não concluídas
                        </p>

                        <Utensils size={18} className="text-amber-400" />
                    </div>

                    <p className="mt-3 text-3xl font-bold text-white">
                        {pending}
                    </p>

                    <p className="mt-2 text-xs text-slate-500">
                        Refeições sem registro de conclusão
                    </p>
                </div>

            </div>

            {/* Gráfico */}
            <div className="rounded-xl border border-slate-800 bg-slate-800/30 p-4">

                <div className="mb-5 flex flex-col justify-between gap-3 sm:flex-row sm:items-center">
                    <div>
                        <h3 className="font-semibold text-white">
                            Frequência semanal
                        </h3>

                        <p className="mt-1 text-xs text-slate-500">
                            Refeições planejadas x concluídas
                        </p>
                    </div>

                    <div className="flex items-center gap-4 text-xs">
                        <div className="flex items-center gap-2">
                            <span className="h-2.5 w-2.5 rounded-sm bg-slate-500" />
                            <span className="text-slate-400">Planejadas</span>
                        </div>

                        <div className="flex items-center gap-2">
                            <span className="h-2.5 w-2.5 rounded-sm bg-emerald-500" />
                            <span className="text-slate-400">Concluídas</span>
                        </div>
                    </div>
                </div>

                <div className="h-64 w-full">
                    <ResponsiveContainer width="100%" height="100%">
                        <BarChart
                            data={adherence.daily}
                            margin={{ top: 10, right: 10, left: -20, bottom: 0 }}
                            barGap={8}
                        >
                            <CartesianGrid
                                strokeDasharray="3 3"
                                stroke="#334155"
                                vertical={false}
                            />

                            <XAxis
                                dataKey="date"
                                tickFormatter={formatDate}
                                stroke="#64748b"
                                tickLine={false}
                                axisLine={false}
                                tick={{ fontSize: 12 }}
                            />

                            <YAxis
                                stroke="#64748b"
                                tickLine={false}
                                axisLine={false}
                                allowDecimals={false}
                                tick={{ fontSize: 12 }}
                            />

                            <Tooltip
                                labelFormatter={(date) => date === adherence.to ? `Hoje (${formatDate(date)})` : formatDate(date)}
                                cursor={{ fill: '#334155', opacity: 0.2 }}
                                contentStyle={{
                                    backgroundColor: '#0f172a',
                                    border: '1px solid #334155',
                                    borderRadius: '8px',
                                    color: '#fff',
                                }}
                                labelStyle={{ color: '#cbd5e1' }}
                            />

                            <Bar
                                dataKey="planned"
                                name="Planejadas"
                                fill="#64748b"
                                radius={[4, 4, 0, 0]}
                            />

                            <Bar
                                dataKey="completed"
                                name="Concluídas"
                                fill="#10b981"
                                radius={[4, 4, 0, 0]}
                            />
                        </BarChart>
                    </ResponsiveContainer>
                </div>

            </div>

            {/* Período */}
            <div className="mt-4 flex items-center gap-2 text-xs text-slate-500">
                <CalendarDays size={15} />
                <span>{formatDate(adherence.from)} a {formatDate(adherence.to)}</span>
            </div>

        </section>
    );
}
