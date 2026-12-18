import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, getApiError } from '../service/Api';
import { AuthContext } from './useAuth';

const anonymousSession = { status: 'anonymous' };

export function AuthProvider({ children }) {
    const navigate = useNavigate();
    const [session, setSession] = useState({ status: 'loading' });
    const [providers, setProviders] = useState({});
    const csrfToken = useRef(null);
    const version = useRef(0);

    const updateSession = useCallback((next, token = null) => {
        version.current += 1;
        csrfToken.current = token;
        setSession(next);
    }, []);

    const checkSession = useCallback(async (signal) => {
        const checkedVersion = version.current;
        try {
            const { data } = await api.get('/api/auth/me', { signal, skipSessionExpiry: true });
            if (!Number.isInteger(data?.id) || !data.csrfToken) throw new Error('Sessão inválida.');
            if (!signal?.aborted && checkedVersion === version.current) {
                const { csrfToken: token, ...user } = data;
                updateSession({ status: 'authenticated', user }, token);
                return true;
            }
        } catch (error) {
            if (signal?.aborted || checkedVersion !== version.current) return;
            updateSession(error.response?.status === 401 ? anonymousSession : { status: 'error' });
            if (error.response?.status !== 401) throw error;
        }
    }, [updateSession]);

    useEffect(() => {
        const controller = new AbortController();
        const request = api.interceptors.request.use((config) => {
            config.sessionVersion = version.current;
            if (csrfToken.current && ['post', 'put', 'patch', 'delete'].includes(config.method)) {
                config.headers.set('X-CSRF-Token', csrfToken.current, false);
            }
            return config;
        });
        const response = api.interceptors.response.use(undefined, (error) => {
            if (error.response?.status === 401 && !error.config?.skipSessionExpiry
                && error.config?.sessionVersion === version.current) {
                updateSession(anonymousSession);
            }
            return Promise.reject(error);
        });
        Promise.resolve().then(() => {
            if (!controller.signal.aborted) return checkSession(controller.signal);
        }).catch(() => {});
        api.get('/api/auth/providers', { signal: controller.signal }).then(({ data }) => {
            if (!controller.signal.aborted) setProviders(data);
        }).catch(() => {});
        return () => {
            controller.abort();
            api.interceptors.request.eject(request);
            api.interceptors.response.eject(response);
        };
    }, [checkSession, updateSession]);

    async function submitCredentials(path, credentials) {
        const { data } = await api.get('/api/auth/csrf');
        await api.post(path, credentials, {
            headers: { 'X-CSRF-Token': data.csrfToken },
            skipSessionExpiry: true,
        });
    }

    async function login(credentials) {
        await submitCredentials('/api/auth/login', credentials);
        if (!(await checkSession())) throw new Error('Não foi possível abrir sua sessão.');
    }

    function register(credentials) {
        return submitCredentials('/api/auth/register', credentials);
    }

    function completeRegistration(details) {
        return submitCredentials('/api/auth/register/complete', details);
    }

    async function logout() {
        let token = csrfToken.current;
        updateSession({ status: 'signingOut' });
        navigate('/', { replace: true });

        let redirectUrl;
        try {
            if (session.status === 'logoutError') {
                const { data } = await api.get('/api/auth/csrf');
                token = data.csrfToken;
            }
            const { data } = await api.post('/api/auth/logout', null, {
                headers: { 'X-CSRF-Token': token },
                skipSessionExpiry: true,
            });
            redirectUrl = data?.redirectUrl;
        } catch (error) {
            if (error.response?.status !== 401) {
                updateSession({ status: 'logoutError', message: getApiError(error, 'Não foi possível encerrar a sessão.') });
                return;
            }
        }
        updateSession(anonymousSession);
        if (redirectUrl) window.location.assign(redirectUrl);
    }

    async function deleteAccount(confirmation) {
        await api.delete('/api/users/me', { data: { confirmation } });
        updateSession(anonymousSession);
        navigate('/', { replace: true });
    }

    function retry() {
        updateSession({ status: 'loading' });
        return checkSession().catch(() => {});
    }

    const updateUser = useCallback((userId, fields) => {
        setSession((current) => current.user?.id === userId
            ? { ...current, user: { ...current.user, ...fields } }
            : current);
    }, []);

    return <AuthContext.Provider value={{ ...session, providers, login, register, completeRegistration, logout, deleteAccount, retry, updateUser }}>{children}</AuthContext.Provider>;
}
