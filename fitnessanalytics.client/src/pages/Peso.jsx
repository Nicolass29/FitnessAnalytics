import { useEffect, useState } from 'react';
import { getApiError } from '../service/Api';
import { getBodyAnalysis, getEvaluations, getEvaluationSummary } from '../service/body';
import WeightChart from '../components/peso/WeightChart ';
import CurrentMetrics from '../components/peso/CurrentMetrics';
import EvaluationHistory from '../components/peso/EvaluationHistory';
import ImportExcel from '../components/peso/ImportExcel';
import ManualEvaluation, { EvaluationDialog } from '../components/peso/ManualEvaluation';
import BodyAnalysis from '../components/peso/BodyAnalysis';

const sections = [
    { key: 'summary', fetch: getEvaluationSummary, error: 'Não foi possível carregar os indicadores atuais.' },
    { key: 'analysis', fetch: getBodyAnalysis, error: 'Não foi possível carregar a análise corporal.' },
    { key: 'evaluations', fetch: getEvaluations, error: 'Não foi possível carregar o histórico.' }
];

export default function Peso() {
    const [data, setData] = useState({});
    const [revision, setRevision] = useState(0);
    const [editing, setEditing] = useState(null);
    const [notice, setNotice] = useState('');

    useEffect(() => {
        const controller = new AbortController();
        for (const { key, fetch, error: fallback } of sections) {
            fetch(controller.signal)
                .then(value => {
                    if (!controller.signal.aborted) {
                        setData(previous => ({ ...previous, [key]: { value } }));
                    }
                })
                .catch(error => {
                    if (!controller.signal.aborted) {
                        setData(previous => ({ ...previous, [key]: { error: getApiError(error, fallback) } }));
                    }
                });
        }
        return () => controller.abort();
    }, [revision]);

    function reload() {
        setRevision(previous => previous + 1);
    }

    function handleChange(message) {
        setNotice(message);
        setEditing(null);
        reload();
    }

    return (
        <div className="min-h-full bg-slate-950 p-4 sm:p-8">
            <div className="mb-8">
                <h1 className="text-2xl font-bold text-white">Peso e medidas</h1>
                <p className="mt-1 text-sm text-slate-400">Acompanhe sua evolução e composição corporal.</p>
            </div>

            {notice && <p role="status" className="mb-6 rounded-lg bg-emerald-500/10 p-3 text-sm text-emerald-300">{notice}</p>}

            <SectionContent result={data.summary} onRetry={reload}>
                <CurrentMetrics summary={data.summary?.value} />
            </SectionContent>
            <SectionContent result={data.analysis} onRetry={reload}>
                <BodyAnalysis analysis={data.analysis?.value} />
            </SectionContent>

            <div className="mt-8">
                <WeightChart revision={revision} />
            </div>

            <div className="mt-8">
                <SectionContent result={data.evaluations} onRetry={reload}>
                    <EvaluationHistory
                        evaluations={data.evaluations?.value}
                        onEdit={id => setEditing({ id })}
                        onDelete={handleChange}
                    />
                </SectionContent>
            </div>

            <div className="mt-8 grid grid-cols-1 gap-5 xl:grid-cols-2">
                <ImportExcel onImported={handleChange} />
                <ManualEvaluation onNew={() => setEditing({})} />
            </div>

            {editing && (
                <EvaluationDialog id={editing.id} onClose={() => setEditing(null)} onSaved={handleChange} />
            )}
        </div>
    );
}

function SectionContent({ result, onRetry, children }) {
    if (!result) return <p role="status" className="my-4 text-sm text-slate-400">Carregando avaliações…</p>;
    if (result.error) {
        return (
            <div className="my-4 flex flex-wrap items-center gap-3 rounded-lg bg-rose-500/10 p-3 text-sm text-rose-300">
                <p role="alert">{result.error}</p>
                <button type="button" onClick={onRetry} className="font-semibold underline">Tentar novamente</button>
            </div>
        );
    }
    return children;
}
