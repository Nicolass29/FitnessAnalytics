import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/useAuth';
import { api, getApiError } from '../../service/Api';
import PrivacyContactLink from '../layout/PrivacyContactLink';

export default function BodyConsent() {
    const { user, updateUser } = useAuth();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const granted = user.bodyConsentGranted;

    async function changeConsent() {
        setBusy(true);
        setError('');
        try {
            await api.put('/api/users/me/body-consent', { granted: !granted, version: user.bodyConsentVersion });
            updateUser(user.id, granted
                ? { bodyConsentGranted: false, hasRecordedEvaluation: false, measurementsImported: false }
                : { bodyConsentGranted: true });
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível salvar sua escolha. Tente novamente.'));
        } finally {
            setBusy(false);
        }
    }

    return (
        <section id="permissao-corporal" className="section-panel max-w-3xl space-y-4" aria-labelledby="body-consent-title">
            <h2 id="body-consent-title" className="text-xl font-semibold">Permissão para acompanhar minhas medidas</h2>
            <p>{user.bodyConsentPurpose}</p>
            <p className="text-sm text-slate-300">Você pode usar treinos e alimentação sem autorizar. Ao revogar, o Ritmado
                interrompe o acompanhamento e os cálculos. Você ainda pode baixar os registros em Configurações ou pedir
                a eliminação das medidas a Nicolas de Castro Henrique pelo canal de privacidade.</p>
            <PrivacyContactLink />
            <p role="status">{granted ? 'Acompanhamento autorizado.' : 'Acompanhamento desativado.'}</p>
            <div className="flex flex-wrap items-center gap-4">
                <button type="button" className={granted ? 'button-secondary' : 'button-primary'} disabled={busy} onClick={changeConsent}>
                    {busy ? 'Salvando…' : granted ? 'Revogar autorização' : 'Autorizar acompanhamento corporal'}
                </button>
                {!granted && <Link className="text-accent underline" to="/dashboard">Continuar sem autorizar</Link>}
            </div>
            {error && <p role="alert">{error}</p>}
        </section>
    );
}
