import { useEffect, useRef, useState } from 'react';
import { HandHeart, Users } from 'lucide-react';
import PageHeading from '../components/layout/PageHeading';
import ImportDiet from '../components/alimentacao/ImportDiet';
import ImportTraining from '../components/treinos/ImportTraining';
import { importDiet } from '../service/nutrition';
import { api, getApiError } from '../service/Api';

const scopes = { 1: 'Alimentação', 2: 'Treino' };
const dateTime = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' });
const codePattern = /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i;

function AccessList({ links, receiving, busy, onAccept, onRemove, onImport }) {
    return (
        <section className="section-panel space-y-3" aria-labelledby="professional-links">
            <h2 id="professional-links" className="font-semibold">
                {receiving ? 'Meus convites e acessos' : 'Convites recebidos e pessoas que acompanho'}
            </h2>
            {links.length === 0 ? (
                <p className="text-sm text-slate-400">
                    {receiving
                        ? 'Seus convites aparecem aqui depois do envio.'
                        : 'Depois de compartilhar seu código, volte aqui para aceitar o convite quando a pessoa enviar.'}
                </p>
            ) : (
                <ul className="divide-y divide-slate-800">
                    {links.map(link => (
                        <li key={link.id} className="flex flex-wrap items-center justify-between gap-3 py-3">
                            <div className="min-w-0 break-words">
                                <p className="font-medium">{link.name}</p>
                                <p className="text-sm text-slate-400">
                                    {scopes[link.scope]} · {link.acceptedAt ? 'Acesso ativo'
                                        : receiving ? 'Aguardando o profissional aceitar' : 'Convite para você aceitar'}
                                </p>
                            </div>
                            <div className="flex flex-wrap gap-2">
                                {!receiving && (link.acceptedAt ? (
                                    <button type="button" className="button-primary" disabled={busy} onClick={() => onImport(link.id)}>
                                        {link.scope === 1 ? 'Enviar dieta' : 'Enviar ficha de treino'}
                                    </button>
                                ) : (
                                    <button type="button" className="button-primary" disabled={busy} onClick={() => onAccept(link)}>
                                        Aceitar convite
                                    </button>
                                ))}
                                <button type="button" className="button-secondary" disabled={busy} onClick={() => onRemove(link)}>
                                    {link.acceptedAt ? 'Encerrar acesso' : receiving ? 'Cancelar convite' : 'Recusar convite'}
                                </button>
                            </div>
                        </li>
                    ))}
                </ul>
            )}
        </section>
    );
}

function PlanUpload({ link, onClose, onImported }) {
    const heading = useRef(null);
    useEffect(() => { heading.current?.focus(); }, [link.id]);

    return (
        <section className="space-y-3" aria-labelledby="professional-upload">
            <div className="flex flex-wrap items-center justify-between gap-3">
                <h2 id="professional-upload" ref={heading} tabIndex={-1} className="scroll-mt-24 break-words text-lg font-semibold">
                    Enviar {link.scope === 1 ? 'dieta' : 'ficha de treino'} para {link.name}
                </h2>
                <button type="button" className="button-secondary" onClick={onClose}>Fechar envio</button>
            </div>
            <p className="text-sm text-slate-400">Escolha o arquivo, revise a prévia e confirme para salvar o plano na conta de {link.name}.</p>
            {link.scope === 1 ? (
                <ImportDiet key={link.id} linkId={link.id} onImport={async file => {
                    await importDiet(file, link.id);
                    onImported(`Dieta enviada para ${link.name}.`);
                }} />
            ) : (
                <ImportTraining key={link.id} linkId={link.id} onImported={() => onImported(`Ficha de treino enviada para ${link.name}.`)} />
            )}
        </section>
    );
}

