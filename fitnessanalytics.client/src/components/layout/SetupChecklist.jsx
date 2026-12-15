import { CheckCircle2, Circle } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/useAuth';

export default function SetupChecklist({ noDiet }) {
    const { user } = useAuth();
    const steps = [
        { title: 'Completar perfil', to: '/perfil', done: user.onboardingCompleted },
        { title: 'Registrar ou importar medidas', to: '/peso', done: user.hasRecordedEvaluation },
        { title: 'Configurar alimentação', to: '/alimentacao#configurar-dieta', done: user.hasActiveDiet && !noDiet },
        { title: 'Importar treino', to: '/treinos/importar', done: user.workoutsImported }
    ];
    const nextStep = steps.find(step => !step.done);
    if (!nextStep) return null;

    return (
        <section className="section-panel space-y-4" aria-labelledby="setup-title">
            <div className="flex flex-wrap items-center justify-between gap-3">
                <div>
                    <h2 id="setup-title" className="text-lg font-semibold">Primeiros passos</h2>
                    <p className="mt-1 text-sm text-slate-400">
                        {user.onboardingCompleted
                            ? 'Escolha o que quer configurar agora. Você pode voltar depois.'
                            : 'Escolha por onde começar. Você pode preencher o perfil e importar arquivos quando precisar.'}
                    </p>
                </div>
                <Link to={nextStep.to} className="button-primary">{nextStep.title}</Link>
            </div>
            <ul className="grid gap-2 sm:grid-cols-2">
                {steps.map(step => {
                    const Icon = step.done ? CheckCircle2 : Circle;
                    return (
                        <li key={step.title} className="flex min-w-0 items-center gap-2.5 px-2 py-1.5 text-sm">
                            <Icon size={17} aria-hidden="true" className={step.done ? 'shrink-0 text-success' : 'shrink-0 text-slate-400'} />
                            <span className="sr-only">{step.done ? 'Concluído. ' : 'Pendente. '}</span>
                            {step === nextStep || step.done ? (
                                <span>{step.title}</span>
                            ) : (
                                <Link to={step.to} className="text-accent underline underline-offset-4">{step.title}</Link>
                            )}
                        </li>
                    );
                })}
            </ul>
        </section>
    );
}