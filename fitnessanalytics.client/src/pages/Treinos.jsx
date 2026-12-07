import { useState } from 'react';
import CurrentWorkout from '../components/treinos/CurrentWorkout';
import WorkoutAdherence from '../components/treinos/WorkoutAdherence';
import ImportTraining from '../components/treinos/ImportTraining';

export default function Treinos() {
    const [workoutRevision, setWorkoutRevision] = useState(0);
    const [activityRevision, setActivityRevision] = useState(0);

    const refreshWorkouts = () => setWorkoutRevision((revision) => revision + 1);

    function handleSessionSaved() {
        refreshWorkouts();
        setActivityRevision((revision) => revision + 1);
    }

    return (
        <div className="min-h-full space-y-8 bg-slate-950 p-8">

            <div>
                <h1 className="text-2xl font-bold text-white">
                    Treino
                </h1>

                <p className="mt-1 text-sm text-slate-400">
                    Acompanhe sua tabela de treino.
                </p>
            </div>

            <CurrentWorkout revision={workoutRevision} onSessionSaved={handleSessionSaved} />
            <WorkoutAdherence revision={activityRevision} />
            <ImportTraining onImported={refreshWorkouts} />
        </div>
    );
}
