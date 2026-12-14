import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { CalendarDays, FileSpreadsheet } from 'lucide-react';
import { useAuth } from '../auth/useAuth';
import { useImportProgress } from '../auth/useImportProgress';
import CurrentWorkout from '../components/treinos/CurrentWorkout';
import WorkoutAdherence from '../components/treinos/WorkoutAdherence';
import ImportTraining from '../components/treinos/ImportTraining';
import PageHeading from '../components/layout/PageHeading';
import ImportSuccess from '../components/layout/ImportSuccess';

export function ImportarFicha() {
    const navigate = useNavigate();
    const completeImport = useImportProgress();
    return (
        <div className="page-content">
            <PageHeading title="Importar minha ficha" description="Valide os exercícios do arquivo antes de começar o treino." />
            <ImportTraining onImported={message => {
                completeImport('workoutsImported');
                navigate('/treinos', { replace: true, state: { importNotice: message } });
            }} />
            <Link to="/treinos" className="inline-block font-semibold text-accent underline">Voltar ao treino de hoje</Link>
        </div>
    );
}

export default function Treinos() {
    const { user } = useAuth();
    const completeImport = useImportProgress();
    const location = useLocation();
    const [workoutRevision, setWorkoutRevision] = useState(0);
    const [activityRevision, setActivityRevision] = useState(0);
    const [importNotice, setImportNotice] = useState(location.state?.importNotice);

    const refreshWorkouts = () => setWorkoutRevision((revision) => revision + 1);

    function handleSessionSaved() {
        refreshWorkouts();
        setActivityRevision((revision) => revision + 1);
    }

    return (
        <div className="page-content">
            <PageHeading
                title="Treino de hoje"
                description="Registre o treino de hoje e acompanhe seu progresso na sequência."
                actions={(
                    <div className="flex flex-wrap gap-2">
                        <a href="#historico" className="button-tonal">
                            <CalendarDays size={16} aria-hidden="true" /> Ver histórico
                        </a>
                        <a href="#importar-treinos" className="button-secondary bg-slate-900">
                            <FileSpreadsheet size={16} aria-hidden="true" /> Importar treino
                        </a>
                    </div>
                )}
            />
            <ImportSuccess message={importNotice} />
            {!user.workoutsImported && (
                <section className="section-panel space-y-2">
                    <h2 className="font-semibold">Ideias para montar sua ficha</h2>
                    <ul className="list-disc space-y-1 pl-5 text-sm text-slate-400">
                        <li>Musculação: organize os exercícios em treinos por grupo muscular, como membros superiores e inferiores.</li>
                        <li>Cardio: use caminhada ou bicicleta como opções para a sua ficha.</li>
                    </ul>
                    <a href="#importar-treinos" className="text-sm font-semibold text-accent underline">Baixar o modelo ou importar meu treino</a>
                </section>
            )}
            <CurrentWorkout revision={workoutRevision} onSessionSaved={handleSessionSaved} />
            <WorkoutAdherence revision={activityRevision} />
            <ImportTraining onImported={message => {
                completeImport('workoutsImported');
                setImportNotice(message);
                handleSessionSaved();
            }} />
        </div>
    );
}
