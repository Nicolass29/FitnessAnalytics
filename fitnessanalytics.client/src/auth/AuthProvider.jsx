import { useCallback, useEffect, useRef, useState } from 'react';
import { api } from '../service/Api';
import { AuthContext } from './useAuth';

const anonymousSession = { status: 'anonymous' };

export function AuthProvider({ children }) {
    const [session, setSession] = useState({ status: 'loading' });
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

    async function logout() {
        let redirectUrl;
        try {
            const { data } = await api.post('/api/auth/logout');
            redirectUrl = data?.redirectUrl;
        } catch (error) {
            if (error.response?.status !== 401) throw error;
        }
        updateSession(anonymousSession);
        if (redirectUrl) window.location.assign(redirectUrl);
    }

    function retry() {
        updateSession({ status: 'loading' });
        return checkSession().catch(() => {});
    }

    return <AuthContext.Provider value={{ ...session, login, register, logout, retry }}>{children}</AuthContext.Provider>;
}
