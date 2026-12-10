import { useRef, useState } from 'react';
import { ArrowRight, Dumbbell, FileSpreadsheet } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/useAuth';
import { GoogleFeedback, GoogleSignIn } from '../auth/GoogleAccess';
import ExerciseLog from '../components/treinos/ExerciseLog';
import { initialLogs, readActivity } from '../components/treinos/workoutLog';

const exercises = [
    { id: 1, exerciseId: 1, type: 'Strength', name: 'Remada baixa', targetSets: 2, targetReps: '10', restSeconds: 60 },
    { id: 2, exerciseId: 2, type: 'Strength', name: 'Puxada frontal', targetSets: 2, targetReps: '12', restSeconds: 60 },
];
const primary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-xl bg-accent-fill px-4 py-2 font-semibold text-on-accent hover:bg-accent-hover disabled:opacity-40';
const secondary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-xl border border-slate-700 px-4 py-2 font-semibold hover:bg-slate-800';

export default function Inicio() {
    const { status, message, logout, providers } = useAuth();
    const [session, setSession] = useState(0);
    const [logs, setLogs] = useState(() => initialLogs(exercises, []));
    const [history, setHistory] = useState({});
    const heading = useRef(null);
    const hasSets = Object.values(logs).some((rows) => rows.some((row) => row.done));

    function showSession(number) {
        setSession(number);
        requestAnimationFrame(() => heading.current?.focus());
    }

    function updateRows(id, update) {
        setLogs((current) => ({ ...current, [id]: update(current[id]) }));
    }

    function edit(id, index, values) {
        updateRows(id, (rows) => rows.map((row, i) => i === index ? { ...row, ...values } : row));
    }

    function nextSession() {
        const nextHistory = { ...history };
        for (const exercise of exercises) {
            const sets = logs[exercise.id].flatMap((row, i) => row.done ? [readActivity(exercise, row, i)] : []);
            if (sets.length) nextHistory[exercise.id] = sets;
        }
        setHistory(nextHistory);
        setLogs(initialLogs(exercises, []));
        showSession(session + 1);
    }

    return (
        <div className="page-content">
            <section className="section-panel grid items-center gap-8 sm:p-8 xl:grid-cols-[1.1fr_1fr] xl:p-10">
                <div>
                    <h1 className="max-w-xl text-4xl font-semibold leading-tight tracking-tight sm:text-5xl">Acompanhe sua alimentação e seus treinos</h1>
                    <p className="my-5 max-w-lg text-slate-400">Planeje refeições, acompanhe calorias e proteína e registre as cargas dos treinos. Veja a evolução do seu peso e os treinos concluídos na visão geral.</p>
                    <GoogleFeedback />
                    {status === 'signingOut' ? (
                        <p role="status" className="text-sm text-slate-400">Encerrando sessão…</p>
                    ) : status === 'logoutError' ? (
                        <div className="space-y-3">
                            <p role="alert" className="text-sm text-slate-400">{message}</p>
                            <button type="button" className={primary} onClick={logout}>Tentar sair novamente</button>
                        </div>
                    ) : status === 'authenticated' ? (
                        <Link className={primary} to="/dashboard">Abrir visão geral <ArrowRight size={16} aria-hidden="true" /></Link>
                    ) : (
                        <div className="mt-3 flex flex-wrap gap-3">
                            {!providers?.pilot && <>
                                <Link className={primary} to="/login">Entrar <ArrowRight size={16} aria-hidden="true" /></Link>
                                <Link className={secondary} to="/register">Criar conta</Link>
                            </>}
                            <GoogleSignIn />
                        </div>
                    )}
                </div>
                <div className="overflow-hidden rounded-2xl border border-slate-800 bg-slate-950">
                    <div className="flex items-center gap-3 border-b border-slate-800 bg-accent-soft p-4 text-accent">
                        <FileSpreadsheet size={24} aria-hidden="true" />
                        <div><h2 className="font-semibold">Ficha de exemplo</h2><p className="text-sm">Treino A · Costas</p></div>
                    </div>
                    <table className="w-full text-left text-sm">
                        <thead className="text-slate-400"><tr>{['Exercício', 'Séries', 'Repetições'].map((label) => <th key={label} scope="col" className="px-3 py-3">{label}</th>)}</tr></thead>
                        <tbody>{exercises.map((exercise) => <tr key={exercise.id} className="border-t border-slate-800"><th scope="row" className="px-3 py-3 font-medium">{exercise.name}</th><td className="px-3">{exercise.targetSets}</td><td className="px-3">{exercise.targetReps}</td></tr>)}</tbody>
                    </table>
                    <button type="button" onClick={() => showSession(session || 1)}
                        className="m-3 min-h-11 rounded-lg px-3 text-sm font-semibold text-accent underline underline-offset-4">
                        Testar ficha de exemplo
                    </button>
                </div>
            </section>
            {session > 0 && (
                <section aria-labelledby="demo-title" className="section-panel mx-auto max-w-3xl space-y-4">
                    <div className="flex items-center gap-3">
                        <Dumbbell size={24} className="text-accent" aria-hidden="true" />
                        <div>
                            <p className="text-sm text-slate-400">Ficha de exemplo · Sessão {session}</p>
                            <h2 id="demo-title" tabIndex={-1} ref={heading} className="scroll-mt-24 text-2xl font-semibold">Treino A · Costas</h2>
                        </div>
                    </div>
                    <p className="text-sm text-slate-400">{session === 1
                        ? 'Informe a carga e as repetições de uma série. Conclua a série para ver o registro na próxima sessão de exemplo.'
                        : 'As séries começam zeradas. Consulte a última carga nos exercícios que você registrou.'}</p>
                    {exercises.map((exercise, i) => (
                        <ExerciseLog key={`${session}/${exercise.id}`} exercise={{ ...exercise, lastSets: history[exercise.id] }}
                            rows={logs[exercise.id]} initiallyOpen={i === 0}
                            onEdit={(index, values) => edit(exercise.id, index, values)}
                            onToggle={(index) => edit(exercise.id, index, { done: !logs[exercise.id][index].done })}
                            onUpdate={(update) => updateRows(exercise.id, update)} />
                    ))}
                    <div className="flex flex-wrap gap-3">
                        <button type="button" disabled={!hasSets} className={secondary} onClick={nextSession}>Ver próxima sessão <ArrowRight size={16} /></button>
                        {status === 'authenticated' && <Link to="/treinos/importar" className={primary}>Importar minha ficha</Link>}
                    </div>
                </section>
            )}
        </div>
    );
}