export default function Profissional() {
    const [data, setData] = useState(null);
    const [receiving, setReceiving] = useState(null);
    const [selectedId, setSelectedId] = useState(null);
    const [busy, setBusy] = useState(false);
    const [loadError, setLoadError] = useState('');
    const [error, setError] = useState('');
    const [notice, setNotice] = useState('');
    const [revision, setRevision] = useState(0);
    const codeField = useRef(null);

    useEffect(() => {
        const controller = new AbortController();
        api.get('/api/professional', { signal: controller.signal })
            .then(response => {
                if (!controller.signal.aborted) setData(response.data);
            })
            .catch(failure => {
                if (!controller.signal.aborted) setLoadError(getApiError(failure, 'Não foi possível carregar os convites e acessos.'));
            });
        return () => controller.abort();
    }, [revision]);

    function refresh() {
        setLoadError('');
        setRevision(value => value + 1);
    }

    async function change(method, path, payload, message, fallback) {
        setBusy(true);
        setError('');
        setNotice('');
        try {
            const response = await api.request({ method, url: '/api/professional' + path, data: payload });
            if (response.data?.code) setData(current => ({ ...current, code: response.data.code }));
            setNotice(message);
            refresh();
            return true;
        } catch (failure) {
            setError(getApiError(failure, fallback));
            return false;
        } finally {
            setBusy(false);
        }
    }

    async function invite(event) {
        event.preventDefault();
        const form = event.currentTarget;
        const fields = new FormData(form);
        const code = fields.get('code').trim();
        const scope = Number(fields.get('scope'));
        setNotice('');
        if (!codePattern.test(code)) {
            setError('Cole o código completo que o profissional compartilhou com você.');
            form.elements.namedItem('code').focus();
            return;
        }
        if (await change('post', '/invite', { code, scope },
            'Confira o convite em “Meus convites e acessos”. O profissional precisa aceitar para poder enviar o plano.',
            'Não foi possível enviar o convite. Confira o código e tente novamente.')) {
            form.reset();
        }
    }

    async function copyCode() {
        setError('');
        setNotice('');
        try {
            await navigator.clipboard.writeText(data.code);
            setNotice('Código copiado. Envie para a pessoa que você vai acompanhar.');
        } catch {
            codeField.current?.select();
            setError('O código está selecionado. Use a opção de copiar do seu dispositivo.');
        }
    }

    function accept(link) {
        return change('post', '/' + link.id + '/accept', null,
            `Convite aceito. Agora você pode enviar ${link.scope === 1 ? 'uma dieta' : 'uma ficha de treino'} para ${link.name}.`,
            'Não foi possível aceitar o convite. Ele pode ter expirado ou sido cancelado.');
    }

    async function remove(link) {
        const message = link.acceptedAt ? 'Acesso encerrado.' : receiving ? 'Convite cancelado.' : 'Convite recusado.';
        if (await change('delete', '/' + link.id, null, message, 'Não foi possível atualizar o acesso. Tente novamente.')) {
            setSelectedId(current => current === link.id ? null : current);
        }
    }

    function choosePath(value) {
        if (receiving === value) return;
        setReceiving(value);
        setSelectedId(null);
        setError('');
        setNotice('');
    }

    const links = data?.links.filter(link => link.outgoing === receiving) ?? [];
    const selected = links.find(link => link.id === selectedId && link.acceptedAt);
    const pending = data?.links.filter(link => !link.outgoing && !link.acceptedAt).length ?? 0;

    return (
        <div className="page-content">
            <PageHeading title="Acesso profissional" description="Convide alguém para enviar uma dieta ou ficha de treino, ou envie um plano para uma pessoa que convidou você." />
            {loadError && (
                <div className="section-panel flex flex-wrap items-center gap-3 text-sm">
                    <p role="alert" className="text-rose-400">{loadError}</p>
                    <button type="button" className="button-secondary" onClick={refresh}>Tentar novamente</button>
                </div>
            )}
            {!data && !loadError && <p role="status" className="text-sm text-slate-400">Carregando convites e acessos…</p>}
            {data && (
                <>
                    <section className="space-y-3" aria-labelledby="professional-goal">
                        <h2 id="professional-goal" className="font-semibold">O que você quer fazer?</h2>
                        <div className="grid gap-3 sm:grid-cols-2">
                            <button type="button" aria-pressed={receiving === true} disabled={busy} onClick={() => choosePath(true)}
                                className="rounded-xl border border-slate-800 p-4 text-left hover:border-accent aria-pressed:border-accent aria-pressed:bg-accent-soft">
                                <HandHeart size={22} className="mb-2 text-accent" aria-hidden="true" />
                                <span className="block font-semibold">Quero receber acompanhamento</span>
                                <span className="mt-1 block text-sm text-slate-400">Tenho um nutricionista ou treinador e quero convidá-lo.</span>
                            </button>
                            <button type="button" aria-pressed={receiving === false} disabled={busy} onClick={() => choosePath(false)}
                                className="rounded-xl border border-slate-800 p-4 text-left hover:border-accent aria-pressed:border-accent aria-pressed:bg-accent-soft">
                                <Users size={22} className="mb-2 text-accent" aria-hidden="true" />
                                <span className="block font-semibold">Sou profissional</span>
                                <span className="mt-1 block text-sm text-slate-400">Quero enviar uma dieta ou ficha de treino para alguém.</span>
                                {pending > 0 && (
                                    <span className="mt-2 block text-sm font-semibold text-accent">
                                        {pending === 1 ? '1 convite para aceitar' : `${pending} convites para aceitar`}
                                    </span>
                                )}
                            </button>
                        </div>
                    </section>
                    {error && <p role="alert" className="section-panel text-sm text-rose-400">{error}</p>}
                    {notice && <p role="status" className="rounded-xl bg-success-soft p-4 text-sm text-success">{notice}</p>}
                    {receiving === true && (
                        <section className="section-panel space-y-4" aria-labelledby="invite-professional">
                            <h2 id="invite-professional" className="font-semibold">Convide seu nutricionista ou treinador</h2>
                            <ol className="list-decimal space-y-1 pl-5 text-sm text-slate-400">
                                <li>Peça ao profissional o código que aparece em <strong>Sou profissional</strong> na conta dele.</li>
                                <li>Cole o código abaixo e escolha se ele pode enviar dieta ou treino.</li>
                                <li>Envie o convite. O acesso fica ativo quando o profissional aceitar.</li>
                            </ol>
                            <form onSubmit={invite} className="max-w-md space-y-3">
                                <label className="block text-sm">
                                    Código que o profissional enviou
                                    <input name="code" className="field-control mt-1" required autoComplete="off" spellCheck={false}
                                        placeholder="Cole o código aqui" />
                                </label>
                                <label className="block text-sm">
                                    O que o profissional pode enviar?
                                    <select name="scope" className="field-control mt-1" defaultValue="" required>
                                        <option value="" disabled>Escolha dieta ou treino</option>
                                        <option value="1">Dieta (nutricionista)</option>
                                        <option value="2">Ficha de treino (treinador)</option>
                                    </select>
                                </label>
                                <button type="submit" className="button-primary" disabled={busy}>Enviar convite</button>
                            </form>
                            <p className="text-sm text-slate-400">Você pode encerrar o acesso a qualquer momento nesta página.</p>
                        </section>
                    )}
                    {receiving === false && (
                        <section className="section-panel space-y-4" aria-labelledby="professional-code">
                            <h2 id="professional-code" className="font-semibold">Compartilhe seu código</h2>
                            <ol className="list-decimal space-y-1 pl-5 text-sm text-slate-400">
                                <li>Gere seu código e envie para a pessoa que você vai acompanhar.</li>
                                <li>Ela usa o código em <strong>Quero receber acompanhamento</strong> para convidar você.</li>
                                <li>Aceite o convite nesta página para poder enviar o plano para a conta dela.</li>
                            </ol>
                            {data.code && (
                                <div className="flex flex-wrap items-end gap-3">
                                    <label className="block min-w-0 flex-1 basis-64 text-sm">
                                        Seu código
                                        <input ref={codeField} className="field-control mt-1 font-mono" value={data.code} readOnly />
                                    </label>
                                    <button type="button" className="button-primary" disabled={busy} onClick={copyCode}>Copiar código</button>
                                </div>
                            )}
                            {data.code && <p className="text-sm text-slate-400">Ao gerar outro código, use o novo nos próximos convites.</p>}
                            <button type="button" className={data.code ? 'button-secondary' : 'button-primary'} disabled={busy} onClick={() =>
                                change('post', '/code', null, 'Código gerado. Copie e envie para a pessoa que você vai acompanhar.',
                                    'Não foi possível gerar seu código. Tente novamente.')}>
                                {data.code ? 'Gerar outro código' : 'Gerar meu código'}
                            </button>
                        </section>
                    )}
                    {receiving !== null && (
                        <AccessList links={links} receiving={receiving} busy={busy} onAccept={accept}
                            onRemove={remove} onImport={setSelectedId} />
                    )}
                    {selected && (
                        <PlanUpload link={selected} onClose={() => setSelectedId(null)} onImported={message => {
                            setError('');
                            setNotice(message);
                            setSelectedId(null);
                        }} />
                    )}
                    {receiving === true && (
                        <section className="section-panel space-y-3" aria-labelledby="professional-audit">
                            <h2 id="professional-audit" className="font-semibold">Planos recebidos na minha conta</h2>
                            {data.activity.length === 0 ? <p className="text-sm text-slate-400">Você ainda não recebeu dietas ou fichas de treino de um profissional.</p> : (
                                <ul className="divide-y divide-slate-800">
                                    {data.activity.map(entry => (
                                        <li key={entry.id} className="flex flex-wrap justify-between gap-2 py-3 text-sm">
                                            <span>{entry.name || 'Conta removida'} · {entry.scope === 1 ? 'Dieta enviada' : 'Ficha de treino enviada'}</span>
                                            <time dateTime={entry.createdAt} className="text-slate-400">{dateTime.format(new Date(entry.createdAt))}</time>
                                        </li>
                                    ))}
                                </ul>
                            )}
                        </section>
                    )}
                </>
            )}
        </div>
    );
}
