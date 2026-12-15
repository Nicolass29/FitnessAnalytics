import { useEffect, useState } from 'react';
import PageHeading from '../components/layout/PageHeading';
import ImportDiet from '../components/alimentacao/ImportDiet';
import ImportTraining from '../components/treinos/ImportTraining';
import { importDiet } from '../service/nutrition';
import { api, getApiError } from '../service/Api';

const scopes = { 1: 'Alimentação', 2: 'Treino' };
const dateTime = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' });

export default function Profissional() {
    const [data, setData] = useState(null);
    const [selected, setSelected] = useState(null);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const [notice, setNotice] = useState('');
    const [revision, setRevision] = useState(0);

    useEffect(() => {
        const controller = new AbortController();
        api.get('/api/professional', { signal: controller.signal })
            .then(response => setData(response.data))
            .catch(failure => {
                if (!controller.signal.aborted) setError(getApiError(failure, 'Não foi possível carregar os vínculos.'));
            });
        return () => controller.abort();
    }, [revision]);

    async function change(method, path, payload, message) {
        setBusy(true);
        setError('');
        setNotice('');
        try {
            const response = await api.request({ method, url: '/api/professional' + path, data: payload });
            setNotice(message);
            setRevision(value => value + 1);
            return response.data;
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível atualizar o vínculo.'));
            return false;
        } finally {
            setBusy(false);
        }
    }

    function invite(event) {
        event.preventDefault();
        const form = event.currentTarget;
        const fields = new FormData(form);
        change('post', '/invite', { code: fields.get('code').trim(), scope: Number(fields.get('scope')) }, 'Convite registrado. Aguarde o aceite do profissional.')
            .then(result => { if (result !== false) form.reset(); });
    }

    async function copyCode() {
        try {
            await navigator.clipboard.writeText(data.code);
            setNotice('Código copiado.');
        } catch {
            setError('Selecione o código e copie manualmente.');
        }
    }

    function imported(message) {
        setNotice(message);
        setSelected(null);
    }

    return (
        <div className="page-content">
            <PageHeading title="Acesso profissional" description="Convide um profissional para importar uma dieta ou uma ficha de treino para uma conta vinculada." />
            {error && <p role="alert" className="section-panel text-sm text-rose-400">{error}</p>}
            {notice && <p role="status" className="rounded-xl bg-success-soft p-4 text-sm text-success">{notice}</p>}
            {!data && !error && <p role="status">Carregando vínculos…</p>}
            {!data && error && <button type="button" className="button-secondary" onClick={() => {
                setError('');
                setRevision(value => value + 1);
            }}>Tentar novamente</button>}
            {data && (
                <>
                    <div className="grid gap-4 lg:grid-cols-2">
                        <section className="section-panel space-y-3" aria-labelledby="professional-code">
                            <h2 id="professional-code" className="font-semibold">Meu código de profissional</h2>
                            <p className="text-sm text-slate-400">Compartilhe seu código com quem vai convidar você. O acesso só é liberado depois do seu aceite.</p>
                            {data.code && (
                                <div className="flex flex-wrap items-center gap-3">
                                    <code className="select-all break-all text-sm">{data.code}</code>
                                    <button type="button" className="button-secondary" onClick={copyCode}>Copiar código</button>
                                </div>
                            )}
                            <button type="button" className="button-secondary" disabled={busy} onClick={() =>
                                change('post', '/code', null, 'Novo código gerado.')}>
                                {data.code ? 'Gerar outro código' : 'Gerar meu código'}
                            </button>
                        </section>
                        <form onSubmit={invite} className="section-panel space-y-3">
                            <h2 className="font-semibold">Convidar profissional</h2>
                            <label className="block text-sm">
                                Código recebido
                                <input name="code" className="field-control mt-1" required maxLength={36} autoComplete="off" />
                            </label>
                            <label className="block text-sm">
                                Área autorizada
                                <select name="scope" className="field-control mt-1">
                                    <option value="1">Alimentação · nutricionista</option>
                                    <option value="2">Treino · treinador</option>
                                </select>
                            </label>
                            <button type="submit" className="button-primary" disabled={busy}>Criar convite</button>
                        </form>
                    </div>
                    <section className="section-panel space-y-3" aria-labelledby="professional-links">
                        <h2 id="professional-links" className="font-semibold">Vínculos e convites</h2>
                        {data.links.length === 0 ? <p className="text-sm text-slate-400">Nenhum vínculo ou convite pendente.</p> : (
                            <ul className="divide-y divide-slate-800">
                                {data.links.map(link => (
                                    <li key={link.id} className="flex flex-wrap items-center justify-between gap-3 py-3">
                                        <div className="min-w-0 break-words">
                                            <p className="font-medium">{link.name}</p>
                                            <p className="text-sm text-slate-400">
                                                {scopes[link.scope]} · {link.outgoing ? 'Acesso ao seu perfil' : 'Acesso recebido'} · {link.acceptedAt ? 'Ativo' : 'Aguardando aceite'}
                                            </p>
                                        </div>
                                        <div className="flex flex-wrap gap-2">
                                            {!link.outgoing && (link.acceptedAt ? (
                                                <button type="button" className="button-primary" onClick={() => setSelected(link)}>
                                                    {link.scope === 1 ? 'Importar dieta' : 'Importar treino'}
                                                </button>
                                            ) : (
                                                <button type="button" className="button-primary" disabled={busy} onClick={() =>
                                                    change('post', '/' + link.id + '/accept', null, 'Convite aceito.')}>Aceitar convite</button>
                                            ))}
                                            <button type="button" className="button-secondary" disabled={busy} onClick={() => {
                                                if (selected?.id === link.id) setSelected(null);
                                                change('delete', '/' + link.id, null, link.acceptedAt ? 'Acesso revogado.' : 'Convite encerrado.');
                                            }}>{link.acceptedAt ? 'Revogar acesso' : link.outgoing ? 'Cancelar convite' : 'Recusar convite'}</button>
                                        </div>
                                    </li>
                                ))}
                            </ul>
                        )}
                    </section>
                    {selected && (
                        <section className="space-y-3">
                            <h2 className="text-lg font-semibold break-words">Importação para {selected.name}</h2>
                            {selected.scope === 1 ? <ImportDiet key={selected.id} linkId={selected.id} onImport={async file => {
                                await importDiet(file, selected.id);
                                imported('Dieta importada na conta vinculada.');
                            }} /> : <ImportTraining key={selected.id} linkId={selected.id}
                                onImported={() => imported('Treino importado na conta vinculada.')} />}
                        </section>
                    )}
                    <section className="section-panel space-y-3" aria-labelledby="professional-audit">
                        <h2 id="professional-audit" className="font-semibold">Atividade profissional na minha conta</h2>
                        {data.activity.length === 0 ? <p className="text-sm text-slate-400">Nenhuma importação profissional registrada.</p> : (
                            <ul className="divide-y divide-slate-800">
                                {data.activity.map(entry => (
                                    <li key={entry.id} className="flex flex-wrap justify-between gap-2 py-3 text-sm">
                                        <span>{entry.name || 'Conta removida'} · Importação de {scopes[entry.scope].toLowerCase()}</span>
                                        <time dateTime={entry.createdAt} className="text-slate-400">{dateTime.format(new Date(entry.createdAt))}</time>
                                    </li>
                                ))}
                            </ul>
                        )}
                    </section>
                </>
            )}
        </div>
    );
}