import { useState } from 'react';
import { Download, Trash2 } from 'lucide-react';
import { useAuth } from '../../auth/useAuth';
import { api, downloadFile, getApiError } from '../../service/Api';
import PrivacyContactLink from './PrivacyContactLink';

export default function AccountData() {
    const { deleteAccount, logout } = useAuth();
    const [needsLogin, setNeedsLogin] = useState(false);
    const [action, setAction] = useState('');
    const [error, setError] = useState('');
    const [confirming, setConfirming] = useState(false);
    const [confirmation, setConfirmation] = useState('');

    async function exportData(format) {
        setAction(format);
        setError('');
        setNeedsLogin(false);
        try {
            const response = await api.get('/api/users/me/export', { responseType: 'blob' });
            if (format === 'pdf') {
                const { downloadAccountPdf } = await import('../../service/accountPdf');
                await downloadAccountPdf(response.data);
            } else {
                downloadFile(response, 'ritmado-meus-dados.zip');
            }
        } catch (failure) {
            // O Axios também entrega os erros em JSON como Blob quando o download falha.
            const body = failure.response?.data;
            if (body instanceof Blob && body.type.includes('json')) {
                try {
                    failure.response.data = JSON.parse(await body.text());
                } catch {
                    // Uma resposta incompleta ainda deve exibir a mensagem padrão.
                }
            }
            setNeedsLogin(failure.response?.data?.code === 'recent_login_required');
            setError(getApiError(failure, 'Não foi possível baixar seus dados. Tente novamente.'));
        } finally {
            setAction('');
        }
    }

    async function remove(event) {
        event.preventDefault();
        setAction('delete');
        setError('');
        setNeedsLogin(false);
        try {
            await deleteAccount(confirmation);
        } catch (failure) {
            setNeedsLogin(failure.response?.data?.code === 'recent_login_required');
            setError(getApiError(failure, 'Não foi possível excluir a conta. Tente novamente.'));
            setAction('');
        }
    }

    return (
        <section className="section-panel max-w-xl space-y-4" aria-labelledby="account-data-title">
            <div>
                <h2 id="account-data-title" className="font-semibold">Meus dados</h2>
                <p className="mt-1 text-sm text-slate-400">Baixe seu perfil, a foto enviada, avaliações, alimentação, treinos e atividade profissional.</p>
            </div>
            <div className="flex flex-wrap gap-2">
                <button type="button" className="button-primary" disabled={Boolean(action)} onClick={() => exportData('pdf')}>
                    <Download size={17} aria-hidden="true" /> {action === 'pdf' ? 'Preparando PDF…' : 'Baixar em PDF'}
                </button>
                <button type="button" className="button-secondary" disabled={Boolean(action)} onClick={() => exportData('zip')}>
                    {action === 'zip' ? 'Preparando ZIP…' : 'Baixar ZIP com dados'}
                </button>
            </div>
            {error && <p role="alert" className="text-sm text-rose-400">{error}</p>}
            {error && needsLogin && (
                <button type="button" className="button-secondary" disabled={Boolean(action)} onClick={logout}>
                    Sair para entrar novamente
                </button>
            )}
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
            <PrivacyContactLink />
        </section>
    );
}
