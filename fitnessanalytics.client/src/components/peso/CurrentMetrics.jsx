import { formatEvaluationDate, formatMeasurement } from './format';

const primaryMetrics = [
    { key: 'weight', title: 'Peso atual', unit: 'kg' },
    { key: 'bodyFat', title: 'Gordura corporal', unit: '%' },
    { key: 'waist', title: 'Cintura', unit: 'cm' }
];

const secondaryMetrics = [
    { key: 'leanMass', title: 'Massa magra', unit: 'kg' },
    { key: 'fatMass', title: 'Massa gorda', unit: 'kg' },
    { key: 'muscleMass', title: 'Massa muscular', unit: 'kg' },
    { key: 'basalMetabolism', title: 'Taxa metabólica basal', unit: 'kcal/dia' }
];

function Metric({ definition: { title, unit }, metric, primary }) {
    const hasComparison = metric?.variation != null && metric.comparedWith;

    return (
        <div className="min-w-0">
            <dt className="text-sm font-medium text-slate-400">{title}</dt>
            <dd className={primary ? 'metric-value mt-1' : 'mt-1 font-semibold tabular-nums'}>
                {formatMeasurement(metric?.value, unit)}
            </dd>
            {hasComparison ? (
                <dd className="mt-1 text-xs text-slate-400">
                    <span className="font-semibold text-slate-200">
                        {metric.variation > 0 && '+'}
                        {formatMeasurement(metric.variation, unit === '%' ? 'p.p.' : unit)}
                    </span>{' '}
                    desde {formatEvaluationDate(metric.comparedWith)}
                </dd>
            ) : metric?.date && (
                <dd className="mt-1 text-xs text-slate-400">{formatEvaluationDate(metric.date)}</dd>
            )}
        </div>
    );
}

export default function CurrentMetrics({ summary }) {
    const hasMeasurements = [...primaryMetrics, ...secondaryMetrics].some(({ key }) => summary?.[key]?.value != null);

    return (
        <section className="section-panel" aria-labelledby="current-metrics-title">
            <h2 id="current-metrics-title" className="mb-4 font-semibold text-white">Indicadores atuais</h2>
            {hasMeasurements ? (
                <>
                    <dl className="grid grid-cols-2 gap-4 sm:grid-cols-3">
                        {primaryMetrics.map(definition => (
                            <Metric key={definition.key} definition={definition} metric={summary[definition.key]} primary />
                        ))}
                    </dl>
                    <details className="mt-4 border-t border-slate-800 pt-3">
                        <summary className="w-fit cursor-pointer text-sm font-semibold text-accent">Mais indicadores</summary>
                        <dl className="mt-4 grid grid-cols-2 gap-4 xl:grid-cols-4">
                            {secondaryMetrics.map(definition => (
                                <Metric key={definition.key} definition={definition} metric={summary[definition.key]} />
                            ))}
                        </dl>
                    </details>
                </>
            ) : (
                <p className="text-sm text-slate-400">Registre ou importe uma avaliação para acompanhar suas medidas.</p>
            )}
        </section>
    );
}
