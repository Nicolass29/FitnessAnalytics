import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { api, getApiError } from '../service/Api';
import { GoogleFeedback, GoogleSignIn } from './GoogleAccess';
import { useAuth } from './useAuth';

const fieldClass = 'mt-1 min-h-11 w-full rounded-xl border border-slate-600 bg-transparent px-3 py-2';
const passwordPattern = '(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^A-Za-z0-9]).+';
const passwordRules = 'Use de 12 a 128 caracteres, incluindo maiúscula, minúscula, número e símbolo.';

export default function AuthForm({ registration = false }) {
    const { login, register, providers } = useAuth();
    const location = useLocation();
    const navigate = useNavigate();
    const [submitting, setSubmitting] = useState(false);
    const [error, setError] = useState('');
    const externalError = new URLSearchParams(location.search).get('erro');
    const { from, email: registeredEmail } = location.state ?? {};
    const title = registration ? 'Criar conta' : 'Entrar';

    if (providers?.pilot) {
        return (
            <div className="page-content">
                <section className="section-panel mx-auto max-w-md space-y-5" aria-labelledby="auth-title">
                    <h1 id="auth-title" className="text-2xl font-semibold">Entrar no piloto</h1>
                    <p>Use a conta Google que recebeu o convite.</p>
                    <GoogleFeedback />
                    <GoogleSignIn returnTo={from} />
                </section>
            </div>
        );
    }

    async function handleSubmit(event) {
        event.preventDefault();
        if (submitting) return;
        const fields = new FormData(event.currentTarget);
        const email = fields.get('email').trim();
        const password = fields.get('password');
        const name = registration ? fields.get('name').trim() : '';

        if (registration && (!name || password !== fields.get('confirmation'))) {
            setError(name ? 'As senhas precisam ser iguais.' : 'Informe seu nome.');
            return;
        }

        setError('');
        setSubmitting(true);
        try {
            if (registration) {
                await register({ name, email, password });
                navigate('/login', { replace: true, state: { from, email } });
            } else {
                await login({ email, password });
            }
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível concluir a solicitação. Tente novamente.'));
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <div className="page-content">
            <section className="section-panel mx-auto max-w-md space-y-5" aria-labelledby="auth-title">
                <h1 id="auth-title" className="text-2xl font-semibold">{title}</h1>
                <GoogleFeedback />
                {!registration && <GoogleSignIn returnTo={from} />}
                {registeredEmail && <p role="status">Conta criada. Entre com seu e-mail e senha.</p>}
                {(error || externalError) && (
                    <p role="alert" className="font-medium">
                        {error || (externalError === 'cadastro'
                            ? 'Confirme seu e-mail no Auth0. Se já possui um perfil, peça ao administrador para verificar o vínculo.'
                            : 'O acesso pelo Auth0 foi interrompido. Tente novamente.')}
                    </p>
                )}
                <form onSubmit={handleSubmit} aria-busy={submitting}>
                    <fieldset disabled={submitting} className="space-y-4">
                        {registration && (
                            <label className="block text-sm font-medium">
                                Nome completo
                                <input className={fieldClass} name="name" autoComplete="name" maxLength={120} required />
                            </label>
                        )}
                        <label className="block text-sm font-medium">
                            E-mail
                            <input className={fieldClass} type="email" name="email" autoComplete="username"
                                defaultValue={registeredEmail} maxLength={200} required />
                        </label>
                        <div>
                            <label className="block text-sm font-medium">
                                Senha
                                <input className={fieldClass} type="password" name="password"
                                    autoComplete={registration ? 'new-password' : 'current-password'}
                                    minLength={registration ? 12 : undefined} maxLength={128}
                                    pattern={registration ? passwordPattern : undefined}
                                    aria-describedby={registration ? 'password-rules' : undefined} required />
                            </label>
                            {registration && <p id="password-rules" className="mt-1 text-sm">{passwordRules}</p>}
                        </div>
                        {registration && (
                            <label className="block text-sm font-medium">
                                Confirmar senha
                                <input className={fieldClass} type="password" name="confirmation"
                                    autoComplete="new-password" maxLength={128} required />
                            </label>
                        )}
                        <button type="submit" className="min-h-11 w-full rounded-xl bg-accent-fill px-4 font-semibold text-on-accent disabled:opacity-60">
                            {submitting ? 'Aguarde…' : title}
                        </button>
                    </fieldset>
                </form>
                {submitting && <p className="sr-only" role="status">{registration ? 'Criando conta…' : 'Entrando…'}</p>}
                <Link className="font-semibold text-accent underline" to={registration ? '/login' : '/register'} state={{ from }}>
                    {registration ? 'Já tenho conta' : 'Criar uma conta'}
                </Link>
                {!registration && providers?.externalLoginAvailable && (
                    <a className="block font-semibold text-accent underline"
                        href={api.getUri({ url: '/api/auth/login', params: { returnUrl: from } })}>
                        Entrar com Auth0
                    </a>
                )}
            </section>
        </div>
    );
}
