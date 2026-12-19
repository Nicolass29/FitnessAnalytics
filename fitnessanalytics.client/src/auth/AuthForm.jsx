import { useId, useState } from 'react';
import { Eye, EyeOff } from 'lucide-react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import PrivacyContactLink from '../components/layout/PrivacyContactLink';
import { api, getApiError } from '../service/Api';
import { GoogleFeedback, GoogleSignIn } from './GoogleAccess';
import { useAuth } from './useAuth';

const fieldClass = 'field-control mt-1';
const passwordPattern = '(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^A-Za-z0-9]).+';
const passwordRules = 'Use de 12 a 128 caracteres, incluindo maiúscula, minúscula, número e símbolo.';

function PasswordField({ name, label, visibilityLabel, autoComplete, minLength, pattern, describedBy }) {
    const id = useId();
    const [visible, setVisible] = useState(false);
    const Icon = visible ? EyeOff : Eye;

    return (
        <div>
            <label htmlFor={id} className="block text-sm font-medium">{label}</label>
            <div className="relative mt-1">
                <input id={id} name={name} type={visible ? 'text' : 'password'}
                    className="field-control pr-12 [&::-ms-reveal]:hidden"
                    autoComplete={autoComplete} autoCapitalize="none" spellCheck={false}
                    minLength={minLength} maxLength={128} pattern={pattern}
                    aria-describedby={describedBy} required />
                <button type="button" aria-controls={id} aria-label={`${visible ? 'Ocultar' : 'Mostrar'} ${visibilityLabel}`}
                    className="absolute top-1/2 right-1.5 grid size-9 -translate-y-1/2 place-items-center rounded-lg text-accent hover:bg-accent-soft focus-visible:outline-2 focus-visible:outline-accent"
                    onClick={() => setVisible(previous => !previous)}>
                    <Icon size={18} aria-hidden="true" />
                </button>
            </div>
        </div>
    );
}

export default function AuthForm({ registration = false, confirmation = false }) {
    const { login, register, completeRegistration, providers } = useAuth();
    const location = useLocation();
    const navigate = useNavigate();
    const [submitting, setSubmitting] = useState(false);
    const [error, setError] = useState('');
    const externalError = new URLSearchParams(location.search).get('erro');
    const { from, email: registeredEmail, registrationComplete } = location.state ?? {};
    const token = new URLSearchParams(location.hash.slice(1)).get('token');
    const [emailSent, setEmailSent] = useState(false);
    const title = registration ? 'Criar conta' : confirmation ? 'Concluir cadastro' : 'Entrar';

    if (providers?.pilot) {
        return (
            <div className="page-content">
                <section className="section-panel auth-panel" aria-labelledby="auth-title">
                    <h1 id="auth-title" className="page-title">Entrar no piloto</h1>
                    <p>Use a conta Google que recebeu o convite.</p>
                    <GoogleFeedback />
                    <GoogleSignIn returnTo={from} />
                    <PrivacyContactLink />
                </section>
            </div>
        );
    }

    async function handleSubmit(event) {
        event.preventDefault();
        if (submitting) return;
        const fields = new FormData(event.currentTarget);
        const email = fields.get('email')?.trim();
        const password = fields.get('password');
        const name = confirmation ? fields.get('name').trim() : '';

        if (confirmation && (!name || password !== fields.get('confirmation'))) {
            setError(name ? 'As senhas precisam ser iguais.' : 'Informe seu nome.');
            return;
        }

        setError('');
        setSubmitting(true);
        try {
            if (registration) {
                await register({ email });
                setEmailSent(true);
            } else if (confirmation) {
                await completeRegistration({ token, name, password, adultConfirmed: fields.has('adultConfirmed') });
                navigate('/login', { replace: true, state: { registrationComplete: true } });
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
            <section className="section-panel auth-panel" aria-labelledby="auth-title">
                <h1 id="auth-title" className="page-title">{title}</h1>
                <GoogleFeedback />
                {!registration && !confirmation && <GoogleSignIn returnTo={from} />}
                {registrationComplete && <p role="status">Entre com seu e-mail e senha. Se já usava o Google, entre pelo Google.</p>}
                {registration && !emailSent && <p>Enviaremos um link para você confirmar seu e-mail e criar a senha.</p>}
                {emailSent && <p role="status">Confira sua caixa de entrada e o spam. Abra o link para continuar o cadastro.</p>}
                {confirmation && !token && <p role="alert">Abra o link recebido por e-mail ou solicite um novo em Criar conta.</p>}
                {(error || externalError) && (
                    <p role="alert" className="rounded-xl bg-rose-500/10 px-3 py-2 text-sm font-medium text-rose-300">
                        {error || (externalError === 'cadastro'
                            ? 'Confirme seu e-mail no Auth0. Se já possui um perfil, peça ao administrador para verificar o vínculo.'
                            : 'O acesso pelo Auth0 foi interrompido. Tente novamente.')}
                    </p>
                )}
                {(!confirmation || token) && <form onSubmit={handleSubmit} aria-busy={submitting}>
                    <fieldset disabled={submitting} className="space-y-4">
                        {confirmation && (
                            <label className="block text-sm font-medium">
                                Nome completo
                                <input className={fieldClass} name="name" autoComplete="name" maxLength={120} required />
                            </label>
                        )}
                        {!confirmation && <label className="block text-sm font-medium">
                            E-mail
                            <input className={fieldClass} type="email" name="email" autoComplete="username"
                                defaultValue={registeredEmail} maxLength={200} required />
                        </label>}
                        {!registration && <div>
                            <PasswordField name="password" label="Senha" visibilityLabel="senha"
                                autoComplete={confirmation ? 'new-password' : 'current-password'}
                                minLength={confirmation ? 12 : undefined}
                                pattern={confirmation ? passwordPattern : undefined}
                                describedBy={confirmation ? 'password-rules' : undefined} />
                            {confirmation && <p id="password-rules" className="mt-1.5 text-sm text-slate-400">{passwordRules}</p>}
                        </div>}
                        {confirmation && (
                            <PasswordField name="confirmation" label="Confirmar senha" visibilityLabel="confirmação da senha"
                                autoComplete="new-password" />
                        )}
                        {confirmation && (
                            <label className="flex items-start gap-3 text-sm">
                                <input type="checkbox" name="adultConfirmed" required className="mt-0.5 size-5 shrink-0 accent-accent" />
                                Declaro que tenho 18 anos ou mais.
                            </label>
                        )}
                        <button type="submit" className="button-primary w-full">
                            {submitting ? 'Aguarde…' : registration ? (emailSent ? 'Reenviar link' : 'Enviar link de confirmação') : title}
                        </button>
                    </fieldset>
                </form>}
                {submitting && <p className="sr-only" role="status">{registration ? 'Enviando link…' : confirmation ? 'Concluindo cadastro…' : 'Entrando…'}</p>}
                <Link className="text-sm font-semibold text-accent underline underline-offset-4" to={registration ? '/login' : '/register'} state={{ from }}>
                    {registration ? 'Já tenho conta' : 'Criar uma conta'}
                </Link>
                {!registration && !confirmation && providers?.externalLoginAvailable && (
                    <a className="block font-semibold text-accent underline"
                        href={api.getUri({ url: '/api/auth/login', params: { returnUrl: from } })}>
                        Entrar com Auth0
                    </a>
                )}
                <PrivacyContactLink />
            </section>
        </div>
    );
}
