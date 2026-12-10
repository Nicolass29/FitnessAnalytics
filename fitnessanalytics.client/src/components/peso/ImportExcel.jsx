import { useRef, useState } from 'react';
import { Download, FileSpreadsheet } from 'lucide-react';
import SpreadsheetImportGate from '../layout/SpreadsheetImportGate';
import { getApiError } from '../../service/Api';
import { downloadEvaluationTemplate, uploadEvaluationSpreadsheet } from '../../service/body';
import { formatEvaluationDate, formatMeasurement } from './format';

export default function ImportExcel({ onImported }) {
    const input = useRef(null);
    const [file, setFile] = useState(null);
    const [preview, setPreview] = useState(null);
    const [action, setAction] = useState('');
    const [error, setError] = useState('');
    const [notice, setNotice] = useState('');

    async function handleDownload() {
        setAction('download');
        setError('');
        try {
            await downloadEvaluationTemplate();
        } catch (error) {
            setError(getApiError(error, 'Não foi possível baixar o modelo.'));
        } finally {
            setAction('');
        }
    }

    async function handleUpload(previewOnly) {
        setAction(previewOnly ? 'preview' : 'import');
        setError('');
        setNotice('');
        try {
            const result = await uploadEvaluationSpreadsheet(file, previewOnly);
            if (previewOnly) {
                setPreview(result);
            } else {
                const message = result.imported === 1 ? '1 avaliação importada.' : `${result.imported} avaliações importadas.`;
                setFile(null);
                setPreview(null);
                input.current.value = '';
                setNotice(message);
                onImported();
            }
        } catch (error) {
            const result = error.response?.data;
            if (Array.isArray(result?.items) && Array.isArray(result.errors)) {
                setPreview(result);
            } else {
                setPreview(null);
                setError(getApiError(error, 'Não foi possível processar a planilha de avaliações.'));
            }
        } finally {
            setAction('');
        }
    }

    return (
        <div id="importar-avaliacoes" className="section-panel scroll-mt-24">
            <div className="mb-4 flex items-center gap-3">
                <div className="rounded-lg bg-accent-soft p-2">
                    <FileSpreadsheet className="text-accent" size={22} />
                </div>
                <div>
                    <h3 className="font-semibold text-white">Importar avaliações</h3>
                    <p className="text-sm text-slate-400">Data e peso são obrigatórios. As demais medidas são opcionais.</p>
                </div>
            </div>

            <button type="button" onClick={handleDownload} disabled={Boolean(action)} className="mb-4 inline-flex items-center gap-2 text-sm font-medium text-accent hover:underline disabled:opacity-60">
                <Download size={16} /> {action === 'download' ? 'Baixando…' : 'Baixar modelo de avaliações'}
            </button>

            <SpreadsheetImportGate>
                <label className="block text-sm text-slate-300">
                    Planilha de avaliações (.xlsx, até 5 MB)
                    <input
                        ref={input}
                        type="file"
                        accept=".xlsx"
                        disabled={Boolean(action)}
                        onChange={event => {
                            const selected = event.target.files[0];
                            const invalid = selected && (!/\.xlsx$/i.test(selected.name) || !selected.size || selected.size > 5 * 1024 * 1024);
                            if (invalid) event.target.value = '';
                            setFile(invalid ? null : selected ?? null);
                            setError(invalid ? 'Selecione uma planilha .xlsx de até 5 MB.' : '');
                            setPreview(null);
                            setNotice('');
                        }}
                        className="mt-2 block w-full text-sm text-slate-300 file:mr-3 file:rounded-lg file:border-0 file:bg-slate-800 file:px-3 file:py-2 file:text-slate-200 disabled:opacity-50"
                    />
                </label>

                {notice && <p role="status" className="mt-4 text-sm text-success">{notice}</p>}
                {preview && (
                    <div className="mt-4">
                        {preview.errors.length > 0 && (
                            <ul role="alert" className="mb-4 max-h-40 list-disc space-y-1 overflow-auto rounded-lg bg-rose-500/10 py-3 pl-8 pr-3 text-sm text-rose-300">
                                {preview.errors.map(({ row, message }, index) => (
                                    <li key={`${row}-${index}`}>{row > 0 ? `Linha ${row} — ` : ''}{message}</li>
                                ))}
                            </ul>
                        )}
                        {preview.items.length > 0 && <EvaluationPreview items={preview.items} />}
                    </div>
                )}

                <div className="mt-4 flex flex-wrap gap-3">
                    <button type="button" onClick={() => handleUpload(true)} disabled={!file || Boolean(action)} className="rounded-lg border border-slate-700 px-4 py-2 text-sm font-semibold text-white hover:bg-slate-800 disabled:opacity-50">
                        {action === 'preview' ? 'Revisando…' : 'Revisar planilha'}
                    </button>
                    {preview?.isValid && (
                        <button type="button" onClick={() => handleUpload(false)} disabled={Boolean(action)} className="rounded-lg bg-accent-fill px-4 py-2 text-sm font-semibold text-on-accent hover:bg-accent-hover disabled:opacity-50">
                            {action === 'import' ? 'Importando…' : 'Confirmar importação'}
                        </button>
                    )}
                </div>
            </SpreadsheetImportGate>
            {error && <p role="alert" className="mt-4 text-sm text-rose-400">{error}</p>}
        </div>
    );
}

function EvaluationPreview({ items }) {
    return (
        <div className="max-h-64 overflow-auto rounded-lg border border-slate-700">
            <table className="w-full text-left text-sm text-slate-300">
                <caption className="p-2 text-left">
                    {items.length} {items.length === 1 ? 'avaliação' : 'avaliações'} na prévia
                </caption>
                <thead className="bg-slate-800 text-slate-300">
                    <tr>
                        {['Linha', 'Data', 'Peso', 'Gordura', 'Músculo', 'Cintura', 'IMC', 'Metabolismo basal'].map(label => (
                            <th scope="col" key={label} className="whitespace-nowrap p-2">{label}</th>
                        ))}
                    </tr>
                </thead>
                <tbody>
                    {items.map(({ row, evaluation }) => (
                        <tr key={row} className="whitespace-nowrap border-t border-slate-800">
                            <th scope="row" className="p-2 font-normal">{row}</th>
                            <td className="p-2">{formatEvaluationDate(evaluation.date)}</td>
                            <td className="p-2">{formatMeasurement(evaluation.weightKg, 'kg')}</td>
                            <td className="p-2">{formatMeasurement(evaluation.bodyFatPct, '%')}</td>
                            <td className="p-2">{formatMeasurement(evaluation.muscleMassKg, 'kg')}</td>
                            <td className="p-2">{formatMeasurement(evaluation.waistCm, 'cm')}</td>
                            <td className="p-2">{formatMeasurement(evaluation.bmi)}</td>
                            <td className="p-2">{formatMeasurement(evaluation.basalMetabolism, 'kcal')}</td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    );
}
