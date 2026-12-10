import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { api, getApiError } from '../service/Api';
import { useAuth } from './useAuth';

const messages = new Map([
    ['falha', 'O login com Google foi interrompido. Tente novamente.'],
    ['email-nao-verificado', 'Confirme seu e-mail no Google antes de continuar.'],
    ['convite', 'Use a conta Google que recebeu o convite para o piloto.'],
    ['conta-existente', 'Este e-mail já tem uma conta no Fitness Analytics. Entre pelo método que já usa e selecione Vincular Google em Meu perfil.'],
    ['email-diferente', 'Selecione no Google o mesmo e-mail do seu perfil.'],
    ['vinculo', 'Não foi possível vincular essa conta Google. Verifique se ela já está vinculada a outro perfil.'],
    ['vinculado', 'Conta Google vinculada. Você já pode entrar com ela.'],
]);

export function GoogleFeedback() {
    const { search } = useLocation();
    const code = new URLSearchParams(search).get('google');
    const message = messages.get(code);
    return message ? <p className="text-sm text-slate-400" role={code === 'vinculado' ? 'status' : 'alert'}>{message}</p> : null;
}

function useRedirectPending() {
    const [pending, setPending] = useState(false);
    useEffect(() => {
        function restore(event) {
            if (event.persisted) setPending(false);
        }
        window.addEventListener('pageshow', restore);
        return () => window.removeEventListener('pageshow', restore);
    }, []);
    return [pending, setPending];
}

const buttonClass = 'inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-700 px-4 py-2 font-semibold hover:bg-slate-800 disabled:opacity-60';

export function GoogleSignIn({ returnTo = '/dashboard' }) {
    const { providers } = useAuth();
    const [pending, setPending] = useRedirectPending();
    if (!providers?.googleLoginAvailable) return null;

    function handleClick(event) {
        if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        if (pending) event.preventDefault();
        else setPending(true);
    }

    return (
        <a href={api.getUri({ url: '/api/auth/google/login', params: { returnUrl: returnTo } })}
            className={buttonClass} onClick={handleClick} aria-busy={pending} aria-disabled={pending}>
            {pending ? 'Redirecionando ao Google…' : 'Entrar com Google'}
        </a>
    );
}

export function GoogleLink() {
    const { providers, user } = useAuth();
    const [pending, setPending] = useRedirectPending();
    const [error, setError] = useState('');
    if (!providers?.googleLoginAvailable) return null;

    async function beginLink(event) {
        event.preventDefault();
        const form = event.currentTarget;
        if (pending) return;
        setError('');
        setPending(true);
        try {
            const { data } = await api.get('/api/auth/csrf');
            form.elements.namedItem('__RequestVerificationToken').value = data.csrfToken;
            form.submit();
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível iniciar o vínculo com o Google.'));
            setPending(false);
        }
    }

    return (
        <section className="section-panel max-w-xl space-y-3" aria-labelledby="google-perfil">
            <h2 id="google-perfil" className="text-lg font-semibold">Conta Google</h2>
            {user?.googleLinked
                ? <p className="text-sm text-slate-400">Vinculada ao seu perfil.</p>
                : (
                    <form method="post" action={api.getUri({ url: '/api/auth/google/link' })} onSubmit={beginLink} className="space-y-3">
                        <input type="hidden" name="__RequestVerificationToken" />
                        <p className="text-sm text-slate-400">Use uma conta Google com o mesmo e-mail deste perfil.</p>
                        <button className={buttonClass} type="submit" disabled={pending}>
                            {pending ? 'Redirecionando ao Google…' : 'Vincular Google'}
                        </button>
                    </form>
                )}
            {error && <p role="alert" className="text-sm text-slate-400">{error}</p>}
        </section>
    );
}
