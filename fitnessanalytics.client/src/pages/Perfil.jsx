import { useEffect, useState } from 'react';
import { UserRound } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { GoogleFeedback, GoogleLink } from '../auth/GoogleAccess';
import { useAuth } from '../auth/useAuth';
import { api, getApiError } from '../service/Api';
import { fitnessGoals } from '../service/fitnessGoals';
import { getProfile, updateProfile, uploadProfilePhoto } from '../service/profile';
import PageHeading from '../components/layout/PageHeading';
import PhotoCropDialog from '../components/layout/PhotoCropDialog';

const fieldClass = 'field-control';

export default function Perfil() {
    const { user, updateUser } = useAuth();
    const navigate = useNavigate();
    const firstAccess = !user.onboardingCompleted;
    const [profile, setProfile] = useState(null);
    const [savedProfile, setSavedProfile] = useState(null);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [message, setMessage] = useState(null);
    const [cropFile, setCropFile] = useState(null);
    const [photoMessage, setPhotoMessage] = useState(null);
    const avatarUrl = user?.avatarUrl?.startsWith('/') ? api.getUri({ url: user.avatarUrl }) : user?.avatarUrl;

    useEffect(() => {
        const controller = new AbortController();
        getProfile(controller.signal)
            .then(data => {
                setProfile(data);
                setSavedProfile(data);
            })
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
                contactEmail: (profile.contactEmail ?? profile.email).trim(),
                weightKg: profile.weightKg == null || profile.weightKg === '' || Number(profile.weightKg) === savedProfile.weightKg
                    ? undefined : Number(profile.weightKg),
                sex: profile.sex || null,
                fitnessGoal: profile.fitnessGoal ?? '',
                heightM: profile.heightM === '' || profile.heightM === null ? null : Number(profile.heightM),
            });
            setProfile(updated);
            setSavedProfile(updated);
            updateUser(updated.id, { nome: updated.name, onboardingCompleted: updated.onboardingCompleted });
            if (firstAccess && updated.onboardingCompleted) {
                navigate('/dashboard', { replace: true, state: { profileSaved: true } });
                return;
            }
            const goalChanged = updated.fitnessGoal !== savedProfile.fitnessGoal;
            setMessage({ error: false, text: goalChanged ? 'Objetivo atualizado.' : 'Perfil atualizado.', goalChanged });
        } catch (error) {
            setMessage({ error: true, text: getApiError(error, 'Não foi possível salvar seu perfil.') });
        } finally {
            setSaving(false);
        }
    }

    function handlePhotoChange(event) {
        const file = event.target.files[0];
        event.target.value = '';
        if (!file) return;
        if (!/\.(jpe?g|png)$/i.test(file.name) || file.size === 0 || file.size > 5 * 1024 * 1024) {
            setPhotoMessage({ error: true, text: 'Escolha uma foto JPG ou PNG de até 5 MB.' });
            return;
        }

        setPhotoMessage(null);
        setCropFile(file);
    }

    async function savePhoto(photo) {
        const { avatarUrl } = await uploadProfilePhoto(photo);
        updateUser(user.id, { avatarUrl });
        setPhotoMessage({ text: 'Foto de perfil atualizada.' });
        setCropFile(null);
    }

    return (
        <section className="page-content">
            <PageHeading title="Meu perfil" description={firstAccess ? 'Complete seu perfil para continuar a configuração da conta.' : 'Atualize seus dados e suas medidas.'} />
            {!firstAccess && <div className="section-panel max-w-3xl space-y-3">
                <div className="flex flex-col items-start gap-4 sm:flex-row sm:items-center">
                    {avatarUrl
                        ? <img src={avatarUrl} alt="Foto do perfil" width={72} height={72}
                            className="size-18 rounded-full object-cover" referrerPolicy="no-referrer" />
                        : <span className="grid size-18 place-items-center rounded-full bg-accent-soft text-accent">
                            <UserRound size={28} aria-hidden="true" />
                        </span>}
                    <label className="w-full min-w-0 space-y-2 text-sm sm:flex-1">
                        <span className="block font-semibold">Escolher foto do perfil</span>
                        <input type="file" accept="image/jpeg,image/png" onChange={handlePhotoChange}
                            aria-describedby="profile-photo-formats"
                            className="block w-full text-sm text-slate-400 file:mr-2 file:min-h-11 file:rounded-xl file:border-0 file:bg-accent-soft file:px-3 file:py-2 file:font-semibold file:text-accent disabled:opacity-60" />
                        <span id="profile-photo-formats" className="block text-slate-400">JPG ou PNG de até 5 MB.</span>
                    </label>
                </div>
                {photoMessage && <p role={photoMessage.error ? 'alert' : 'status'}
                    className={photoMessage.error ? 'text-sm text-rose-400' : 'text-sm text-success'}>{photoMessage.text}</p>}
            </div>}
            <GoogleFeedback />
            {loading && <p className="text-sm text-slate-400" role="status">Carregando perfil…</p>}
            {profile && (
                <form onSubmit={handleSubmit} className="section-panel max-w-3xl space-y-5">
                    <fieldset disabled={saving} className="grid min-w-0 gap-5 sm:grid-cols-2">
                        <label className="block min-w-0 space-y-2 text-sm font-medium">
                            <span>Nome completo</span>
                            <input className={fieldClass} name="name" autoComplete="name" value={profile.name} onChange={handleChange} required maxLength={120} />
                        </label>
                        <label className="block min-w-0 space-y-2 text-sm font-medium">
                            <span>E-mail de contato</span>
                            <input className={fieldClass} type="email" name="contactEmail" autoComplete="email" maxLength={200}
                                value={profile.contactEmail ?? profile.email} onChange={handleChange} required />
                            <span className="block wrap-anywhere font-normal text-slate-400">Você continua entrando com {profile.email}.</span>
                        </label>
                        {user.bodyConsentGranted ? <>
                        <details onInvalidCapture={event => { event.currentTarget.open = true; }} className="rounded-xl border border-slate-700 p-3 sm:col-span-2">
                            <summary className="cursor-pointer text-sm font-semibold">Dados para estimativas corporais (opcionais)</summary>
                            <p className="mt-2 text-sm text-slate-400">Sexo e altura são usados nas fórmulas. A idade pode ser informada na avaliação.</p>
                            <div className="mt-3 grid gap-4 sm:grid-cols-2">
                                <label className="block min-w-0 space-y-2 text-sm font-medium">
                                    <span>Sexo</span>
                                    <select className={fieldClass} name="sex" value={profile.sex ?? ''} onChange={handleChange}>
                                        <option value="">Prefiro não informar</option>
                                        <option value="female">Feminino</option>
                                        <option value="male">Masculino</option>
                                        <option value="other">Outro</option>
                                    </select>
                                </label>
                                <label className="block min-w-0 space-y-2 text-sm font-medium">
                                    <span>Altura (m)</span>
                                    <input className={fieldClass} type="number" name="heightM" value={profile.heightM ?? ''} onChange={handleChange} min="0.50" max="2.80" step="0.01" />
                                </label>
                            </div>
                        </details>
                        <label className="block min-w-0 space-y-2 text-sm font-medium">
                            <span>Peso atual (kg)</span>
                            <input className={fieldClass} type="number" name="weightKg" value={profile.weightKg ?? ''} onChange={handleChange}
                                min="20" max="400" step="0.01" />
                        </label>
                        </> : <Link to="/peso" className="text-sm text-accent underline">Ativar peso e medidas</Link>}
                        <label className="block min-w-0 space-y-2 text-sm font-medium sm:col-span-2">
                            <span>Qual é seu objetivo?</span>
                            <select className={fieldClass} name="fitnessGoal" value={profile.fitnessGoal ?? ''} onChange={handleChange}
                                aria-describedby="fitness-goal-help">
                                <option value="">Selecione seu objetivo</option>
                                {Object.entries(fitnessGoals).map(([value, goal]) => (
                                    <option key={value} value={value}>{goal.label}</option>
                                ))}
                            </select>
                            <span id="fitness-goal-help" className="block font-normal text-slate-400">Salve o perfil para atualizar as sugestões em Alimentação.</span>
                        </label>
                        <button className="button-primary justify-self-start sm:col-span-2" type="submit">
                            {saving ? 'Salvando…' : firstAccess ? 'Salvar e ver primeiros passos' : 'Salvar perfil'}
                        </button>
                    </fieldset>
                    {message && <p role={message.error ? 'alert' : 'status'} className={`text-sm ${message.error ? 'text-rose-300' : 'text-success'}`}>
                        {message.text}
                        {message.goalChanged && <> <Link className="text-accent underline" to="/alimentacao">Ver sugestões</Link></>}
                    </p>}
                </form>
            )}
            {!profile && message && <p className="mt-6 text-sm text-rose-300" role="alert">{message.text}</p>}
            {!firstAccess && <GoogleLink />}
            {cropFile && <PhotoCropDialog file={cropFile} onCancel={() => setCropFile(null)} onSave={savePhoto} />}
        </section>
    );
}
