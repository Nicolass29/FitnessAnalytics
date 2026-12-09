import { useEffect, useState } from 'react';
import { GoogleFeedback, GoogleLink } from '../auth/GoogleAccess';
import { useAuth } from '../auth/useAuth';
import { getApiError } from '../service/Api';
import { getProfile, updateProfile } from '../service/profile';
import PageHeading from '../components/layout/PageHeading';

const fieldClass = 'w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-white';

export default function Perfil() {
    const { user } = useAuth();
    const [profile, setProfile] = useState(null);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [message, setMessage] = useState(null);

    useEffect(() => {
        const controller = new AbortController();
        getProfile(controller.signal)
            .then(setProfile)
            .catch((error) => {
                if (!controller.signal.aborted) {
                    setMessage({ error: true, text: getApiError(error, 'Não foi possível carregar seu perfil.') });
                }
            })
            .finally(() => {
                if (!controller.signal.aborted) setLoading(false);
            });
        return () => controller.abort();
    }, []);

    function handleChange(event) {
        const { name, value } = event.target;
        setProfile((current) => ({ ...current, [name]: value }));
    }

    async function handleSubmit(event) {
        event.preventDefault();
        if (saving) return;

        setSaving(true);
        setMessage(null);
        try {
            const updated = await updateProfile({
                name: profile.name.trim(),
                birthDate: profile.birthDate || null,
                sex: profile.sex || null,
                heightM: profile.heightM === '' || profile.heightM === null ? null : Number(profile.heightM),
            });
            setProfile(updated);
            setMessage({ error: false, text: 'Perfil atualizado.' });
        } catch (error) {
            setMessage({ error: true, text: getApiError(error, 'Não foi possível salvar seu perfil.') });
        } finally {
            setSaving(false);
        }
    }

    return (
        <section className="page-content">
            <PageHeading title="Meu perfil" description="A altura, a data de nascimento e o sexo ajudam a calcular os indicadores corporais." />
            {user?.avatarUrl && <img src={user.avatarUrl} alt="Foto do perfil" width={64} height={64}
                className="rounded-full" referrerPolicy="no-referrer" />}
            <GoogleFeedback />
            {loading && <p className="text-sm text-slate-400" role="status">Carregando perfil…</p>}
            {profile && (
                <form onSubmit={handleSubmit} className="section-panel max-w-xl space-y-5">
                    <fieldset disabled={saving} className="space-y-5">
                        <label className="block space-y-2 text-sm">
                            <span>Nome</span>
                            <input className={fieldClass} name="name" value={profile.name} onChange={handleChange} required maxLength={120} />
                        </label>
                        <label className="block space-y-2 text-sm">
                            <span>E-mail</span>
                            <input className={fieldClass} type="email" value={profile.email} readOnly />
                        </label>
                        <div className="grid gap-5 sm:grid-cols-2">
                            <label className="block space-y-2 text-sm">
                                <span>Data de nascimento</span>
                                <input className={fieldClass} type="date" name="birthDate" value={profile.birthDate ?? ''} onChange={handleChange} />
                            </label>
                            <label className="block space-y-2 text-sm">
                                <span>Sexo</span>
                                <select className={fieldClass} name="sex" value={profile.sex ?? ''} onChange={handleChange}>
                                    <option value="">Selecione</option>
                                    <option value="female">Feminino</option>
                                    <option value="male">Masculino</option>
                                    <option value="other">Outro</option>
                                </select>
                            </label>
                        </div>
                        <label className="block space-y-2 text-sm">
                            <span>Altura (m)</span>
                            <input className={fieldClass} type="number" name="heightM" value={profile.heightM ?? ''} onChange={handleChange} min="0.50" max="2.80" step="0.01" />
                        </label>
                        <button className="rounded-lg bg-accent-fill px-4 py-2 text-sm font-semibold text-on-accent disabled:opacity-60" type="submit">
                            {saving ? 'Salvando…' : 'Salvar perfil'}
                        </button>
                    </fieldset>
                    {message && <p role={message.error ? 'alert' : 'status'} className={`text-sm ${message.error ? 'text-rose-300' : 'text-success'}`}>{message.text}</p>}
                </form>
            )}
            {!profile && message && <p className="mt-6 text-sm text-rose-300" role="alert">{message.text}</p>}
            <GoogleLink />
        </section>
    );
}
