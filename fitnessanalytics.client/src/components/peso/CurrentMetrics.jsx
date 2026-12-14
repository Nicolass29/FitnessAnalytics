import { Weight, Percent, Dumbbell, Ruler, Flame, TrendingDown, TrendingUp } from 'lucide-react';
import { formatEvaluationDate, formatMeasurement } from './format';

const metrics = [
    { key: 'weight', title: 'Peso atual', unit: 'kg', icon: Weight },
    { key: 'bodyFat', title: 'Gordura corporal', unit: '%', icon: Percent, color: 'bg-amber-500/10 text-amber-400' },
    { key: 'leanMass', title: 'Massa magra', unit: 'kg', icon: Weight },
    { key: 'fatMass', title: 'Massa gorda', unit: 'kg', icon: Weight },
    { key: 'basalMetabolism', title: 'Taxa metabólica basal', unit: 'kcal/dia', icon: Flame },
    { key: 'muscleMass', title: 'Massa muscular', unit: 'kg', icon: Dumbbell },
    { key: 'waist', title: 'Circunferência da cintura', unit: 'cm', icon: Ruler }
];

export default function CurrentMetrics({ summary }) {
    return (
        <section aria-label="Indicadores atuais" className="metric-grid">
            {metrics.map(({ key, title, unit, icon: Icon, color }) => {
                const metric = summary[key];
                const hasComparison = metric?.variation != null && metric.comparedWith;
                const TrendIcon = metric?.variation < 0 ? TrendingDown : TrendingUp;
                return (
                    <div key={key} className="metric-card">
                        <div className="flex flex-col-reverse items-start justify-between gap-2 sm:flex-row sm:items-center">
                            <p className="min-w-0 text-sm font-medium text-slate-400">{title}</p>
                            <div className={`metric-icon ${color ?? ''}`}><Icon size={20} aria-hidden="true" /></div>
                        </div>
                        <p className="metric-value mt-3">{formatMeasurement(metric?.value, unit)}</p>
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
