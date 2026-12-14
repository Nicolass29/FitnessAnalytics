import { useEffect, useState } from 'react';
import { getApiError } from '../../service/Api';
import { getEvaluationEvolution } from '../../service/body';
import BodyEvolutionChart from './BodyEvolutionChart';

const periods = [{ label: '3M', months: 3 }, { label: '6M', months: 6 }, { label: '1A', months: 12 }];
const charts = [
    { key: 'weight', title: 'Peso corporal', unit: 'kg', color: 'var(--color-chart-weight)' },
    { key: 'bodyFat', title: 'Gordura corporal', unit: '%', color: 'var(--color-chart-fat)' },
    { key: 'muscleMass', title: 'Massa muscular', unit: 'kg', color: 'var(--color-chart-muscle)' },
    { key: 'waist', title: 'Circunferência da cintura', unit: 'cm', color: 'var(--color-chart-waist)' }
];

export default function WeightChart({ revision }) {
    const [months, setMonths] = useState(6);
    const [metric, setMetric] = useState('weight');
    const chart = charts.find(({ key }) => key === metric);
    const [retry, setRetry] = useState(0);
    const [result, setResult] = useState(null);
    const request = `${months}-${revision}-${retry}`;

    useEffect(() => {
        const controller = new AbortController();
        getEvaluationEvolution(months, controller.signal)
            .then(data => {
                if (!controller.signal.aborted) setResult({ request, data });
            })
            .catch(error => {
                if (!controller.signal.aborted) {
                    setResult({ request, error: getApiError(error, 'Não foi possível carregar a evolução corporal.') });
                }
            });
        return () => controller.abort();
    }, [months, request]);

    const current = result?.request === request ? result : null;

    return (
        <section>
            <div className="mb-5 flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
                <h2 className="text-xl font-bold text-white">Evolução corporal</h2>
                <div className="flex flex-wrap items-center gap-2">
                    <select
                        aria-label="Indicador do gráfico"
                        value={metric}
                        onChange={event => setMetric(event.target.value)}
                        className="field-control max-w-full sm:w-auto"
                    >
                        {charts.map(({ key, title }) => <option key={key} value={key}>{title}</option>)}
                    </select>
                    <div role="group" className="flex w-fit rounded-lg border border-slate-700 bg-slate-900 p-1" aria-label="Período">
                        {periods.map(period => (
                            <button
                                type="button"
                                key={period.months}
                                aria-pressed={months === period.months}
                                onClick={() => setMonths(period.months)}
                                className={`rounded-md px-4 py-2 text-sm font-medium ${months === period.months
                                    ? 'bg-accent-fill text-on-accent' : 'text-slate-400 hover:text-white'}`}
                            >
                                {period.label}
                            </button>
                        ))}
                    </div>
                </div>
            </div>
            {!current && <p role="status" className="text-sm text-slate-400">Carregando evolução…</p>}
            {current?.error && (
                <div className="flex flex-wrap items-center gap-3 rounded-lg bg-rose-500/10 p-3 text-sm text-rose-300">
                    <p role="alert">{current.error}</p>
                    <button type="button" onClick={() => setRetry(previous => previous + 1)} className="font-semibold underline">Tentar novamente</button>
                </div>
            )}
            {current?.data && (
                <BodyEvolutionChart
                    key={chart.key}
                    data={current.data[chart.key] ?? []}
                    title={chart.title}
                    unit={chart.unit}
                    color={chart.color}
                />
            )}
        </section>
    );
}
