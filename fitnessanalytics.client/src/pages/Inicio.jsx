import { useRef, useState } from 'react';
import { ArrowRight, Check, Dumbbell, RotateCcw, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/useAuth';
import { GoogleFeedback, GoogleSignIn } from '../auth/GoogleAccess';
import { readActivity, strengthFields } from '../components/treinos/workoutLog';
import workoutPhoto from '../assets/remada-baixa.webp';
import './Inicio.css';

const exercises = [
    { exerciseId: 1, type: 'Strength', name: 'Remada baixa', targetSets: 2, targetReps: 10 },
    { exerciseId: 2, type: 'Strength', name: 'Puxada frontal', targetSets: 2, targetReps: 12 },
];
const demoExercise = exercises[0];
const numberFormat = new Intl.NumberFormat('pt-BR');
const primary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-xl bg-accent-fill px-4 py-2 font-semibold text-on-accent hover:bg-accent-hover disabled:opacity-40';
const secondary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-xl border border-slate-700 px-4 py-2 font-semibold hover:bg-slate-800';
const demoAction = `${primary} inicio-demo-action w-full text-balance`;

function WorkoutDemo({ startLabel, children }) {
    const [step, setStep] = useState('preview');
    const [recordedSet, setRecordedSet] = useState(null);
    const [error, setError] = useState('');
    const heading = useRef(null);
    const start = useRef(null);
    const advance = useRef(null);
    const errorMessage = useRef(null);
    const isPreview = step === 'preview';
    const isResult = step === 'result';

    function showStep(nextStep) {
        setStep(nextStep);
        const focusTarget = nextStep === 'preview' ? start : heading;
        requestAnimationFrame(() => focusTarget.current?.focus());
    }

    function clearSet() {
        setRecordedSet(null);
        setError('');
    }

    function reset(nextStep) {
        clearSet();
        showStep(nextStep);
    }

    function recordSet(event) {
        event.preventDefault();
        const values = Object.fromEntries(new FormData(event.currentTarget));
        try {
            setRecordedSet(readActivity(demoExercise, values, 0));
            setError('');
            requestAnimationFrame(() => advance.current?.focus());
        } catch (validationError) {
            setError(validationError.message);
            requestAnimationFrame(() => errorMessage.current?.focus());
        }
    }

    return (
        <section className="inicio-preview" aria-labelledby="preview-title">
            <img className="inicio-preview-photo" src={workoutPhoto} width={1320} height={440} alt="" fetchPriority="high" />
            <div className="inicio-preview-body">
                <div className="inicio-preview-heading">
                    {isPreview && <span className="inicio-workout-icon"><Dumbbell size={22} aria-hidden="true" /></span>}
                    <div className="min-w-0 flex-1">
                        <p className="text-sm font-medium text-slate-400">{isPreview ? 'Ficha de exemplo' : `Etapa ${isResult ? 2 : 1} de 2`}</p>
                        <h2 id="preview-title" ref={heading} tabIndex={-1} className="scroll-mt-24 text-balance text-xl font-bold leading-tight sm:text-2xl">
                            {isPreview ? 'Treino A · Costas' : isResult ? 'No próximo treino' : 'Registre uma série'}
                        </h2>
                    </div>
                    {!isPreview && (
                        <button type="button" onClick={() => reset('preview')} aria-label="Fechar demonstração"
                            className="grid size-11 shrink-0 place-items-center rounded-xl text-slate-400 hover:bg-slate-800 hover:text-white">
                            <X size={18} aria-hidden="true" />
                        </button>
                    )}
                </div>

                {isPreview ? (
                    <div className="inicio-demo-stage">
                        <table className="inicio-preview-table" aria-labelledby="preview-title">
                            <thead>
                                <tr>
                                    <th scope="col">Exercício</th>
                                    <th scope="col">Séries</th>
                                    <th scope="col">Repetições</th>
                                </tr>
                            </thead>
                            <tbody>
                                {exercises.map((exercise) => (
                                    <tr key={exercise.exerciseId}>
                                        <th scope="row">{exercise.name}</th>
                                        <td>{exercise.targetSets}</td>
                                        <td>{exercise.targetReps}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                        <button type="button" ref={start} className={demoAction} onClick={() => showStep('record')}>
                            {startLabel} <ArrowRight size={16} aria-hidden="true" />
                        </button>
                    </div>
                ) : isResult ? (
                    <div className="inicio-demo-stage">
                        <p className="text-pretty text-sm text-slate-400">Consulte o que você registrou antes de preencher a próxima série.</p>
                        <dl className="inicio-demo-summary tabular-nums">
                            <dt className="text-sm font-medium text-slate-400">Última série · {demoExercise.name}</dt>
                            <dd className="text-lg font-bold">
                                {numberFormat.format(recordedSet.weightKg)}&nbsp;kg × {numberFormat.format(recordedSet.reps)}&nbsp;{recordedSet.reps === 1 ? 'repetição' : 'repetições'}
                            </dd>
                        </dl>
                        <button type="button" className={demoAction} onClick={() => reset('record')}>
                            <RotateCcw size={16} aria-hidden="true" /> Testar de novo
                        </button>
                    </div>
                ) : (
                    <form className="inicio-demo-stage" autoComplete="off" onSubmit={recordSet} onInput={clearSet}>
                        <p className="text-pretty text-sm text-slate-400">Informe a carga e as repetições da {demoExercise.name.toLocaleLowerCase('pt-BR')}.</p>
                        <div className="grid grid-cols-2 gap-3">
                            {strengthFields.map((field) => (
                                <label className="grid min-w-0 gap-1 text-sm font-medium text-slate-400" key={field.name}>
                                    {field.label}
                                    <input name={field.name} inputMode={field.positiveInteger ? 'numeric' : 'decimal'} required
                                        className="inicio-demo-input" aria-describedby={error ? 'inicio-demo-error' : undefined} />
                                </label>
                            ))}
                        </div>
                        {error && <p id="inicio-demo-error" ref={errorMessage} tabIndex={-1} className="scroll-mt-24 text-sm text-red-400" role="alert">{error}</p>}
                        {recordedSet ? (
                            <>
                                <p className="flex items-center gap-2 text-sm font-medium text-success" role="status">
                                    <Check size={16} aria-hidden="true" /> Série concluída
                                </p>
                                <button type="button" ref={advance} className={demoAction} onClick={() => showStep('result')}>
                                    Ver como fica no próximo treino <ArrowRight size={16} className="shrink-0" aria-hidden="true" />
                                </button>
                            </>
                        ) : <button type="submit" className={demoAction}>Concluir série</button>}
                    </form>
                )}
            </div>
            {children && <div className={`inicio-demo-import${isPreview ? ' invisible' : ''}`}>{children}</div>}
        </section>
    );
}

export default function Inicio() {
    const { status, message, logout, providers } = useAuth();
    const isAuthenticated = status === 'authenticated';

    return (
        <div className="page-content inicio">
            <section className="inicio-hero" aria-labelledby="inicio-title">
                <div className="inicio-intro">
                    <h1 id="inicio-title" className="inicio-title">Acompanhe sua alimentação e seus treinos</h1>
                    <p className="inicio-description">Planeje refeições, acompanhe calorias e proteína e registre as cargas dos treinos. Veja a evolução do seu peso e os treinos concluídos na visão geral.</p>
                    <GoogleFeedback />
                    {status === 'signingOut' ? (
                        <p role="status" className="text-sm text-slate-400">Encerrando sessão…</p>
                    ) : status === 'logoutError' ? (
                        <div className="space-y-3">
                            <p role="alert" className="text-sm text-slate-400">{message}</p>
                            <button type="button" className={primary} onClick={logout}>Tentar sair novamente</button>
                        </div>
                    ) : isAuthenticated ? (
                        <Link className={primary} to="/dashboard">Abrir visão geral <ArrowRight size={16} aria-hidden="true" /></Link>
                    ) : (
                        <div className="flex flex-wrap gap-3">
                            {!providers?.pilot && <>
                                <Link className={primary} to="/login">Entrar <ArrowRight size={16} aria-hidden="true" /></Link>
                                <Link className={secondary} to="/register">Criar conta</Link>
                            </>}
                            <GoogleSignIn />
                        </div>
                    )}
                </div>
                <WorkoutDemo startLabel={isAuthenticated ? 'Testar ficha de exemplo' : 'Testar ficha sem cadastro'}>
                    {isAuthenticated && <Link to="/treinos/importar" className={secondary}>Importar minha ficha</Link>}
                </WorkoutDemo>
            </section>
        </div>
    );
}
