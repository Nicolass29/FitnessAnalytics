import { useState } from 'react';
import { Download, Trash2 } from 'lucide-react';
import { useAuth } from '../../auth/useAuth';
import { api, downloadFile, getApiError } from '../../service/Api';

export default function AccountData() {
    const { deleteAccount } = useAuth();
    const [action, setAction] = useState('');
    const [error, setError] = useState('');
    const [confirming, setConfirming] = useState(false);
    const [confirmation, setConfirmation] = useState('');

    async function exportData() {
        setAction('download');
        setError('');
        try {
            const response = await api.get('/api/users/me/export', { responseType: 'blob' });
            downloadFile(response, 'ritmado-meus-dados.zip');
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível baixar seus dados. Tente novamente.'));
        } finally {
            setAction('');
        }
    }

    async function remove(event) {
        event.preventDefault();
        setAction('delete');
        setError('');
        try {
            await deleteAccount(confirmation);
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível excluir a conta. Tente novamente.'));
            setAction('');
        }
    }

    return (
        <section className="section-panel max-w-xl space-y-4" aria-labelledby="account-data-title">
            <div>
                <h2 id="account-data-title" className="font-semibold">Meus dados</h2>
                <p className="mt-1 text-sm text-slate-400">O ZIP inclui perfil, foto enviada, avaliações, alimentação, treinos e atividade profissional.</p>
            </div>
            <button type="button" className="button-secondary" disabled={Boolean(action)} onClick={exportData}>
                <Download size={17} aria-hidden="true" /> {action === 'download' ? 'Preparando arquivo…' : 'Baixar meus dados'}
            </button>
            {error && <p role="alert" className="text-sm text-rose-400">{error}</p>}
            <div className="border-t border-slate-800 pt-4">
                {confirming ? (
                    <form onSubmit={remove} className="space-y-3">
                        <p className="text-sm text-slate-400">A exclusão encerra seu acesso e remove seus registros e vínculos profissionais. Baixe seus dados antes se quiser guardar uma cópia.</p>
                        <label className="block text-sm font-medium">
                            Digite EXCLUIR para confirmar
                            <input value={confirmation} onChange={event => setConfirmation(event.target.value)}
                                className="field-control mt-2" autoComplete="off" disabled={Boolean(action)} required />
                        </label>
                        <div className="flex flex-wrap gap-2">
                            <button type="button" className="button-secondary" disabled={Boolean(action)} onClick={() => {
                                setConfirming(false);
                                setConfirmation('');
                                setError('');
                            }}>Cancelar</button>
                            <button type="submit" className="button-secondary text-rose-400" disabled={Boolean(action) || confirmation !== 'EXCLUIR'}>
                                {action === 'delete' ? 'Excluindo…' : 'Excluir minha conta'}
                            </button>
                        </div>
                    </form>
                ) : (
                    <button type="button" className="button-secondary text-rose-400" disabled={Boolean(action)} onClick={() => setConfirming(true)}>
                        <Trash2 size={17} aria-hidden="true" /> Excluir conta
                    </button>
                )}
            </div>
        </section>
    );
}