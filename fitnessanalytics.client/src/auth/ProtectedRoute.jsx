import { Navigate, Outlet, useLocation } from 'react-router-dom';
import MainLayout from '../components/layout/MainLayout';
import { useAuth } from './useAuth';
import { getSetupDestination } from './setupDestination';

export default function ProtectedRoute({ guestsOnly = false }) {
    const auth = useAuth();
    const location = useLocation();

    if (auth.status === 'signingOut' || auth.status === 'logoutError') {
        return <Navigate replace to="/" />;
    }

    if (auth.status === 'loading' || auth.status === 'error') {
        return (
            <MainLayout>
                <div className="page-content">
                    <section className="section-panel mx-auto max-w-xl space-y-3">
                        {auth.status === 'loading' ? <p role="status">Consultando sua sessão…</p> : (
                            <>
                                <p role="alert">Não foi possível consultar sua sessão.</p>
                                <button type="button" className="font-semibold text-accent underline" onClick={auth.retry}>Tentar novamente</button>
                            </>
                        )}
                    </section>
                </div>
            </MainLayout>
        );
    }

    if (auth.status === 'authenticated') {
        const pending = getSetupDestination(auth.user);
        if (guestsOnly) return <Navigate replace to={pending ?? (location.state?.from || '/dashboard')} />;
        if (location.pathname === '/dashboard' && pending) return <Navigate replace to={pending} />;
    }

    if (!guestsOnly && auth.status === 'anonymous') {
        return <Navigate replace to="/login" state={{ from: location.pathname + location.search + location.hash }} />;
    }

    return <MainLayout showNavigation={!guestsOnly}><Outlet /></MainLayout>;
}
