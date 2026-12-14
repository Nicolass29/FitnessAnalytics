import { Weight, Percent, Dumbbell, Ruler, Flame, TrendingDown, TrendingUp } from 'lucide-react';
import { formatEvaluationDate, formatMeasurement } from './format';

const metrics = [
    { key: 'weight', title: 'Peso atual', unit: 'kg', icon: Weight, color: 'bg-accent-soft text-accent' },
    { key: 'bodyFat', title: 'Gordura corporal', unit: '%', icon: Percent, color: 'bg-amber-500/10 text-amber-400' },
    { key: 'leanMass', title: 'Massa magra', unit: 'kg', icon: Weight, color: 'bg-accent-soft text-accent' },
    { key: 'fatMass', title: 'Massa gorda', unit: 'kg', icon: Weight, color: 'bg-accent-soft text-accent' },
    { key: 'basalMetabolism', title: 'Taxa metabólica basal', unit: 'kcal/dia', icon: Flame, color: 'bg-accent-soft text-accent' },
    { key: 'muscleMass', title: 'Massa muscular', unit: 'kg', icon: Dumbbell, color: 'bg-accent-soft text-accent' },
    { key: 'waist', title: 'Circunferência da cintura', unit: 'cm', icon: Ruler, color: 'bg-accent-soft text-accent' }
];

export default function CurrentMetrics({ summary }) {
    return (
        <section aria-label="Indicadores atuais" className="grid grid-cols-1 gap-5 sm:grid-cols-2 xl:grid-cols-4">
            {metrics.map(({ key, title, unit, icon: Icon, color }) => {
                const metric = summary[key];
                const hasComparison = metric?.variation != null && metric.comparedWith;
                const TrendIcon = metric?.variation < 0 ? TrendingDown : TrendingUp;
                return (
                    <div key={key} className="rounded-2xl border border-slate-800 bg-slate-900 p-5">
                        <div className="flex items-center justify-between gap-2">
                            <p className="text-sm text-slate-400">{title}</p>
                            <div className={`rounded-xl p-2 ${color}`}><Icon size={20} /></div>
                        </div>
                        <p className="mt-4 text-2xl font-bold text-white">{formatMeasurement(metric?.value, unit)}</p>
                        {hasComparison ? (
                            <div className="mt-3 flex flex-wrap items-center gap-1.5 text-sm text-slate-400">
                                <span className="inline-flex items-center gap-1 font-medium text-slate-200">
                                    {metric.variation !== 0 && <TrendIcon size={14} />}
                                    {metric.variation > 0 && '+'}
                                    {formatMeasurement(metric.variation, unit === '%' ? 'p.p.' : unit)}
                                </span>
                                em relação a {formatEvaluationDate(metric.comparedWith)}
                            </div>
                        ) : (
                            <p className="mt-3 text-sm text-slate-400">
                                {metric ? `Registrado em ${formatEvaluationDate(metric.date)}` : 'Nenhum registro'}
                            </p>
                        )}
                    </div>
                );
            })}
        </section>
    );
}
