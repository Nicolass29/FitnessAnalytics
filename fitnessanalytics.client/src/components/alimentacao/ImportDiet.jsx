import { useEffect, useRef, useState } from 'react';
import { Download, FileSpreadsheet, UploadCloud, X } from 'lucide-react';
import { useLocation } from 'react-router-dom';
import SpreadsheetImportGate from '../layout/SpreadsheetImportGate';
import { getApiError } from '../../service/Api';
import { downloadDietTemplate, previewDietImport } from '../../service/nutrition';

export default function ImportDiet({ onImport, disabled, hasActiveDiet }) {
    const { hash } = useLocation();
    const sectionRef = useRef(null);
    const inputRef = useRef(null);
    const [file, setFile] = useState(null);
    const [preview, setPreview] = useState(null);
    const [operation, setOperation] = useState(null);
    const [error, setError] = useState(null);
    const [success, setSuccess] = useState(null);

    useEffect(() => {
        if (hash === '#configurar-dieta') sectionRef.current?.focus();
    }, [hash]);

    function clearFile() {
        inputRef.current.value = '';
        setFile(null);
        setPreview(null);
        setError(null);
        setSuccess(null);
    }

    function selectFile(selected) {
        if (!selected) return;

        setPreview(null);
        setError(null);
        setSuccess(null);

        if (!selected.name.toLowerCase().endsWith('.xlsx') || selected.size === 0 || selected.size > 5 * 1024 * 1024) {
            clearFile();
            setError('Selecione uma planilha .xlsx de até 5 MB com conteúdo.');
            return;
        }

        setFile(selected);
    }

    async function handleDownload() {
        setOperation('download');
        setError(null);
        try {
            await downloadDietTemplate();
        } catch (error) {
            setError(getApiError(error, 'Não foi possível baixar o modelo.'));
        } finally {
            setOperation(null);
        }
    }

    async function handlePreview() {
        setOperation('preview');
        setError(null);
        setPreview(null);
        try {
            setPreview(await previewDietImport(file));
        } catch (error) {
            setError(getApiError(error, 'Não foi possível validar a planilha.'));
        } finally {
            setOperation(null);
        }
    }

    async function handleImport() {
        setOperation('import');
        setError(null);
        try {
            await onImport(file);
            clearFile();
            setSuccess('Dieta importada com sucesso.');
        } catch (error) {
            const validation = error.response?.data;
            if (Array.isArray(validation?.errors)) {
                setPreview(validation);
            } else {
                setError(getApiError(error, 'Não foi possível importar a dieta.'));
            }
        } finally {
            setOperation(null);
        }
    }

    return (
        <section id="configurar-dieta" ref={sectionRef} tabIndex={-1} aria-labelledby="titulo-importar-dieta"
            className="section-panel scroll-mt-24">
            <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
                <div>
                    <h2 id="titulo-importar-dieta" className="flex items-center gap-2 text-xl font-bold text-white">
                        <FileSpreadsheet size={21} className="text-accent" aria-hidden="true" />
                        Importar nova dieta
                    </h2>
                    <p className="mt-1 text-sm text-slate-400">
                        Preencha o modelo e confira a prévia antes de salvar.
                    </p>
                </div>
                <button
                    type="button"
                    onClick={handleDownload}
                    disabled={operation !== null}
                    className="inline-flex items-center gap-2 rounded-lg border border-slate-700 px-3 py-2 text-sm text-white hover:bg-slate-800 disabled:opacity-50"
                >
                    <Download size={16} aria-hidden="true" />
                    {operation === 'download' ? 'Baixando…' : 'Baixar modelo'}
                </button>
            </div>

            <SpreadsheetImportGate>
                <label
                    className="flex cursor-pointer flex-col items-center gap-2 rounded-xl border border-dashed border-slate-700 bg-slate-800/30 px-5 py-8 text-center hover:border-accent/50 focus-within:ring-2 focus-within:ring-accent"
                    onDragOver={(event) => event.preventDefault()}
                    onDrop={(event) => {
                        event.preventDefault();
                        if (!operation) {
                            inputRef.current.value = '';
                            selectFile(event.dataTransfer.files[0]);
                        }
                    }}
                >
                    <UploadCloud size={27} className="text-accent" aria-hidden="true" />
                    <span className="font-medium text-white">Selecione ou arraste sua planilha</span>
                    <span className="text-sm text-slate-400">Arquivo .xlsx de até 5 MB</span>
                    <input
                        ref={inputRef}
                        type="file"
                        accept=".xlsx"
                        disabled={operation !== null}
                        onChange={(event) => selectFile(event.target.files[0])}
                        className="sr-only"
                    />
                </label>

                {file && (
                    <div className="mt-4 flex items-center justify-between gap-3 rounded-lg border border-slate-700 bg-slate-800/50 p-3">
                        <p className="truncate text-sm font-medium text-white">{file.name}</p>
                        <button
                            type="button"
                            onClick={clearFile}
                            disabled={operation !== null}
                            aria-label="Remover arquivo"
                            className="rounded-lg p-2 text-slate-400 hover:bg-slate-700 hover:text-red-400 disabled:opacity-50"
                        >
                            <X size={18} aria-hidden="true" />
                        </button>
                    </div>
                )}

                {preview?.isValid && (
                    <div className="mt-4 rounded-xl border border-slate-700 p-4">
                        <h3 className="font-semibold text-white">Prévia da dieta</h3>
                        <p className="mt-2 text-sm text-slate-400">
                            {preview.goal} · {preview.dailyCalories.toLocaleString('pt-BR')} kcal por dia
                            {preview.proteinGoalG > 0 && ` · ${preview.proteinGoalG} g de proteína`}
                        </p>
                        <ul className="mt-3 divide-y divide-slate-800">
                            {preview.meals.map((meal, index) => (
                                <li key={index} className="py-2 text-sm text-slate-400">
                                    <span className="font-medium text-white">{meal.time} · {meal.name}</span>
                                    {meal.foods.length > 0 && <p className="mt-1">{meal.foods.join(' · ')}</p>}
                                </li>
                            ))}
                        </ul>
                        {hasActiveDiet && <p className="mt-3 text-sm text-amber-300">Ao confirmar, a dieta anterior será arquivada.</p>}
                    </div>
                )}

                {preview && !preview.isValid && (
                    <div role="alert" className="mt-4 rounded-lg border border-red-500/30 bg-red-500/10 p-4 text-sm text-red-300">
                        <p className="font-semibold">Corrija a planilha antes de importar.</p>
                        <ul className="mt-2 list-disc space-y-1 pl-5">
                            {preview.errors.map((item, index) => (
                                <li key={index}>
                                    {item.row > 0 && `Linha ${item.row} · `}{item.column} — {item.message}
                                </li>
                            ))}
                        </ul>
                    </div>
                )}

                {success && <p role="status" className="mt-4 text-sm text-accent">{success}</p>}

                <div className="mt-5 flex flex-wrap justify-end gap-3">
                    <button
                        type="button"
                        onClick={handlePreview}
                        disabled={!file || preview?.isValid || operation !== null}
                        className="rounded-lg border border-slate-700 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800 disabled:opacity-50"
                    >
                        {operation === 'preview' ? 'Validando…' : 'Conferir planilha'}
                    </button>
                    {preview?.isValid && (
                        <button
                            type="button"
                            onClick={handleImport}
                            disabled={disabled || operation !== null}
                            className="rounded-lg bg-accent-fill px-4 py-2 text-sm font-medium text-on-accent hover:bg-accent-hover disabled:opacity-50"
                        >
                            {operation === 'import' ? 'Importando…' : 'Confirmar importação'}
                        </button>
                    )}
                </div>
            </SpreadsheetImportGate>
            {error && <p role="alert" className="mt-4 text-sm text-red-400">{error}</p>}
        </section>
    );
}
