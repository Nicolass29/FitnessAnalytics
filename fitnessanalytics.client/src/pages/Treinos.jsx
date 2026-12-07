import { useState } from 'react';
import { CalendarDays, FileSpreadsheet } from 'lucide-react';
import CurrentWorkout from '../components/treinos/CurrentWorkout';
import WorkoutAdherence from '../components/treinos/WorkoutAdherence';
import ImportTraining from '../components/treinos/ImportTraining';
import PageHeading from '../components/layout/PageHeading';

export default function Treinos() {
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
                title="Treinos"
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
            <CurrentWorkout revision={workoutRevision} onSessionSaved={handleSessionSaved} />
            <WorkoutAdherence revision={activityRevision} />
            <ImportTraining onImported={refreshWorkouts} />
        </div>
    );
}
