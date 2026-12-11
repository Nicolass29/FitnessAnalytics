import { LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer } from 'recharts';
import { formatEvaluationDate, formatMeasurement } from './format';

export default function BodyEvolutionChart({ title, data, color, unit }) {
    return (
        <div className="section-panel">
            <h3 className="mb-5 text-base font-semibold text-white">{title}</h3>
            {data.length === 0 ? (
                <p className="rounded-lg bg-slate-800/40 p-4 text-sm text-slate-400">Nenhuma medição neste período.</p>
            ) : (
                <div className="h-56 w-full sm:h-64">
                    <ResponsiveContainer width="100%" height="100%">
                        <LineChart data={data}>
                            <CartesianGrid stroke="var(--color-slate-800)" strokeDasharray="3 3" vertical={false} />
                            <XAxis
                                dataKey="date"
                                stroke="var(--color-slate-400)"
                                tickLine={false}
                                axisLine={false}
                                tick={{ fontSize: 12 }}
                                tickFormatter={date => formatEvaluationDate(date).slice(0, 5)}
                            />
                            <YAxis
                                stroke="var(--color-slate-400)"
                                tickLine={false}
                                axisLine={false}
                                tick={{ fontSize: 12 }}
                                tickFormatter={value => formatMeasurement(value)}
                                domain={['auto', 'auto']}
                                width={45}
                            />
                            <Tooltip
                                contentStyle={{ backgroundColor: 'var(--color-slate-900)', border: '1px solid var(--color-slate-700)', borderRadius: '12px' }}
                                labelStyle={{ color: 'var(--color-slate-300)' }}
                                itemStyle={{ color: 'var(--color-white)' }}
                                labelFormatter={formatEvaluationDate}
                                formatter={value => [formatMeasurement(value, unit), title]}
                            />
                            <Line dataKey="value" stroke={color} strokeWidth={3} dot={{ fill: color, r: 4 }} />
                        </LineChart>
                    </ResponsiveContainer>
                </div>
            )}
        </div>
    );
}
