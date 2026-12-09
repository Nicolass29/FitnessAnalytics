import { useEffect, useState } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { api } from '../../service/Api';
import MainLayout from './MainLayout';

export default function PrivateLayout() {
    const location = useLocation();
    const [session, setSession] = useState(null);
    const [attempt, setAttempt] = useState(0);
    const [failed, setFailed] = useState(false);

    useEffect(() => {
        const controller = new AbortController();
        const interceptor = api.interceptors.response.use(undefined, (error) => {
            if (error.response?.status === 401) setSession({ authenticated: false, loginAvailable: true });
            return Promise.reject(error);
        });
        api.get('/api/auth/session', { signal: controller.signal }).then(({ data }) => {
            if (controller.signal.aborted) return;
            if (typeof data.authenticated !== 'boolean') throw new Error('Sessão inválida');
            if (data.authenticated) {
                for (const method of ['post', 'put', 'patch', 'delete']) {
                    api.defaults.headers[method]['X-CSRF-Token'] = data.csrfToken;
                }
            }
            setSession(data);
        }).catch(() => { if (!controller.signal.aborted) setFailed(true); });
        return () => {
            controller.abort();
            api.interceptors.response.eject(interceptor);
            for (const method of ['post', 'put', 'patch', 'delete']) delete api.defaults.headers[method]['X-CSRF-Token'];
        };
    }, [attempt]);

    if (session?.authenticated) {
        return <MainLayout csrfToken={session.csrfToken}>{location.pathname === '/entrar' ? <Navigate replace to="/treinos" /> : <Outlet />}</MainLayout>;
    }
    const error = new URLSearchParams(location.search).get('erro');
    const returnUrl = location.pathname === '/entrar' ? '/treinos' : location.pathname + location.search + location.hash;
    return (
        <MainLayout>
            <div className="page-content">
                <section className="section-panel mx-auto max-w-xl space-y-4">
                    <h1 className="text-2xl font-semibold">Entrar no Fitness Analytics</h1>
                    {failed ? (
                        <>
                            <p role="alert">Não foi possível consultar sua sessão.</p>
                            <button type="button" className="font-semibold text-accent underline"
                                onClick={() => { setFailed(false); setAttempt((value) => value + 1); }}>Tentar novamente</button>
                        </>
                    ) : !session ? <p role="status">Consultando sua sessão…</p> : !session.loginAvailable ? (
                        <p role="status">O login ainda precisa ser configurado pelo administrador. A ficha de exemplo está disponível na página inicial.</p>
                    ) : (
                        <>
                            {error && <p role="alert" className="text-red-400">{error === 'cadastro'
                                ? 'Confirme seu e-mail no provedor. Se já tinha um perfil com este endereço, solicite ao administrador o vínculo da conta.'
                                : 'O login foi interrompido. Você pode tentar novamente.'}</p>}
                            <p>Acesse sua conta para abrir sua ficha e seu histórico.</p>
                            <a href={'/api/auth/login?returnUrl=' + encodeURIComponent(returnUrl)}
                                className="inline-flex min-h-11 items-center rounded-xl bg-accent-fill px-4 font-semibold text-on-accent">Entrar ou criar conta</a>
                        </>
                    )}
                </section>
            </div>
        </MainLayout>
    );
}
