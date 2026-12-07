import { useState } from 'react';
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
            <PageHeading title="Treinos" description="Registre séries e cardio e consulte os treinos concluídos na semana." />
            <CurrentWorkout revision={workoutRevision} onSessionSaved={handleSessionSaved} />
            <WorkoutAdherence revision={activityRevision} />
            <ImportTraining onImported={refreshWorkouts} />
        </div>
    );
}
