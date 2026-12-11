import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/useAuth';
import { useImportProgress } from '../auth/useImportProgress';
import { getApiError } from '../service/Api';
import { getBodyAnalysis, getEvaluations, getEvaluationSummary } from '../service/body';
import WeightChart from '../components/peso/WeightChart ';
import CurrentMetrics from '../components/peso/CurrentMetrics';
import EvaluationHistory from '../components/peso/EvaluationHistory';
import ImportExcel from '../components/peso/ImportExcel';
import ManualEvaluation, { EvaluationDialog } from '../components/peso/ManualEvaluation';
import BodyAnalysis from '../components/peso/BodyAnalysis';
import PageHeading from '../components/layout/PageHeading';

const sections = [
    { key: 'summary', fetch: getEvaluationSummary, error: 'Não foi possível carregar os indicadores atuais.' },
    { key: 'analysis', fetch: getBodyAnalysis, error: 'Não foi possível carregar a análise corporal.' },
    { key: 'evaluations', fetch: getEvaluations, error: 'Não foi possível carregar o histórico.' }
];

export default function Peso() {
    const { user } = useAuth();
    const completeImport = useImportProgress();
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
        <div className="page-content">
            <PageHeading title="Peso e medidas" description="Compare suas avaliações e registre novas medidas manualmente ou por Excel e PDF." />

            {(!user.measurementsImported || !user.onboardingCompleted) && (
                <section className="section-panel space-y-2">
                    <h2 className="font-semibold">Comece pelas suas medidas</h2>
                    {!user.onboardingCompleted ? (
                        <>
                            <p className="text-sm text-slate-400">Complete seu perfil para preparar a importação e calcular os indicadores corporais.</p>
                            <Link to="/perfil" className="text-sm font-semibold text-accent underline">Completar meu perfil</Link>
                        </>
                    ) : (
                        <>
                            <p className="text-sm text-slate-400">Importe uma avaliação em Excel ou PDF para avançar. Você também pode registrar medidas manualmente.</p>
                            <a href="#importar-avaliacoes" className="text-sm font-semibold text-accent underline">Ir para a importação de avaliações</a>
                        </>
                    )}
                </section>
            )}
            {notice && <p role="status" className="rounded-lg bg-success-soft p-3 text-sm text-success">{notice}</p>}

            <SectionContent result={data.summary} onRetry={reload}>
                <CurrentMetrics summary={data.summary?.value} />
            </SectionContent>
            <SectionContent result={data.analysis} onRetry={reload}>
                <BodyAnalysis analysis={data.analysis?.value} />
            </SectionContent>

            <WeightChart revision={revision} />

            <SectionContent result={data.evaluations} onRetry={reload}>
                <EvaluationHistory
                    evaluations={data.evaluations?.value}
                    onEdit={id => setEditing({ id })}
                    onDelete={handleChange}
                />
            </SectionContent>

            <div className="grid gap-5 xl:grid-cols-2">
                <ManualEvaluation onNew={() => setEditing({})} />
                <ImportExcel onImported={() => { if (!completeImport('measurementsImported')) reload(); }} />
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
