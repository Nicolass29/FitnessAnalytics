import { useState } from 'react';
import { api, getApiError } from '../service/Api';
import { useAuth } from './useAuth';

export default function AdultConfirmation() {
    const { user, updateUser, logout } = useAuth();
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState('');

    async function confirm(event) {
        event.preventDefault();
        setSaving(true);
        setError('');
        try {
            const adultConfirmed = new FormData(event.currentTarget).has('adultConfirmed');
            await api.post('/api/auth/confirm-adult', { adultConfirmed });
            updateUser(user.id, { adultConfirmed: true });
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível confirmar sua idade. Tente novamente.'));
        } finally {
            setSaving(false);
        }
    }

    return (
        <div className="page-content">
            <section className="section-panel auth-panel" aria-labelledby="adult-title">
                <h1 id="adult-title" className="page-title">Confirme sua maioridade</h1>
                <p className="text-sm text-slate-400">O Ritmado está disponível para pessoas com 18 anos ou mais.</p>
                {error && <p role="alert" className="text-sm text-rose-300">{error}</p>}
                <form onSubmit={confirm} className="space-y-4" aria-busy={saving}>
                    <label className="flex items-start gap-3 text-sm">
                        <input type="checkbox" name="adultConfirmed" required className="mt-0.5 size-5 shrink-0 accent-accent" />
                        Declaro que tenho 18 anos ou mais.
                    </label>
                    <div className="flex flex-wrap gap-3">
                        <button type="submit" disabled={saving} className="button-primary">Continuar</button>
                        <button type="button" onClick={logout} disabled={saving} className="button-secondary">Sair</button>
                    </div>
                </form>
            </section>
        </div>
    );
}