import { useAuth } from './useAuth';

export function useImportProgress() {
    const { user, updateUser } = useAuth();

    return function completeImport(field) {
        const progress = { [field]: true };
        if (field === 'measurementsImported') progress.hasRecordedEvaluation = true;
        updateUser(user.id, progress);
    };
}