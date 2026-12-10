import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { CalendarDays, FileSpreadsheet } from 'lucide-react';
import { useAuth } from '../auth/useAuth';
import { useImportProgress } from '../auth/useImportProgress';
import CurrentWorkout from '../components/treinos/CurrentWorkout';
import WorkoutAdherence from '../components/treinos/WorkoutAdherence';
import ImportTraining from '../components/treinos/ImportTraining';
import PageHeading from '../components/layout/PageHeading';

export function ImportarFicha() {
    const navigate = useNavigate();
    const completeImport = useImportProgress();
    return (
        <div className="page-content">
            <PageHeading title="Importar minha ficha" description="Valide os exercícios da planilha antes de começar o treino." />
            <ImportTraining onImported={() => {
                if (!completeImport('workoutsImported')) navigate('/treinos', { replace: true, state: { imported: true } });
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
                        <a href="#historico" className="inline-flex items-center gap-2 rounded-lg bg-accent-soft px-3 py-2 text-sm font-medium text-accent hover:underline">
                            <CalendarDays size={16} aria-hidden="true" /> Ver histórico
                        </a>
                        <a href="#importar-treinos" className="inline-flex items-center gap-2 rounded-lg border border-slate-800 bg-slate-900 px-3 py-2 text-sm font-medium hover:bg-slate-800">
                            <FileSpreadsheet size={16} aria-hidden="true" /> Importar planilha
                        </a>
                    </div>
                )}
            />
            {location.state?.imported && <p role="status" className="text-success">Ficha importada com sucesso.</p>}
            {!user.workoutsImported && (
                <section className="section-panel space-y-2">
                    <h2 className="font-semibold">Ideias para montar sua ficha</h2>
                    <ul className="list-disc space-y-1 pl-5 text-sm text-slate-400">
                        <li>Musculação: organize os exercícios em treinos por grupo muscular, como membros superiores e inferiores.</li>
                        <li>Cardio: use caminhada ou bicicleta como opções para a sua ficha.</li>
                    </ul>
                    <a href="#importar-treinos" className="text-sm font-semibold text-accent underline">Baixar o modelo ou importar minha planilha</a>
                </section>
            )}
            <CurrentWorkout revision={workoutRevision} onSessionSaved={handleSessionSaved} />
            <WorkoutAdherence revision={activityRevision} />
            <ImportTraining onImported={() => { if (!completeImport('workoutsImported')) refreshWorkouts(); }} />
        </div>
    );
}
