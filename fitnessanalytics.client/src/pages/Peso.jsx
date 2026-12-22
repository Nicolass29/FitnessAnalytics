import { useEffect, useState } from 'react';
import { ChevronRight, FileUp, Pencil, Plus } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/useAuth';
import BodyConsent from '../components/peso/BodyConsent';
import { useImportProgress } from '../auth/useImportProgress';
import { getApiError } from '../service/Api';
import { toLocalDate } from '../service/dates';
import { getBodyAnalysis, getEvaluations, getEvaluationSummary } from '../service/body';
import WeightChart from '../components/peso/WeightChart ';
import CurrentMetrics from '../components/peso/CurrentMetrics';
import EvaluationHistory from '../components/peso/EvaluationHistory';
import ImportExcel from '../components/peso/ImportExcel';
import EvaluationDialog from '../components/peso/ManualEvaluation';
import BodyAnalysis from '../components/peso/BodyAnalysis';
import PageHeading from '../components/layout/PageHeading';
import ImportSuccess from '../components/layout/ImportSuccess';

const sections = [
    { key: 'summary', fetch: getEvaluationSummary, error: 'Não foi possível carregar os indicadores atuais.' },
    { key: 'analysis', fetch: getBodyAnalysis, error: 'Não foi possível carregar a análise corporal.' },
    { key: 'evaluations', fetch: getEvaluations, error: 'Não foi possível carregar o histórico.' }
];

export default function Peso() {
    const { user } = useAuth();
    if (!user.bodyConsentGranted) return (
        <div className="page-content">
            <PageHeading title="Peso e medidas" />
            <BodyConsent />
        </div>
    );
    return <ActiveMeasurements />;
}

function ActiveMeasurements() {
    const { user, updateUser } = useAuth();
    const userId = user.id;
    const completeImport = useImportProgress();
    const [data, setData] = useState({});
    const [revision, setRevision] = useState(0);
    const [editing, setEditing] = useState(null);
    const [notice, setNotice] = useState('');
    const [importNotice, setImportNotice] = useState('');
    const [importOpen, setImportOpen] = useState(false);
    const todayEvaluation = data.evaluations?.value?.find(evaluation => evaluation.date === toLocalDate());

    useEffect(() => {
        const controller = new AbortController();
        for (const { key, fetch, error: fallback } of sections) {
            fetch(controller.signal)
                .then(value => {
                    if (!controller.signal.aborted) {
                        setData(previous => ({ ...previous, [key]: { value, revision } }));
                        if (key === 'evaluations') {
                            updateUser(userId, { hasRecordedEvaluation: value.some(item => !item.isProfileWeightOnly) });
                        }
                    }
                })
                .catch(error => {
                    if (!controller.signal.aborted) {
                        setData(previous => ({ ...previous, [key]: { error: getApiError(error, fallback) } }));
                    }
                });
        }
        return () => controller.abort();
    }, [revision, updateUser, userId]);

    function reload() {
        setRevision(previous => previous + 1);
    }

    function handleChange(message) {
        setNotice(message);
        setImportNotice('');
        setEditing(null);
        reload();
    }

    function handleImported(message) {
        completeImport('measurementsImported');
        setImportNotice(message);
        setNotice('');
        setImportOpen(false);
        reload();
    }

    return (
        <div className="page-content">
            <PageHeading
                title="Peso e medidas"
                description="Acompanhe sua evolução corporal."
                actions={
                    <div className="flex flex-wrap items-center gap-2">
                        <button
                            type="button"
                            disabled={!data.evaluations?.value || data.evaluations.revision !== revision}
                            onClick={() => setEditing(todayEvaluation ? { id: todayEvaluation.id, today: true } : {})}
                            className="button-primary"
                        >
                            {todayEvaluation ? <Pencil size={17} aria-hidden="true" /> : <Plus size={17} aria-hidden="true" />}
                            {todayEvaluation ? 'Completar avaliação de hoje' : 'Nova avaliação'}
                        </button>
                        <button
                            type="button"
                            aria-controls="importar-avaliacoes"
                            aria-expanded={importOpen}
                            onClick={() => setImportOpen(open => !open)}
                            className="button-secondary"
                        >
                            <FileUp size={17} aria-hidden="true" /> Importar
                        </button>
                        <Link className="text-sm text-accent underline" to="/configuracoes#permissao-corporal">Gerenciar permissão</Link>
                    </div>
                }
            />

            <ImportSuccess message={importNotice} />
            {notice && <p role="status" className="rounded-lg bg-success-soft p-3 text-sm text-success">{notice}</p>}

            <div id="importar-avaliacoes" hidden={!importOpen}>
                <ImportExcel onImported={handleImported} />
            </div>

            <SectionContent result={data.summary} onRetry={reload}>
                <CurrentMetrics summary={data.summary?.value} />
            </SectionContent>

            <WeightChart revision={revision} />

            <div className="space-y-3">
                <EvaluationDetails title="Análise corporal">
                    <SectionContent result={data.analysis} onRetry={reload}>
                        <BodyAnalysis analysis={data.analysis?.value} />
                    </SectionContent>
                </EvaluationDetails>
                <EvaluationDetails title="Histórico de avaliações" count={data.evaluations?.value?.length}>
                    <SectionContent result={data.evaluations} onRetry={reload}>
                        <EvaluationHistory
                            evaluations={data.evaluations?.value}
                            onEdit={id => setEditing({ id })}
                            onDelete={handleChange}
                        />
                    </SectionContent>
                </EvaluationDetails>
            </div>

            {editing && (
                <EvaluationDialog
                    key={editing.id ?? 'new'}
                    id={editing.id}
                    today={editing.today}
                    date={editing.date}
                    onChooseAnotherDate={editing.today ? () => setEditing({ date: '' }) : undefined}
                    onClose={() => setEditing(null)}
                    onSaved={message => {
                        updateUser(userId, { hasRecordedEvaluation: true });
                        handleChange(message);
                    }}
                />
            )}
        </div>
    );
}

function EvaluationDetails({ title, count, children }) {
    return (
        <details className="section-panel group p-0">
            <summary className="flex cursor-pointer list-none items-center gap-3 rounded-xl px-4 py-4 hover:bg-slate-800/30 sm:px-5">
                <span className="grow font-semibold text-white">{title}</span>
                {count != null && <span className="text-sm tabular-nums text-slate-400">{count}</span>}
                <ChevronRight size={18} aria-hidden="true" className="shrink-0 text-slate-400 group-open:rotate-90" />
            </summary>
            <div className="border-t border-slate-800 p-4 sm:p-5">{children}</div>
        </details>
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
