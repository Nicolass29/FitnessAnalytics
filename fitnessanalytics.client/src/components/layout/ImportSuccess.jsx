import { useEffect, useRef } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/useAuth';

export default function ImportSuccess({ message }) {
    const notice = useRef(null);
    const { user } = useAuth();
    const hasPendingSteps = !user.onboardingCompleted || !user.hasRecordedEvaluation || !user.hasActiveDiet || !user.workoutsImported;
    useEffect(() => {
        if (message) notice.current?.focus();
    }, [message]);

    if (!message) return null;

    return (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-success-soft p-4 text-sm text-success">
            <p ref={notice} tabIndex={-1} role="status" className="scroll-mt-24">{message}</p>
            <Link to="/dashboard" className="font-semibold underline underline-offset-4">
                {hasPendingSteps ? 'Ver próximos passos' : 'Ir para a visão geral'}
            </Link>
        </div>
    );
}