import { Navigate, Outlet, useLocation } from 'react-router-dom';
import MainLayout from '../components/layout/MainLayout';
import { useAuth } from './useAuth';

export default function ProtectedRoute({ guestsOnly = false, adultConfirmation = false }) {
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

    if (auth.status === 'authenticated' && guestsOnly) {
        return <Navigate replace to={location.state?.from || '/dashboard'} />;
    }

    if (!guestsOnly && auth.status === 'anonymous') {
        return <Navigate replace to="/login" state={{ from: location.pathname + location.search + location.hash }} />;
    }

    const from = location.pathname + location.search + location.hash;
    if (adultConfirmation && auth.user?.adultConfirmed) {
        return <Navigate replace to={location.state?.from || '/dashboard'} />;
    }
    if (!guestsOnly && !adultConfirmation && !auth.user?.adultConfirmed) {
        return <Navigate replace to="/confirmar-idade" state={{ from }} />;
    }

    return <MainLayout showNavigation={!guestsOnly && !adultConfirmation}><Outlet /></MainLayout>;
}
