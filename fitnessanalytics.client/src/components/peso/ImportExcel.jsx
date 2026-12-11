import { useRef, useState } from 'react';
import { FileSpreadsheet, UploadCloud } from 'lucide-react';
import ImportTemplateActions from '../layout/ImportTemplateActions';
import SpreadsheetImportGate from '../layout/SpreadsheetImportGate';
import { getApiError } from '../../service/Api';
import { downloadEvaluationTemplate, uploadEvaluationSpreadsheet } from '../../service/body';
import { downloadPdfTemplate } from '../../service/pdfTemplates';
import { formatEvaluationDate, formatMeasurement } from './format';

export default function ImportExcel({ onImported }) {
    const input = useRef(null);
    const [file, setFile] = useState(null);
    const [preview, setPreview] = useState(null);
    const [action, setAction] = useState('');
    const [error, setError] = useState('');
    const [notice, setNotice] = useState('');

    async function handleDownload(format) {
        setAction('download');
        setError('');
        try {
            if (format === 'pdf') await downloadPdfTemplate('evaluations');
            else await downloadEvaluationTemplate();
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
                setError(getApiError(error, 'Não foi possível processar o arquivo de avaliações.'));
            }
        } finally {
            setAction('');
        }
    }

    return (
        <div id="importar-avaliacoes" className="section-panel scroll-mt-24">
            <div className="mb-4 flex items-center gap-3">
                <div className="metric-icon">
                    <FileSpreadsheet size={22} aria-hidden="true" />
                </div>
                <div>
                    <h3 className="font-semibold text-white">Importar avaliações</h3>
                    <p className="text-sm text-slate-400">Data e peso são obrigatórios. As demais medidas são opcionais.</p>
                </div>
            </div>

            <div className="mb-4">
                <ImportTemplateActions onDownload={handleDownload} disabled={Boolean(action)} />
            </div>

            <SpreadsheetImportGate>
                <div className="flex flex-wrap items-center gap-3">
                    <button type="button" onClick={() => input.current.click()} disabled={Boolean(action)} className="button-secondary">
                        <UploadCloud size={17} aria-hidden="true" /> Escolher avaliação
                    </button>
                    <span className="min-w-0 break-all text-sm text-slate-400">{file?.name ?? 'Excel ou PDF de até 5 MB'}</span>
                    <input
                        ref={input}
                        type="file"
                        accept=".xlsx,.pdf"
                        disabled={Boolean(action)}
                        hidden
                        onChange={event => {
                            const selected = event.target.files[0];
                            const invalid = selected && (!/\.(xlsx|pdf)$/i.test(selected.name) || !selected.size || selected.size > 5 * 1024 * 1024);
                            if (invalid) event.target.value = '';
                            setFile(invalid ? null : selected ?? null);
                            setError(invalid ? 'Selecione um arquivo .xlsx ou .pdf de até 5 MB.' : '');
                            setPreview(null);
                            setNotice('');
                        }}
                    />
                </div>
                <p className="mt-2 text-sm text-slate-400">Se usar o modelo PDF, preencha os campos e salve o arquivo antes de enviar.</p>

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
                    <button type="button" onClick={() => handleUpload(true)} disabled={!file || Boolean(action)} className="button-secondary">
                        {action === 'preview' ? 'Revisando…' : 'Revisar avaliação'}
                    </button>
                    {preview?.isValid && (
                        <button type="button" onClick={() => handleUpload(false)} disabled={Boolean(action)} className="button-primary">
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
