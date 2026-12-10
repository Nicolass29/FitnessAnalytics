import { useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from './useAuth';
import { getSetupDestination } from './setupDestination';

export function useImportProgress() {
    const { user, updateUser } = useAuth();
    const { pathname } = useLocation();
    const navigate = useNavigate();

    return function completeImport(field) {
        const progress = { ...user, [field]: true };
        updateUser(user.id, { [field]: true });

        const needsMeasurements = field === 'workoutsImported' && !progress.measurementsImported;
        if (user[field] && !needsMeasurements) return false;

        const needsWorkoutAfterDiet = field === 'hasActiveDiet' && !progress.workoutsImported;
        const next = needsWorkoutAfterDiet ? '/treinos' : getSetupDestination(progress) ?? '/dashboard';
        if (next === pathname) return false;

        navigate(next, { replace: true });
        return true;
    };
}
