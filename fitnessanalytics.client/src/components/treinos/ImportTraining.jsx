import { useId, useRef, useState } from 'react';
import { Download, FileSpreadsheet, UploadCloud, X } from 'lucide-react';
import SpreadsheetImportGate from '../layout/SpreadsheetImportGate';
import { getApiError } from '../../service/Api';
import { downloadWorkoutTemplate, importWorkouts, previewWorkoutImport } from '../../service/workouts';

const actions = {
    Create: 'Novo treino',
    NewVersion: 'Nova versão',
    NoChanges: 'Sem alterações',
};

const controlClass = 'inline-flex items-center gap-2 rounded-lg bg-slate-800 px-4 py-2.5 text-sm font-medium text-slate-300 hover:bg-slate-700 disabled:opacity-40';
const primaryClass = 'inline-flex items-center gap-2 rounded-lg bg-accent-fill px-4 py-2.5 text-sm font-medium text-on-accent hover:bg-accent-hover disabled:cursor-not-allowed disabled:bg-slate-800 disabled:text-slate-500';

export default function ImportTraining({ onImported }) {
    const inputId = useId();
    const inputRef = useRef(null);
    const [file, setFile] = useState(null);
    const [preview, setPreview] = useState(null);
    const [feedback, setFeedback] = useState('');
    const [error, setError] = useState('');
    const [rowErrors, setRowErrors] = useState([]);
    const [busy, setBusy] = useState(null);

    function selectFile(selected) {
        setFile(null);
        setPreview(null);
        setError('');
        setFeedback('');
        setRowErrors([]);

        if (!selected) {
            inputRef.current.value = '';
            return;
        }
        if (!/\.xlsx$/i.test(selected.name) || !selected.size || selected.size > 10 * 1024 * 1024) {
            setError('Selecione um arquivo .xlsx válido de até 10 MB.');
            inputRef.current.value = '';
            return;
        }
        setFile(selected);
    }

    async function downloadTemplate() {
        setBusy('download');
        setError('');
        try {
            await downloadWorkoutTemplate();
        } catch (downloadError) {
            setError(getApiError(downloadError, 'Não foi possível baixar o modelo de treino.'));
        } finally {
            setBusy(null);
        }
    }

    async function validateFile() {
        if (!file || busy) return;
        setBusy('preview');
        setPreview(null);
        setError('');
        setRowErrors([]);
        try {
            const result = await previewWorkoutImport(file);
            setPreview(result);
            setRowErrors(result.errors ?? []);
        } catch (previewError) {
            setError(getApiError(previewError, 'Não foi possível validar a planilha.'));
        } finally {
            setBusy(null);
        }
    }

    async function confirmImport() {
        if (!file || !preview?.isValid || busy) return;
        setBusy('import');
        setError('');
        setRowErrors([]);
        try {
            const result = await importWorkouts(file);
            selectFile(null);
            setFeedback(result.message || 'Importação concluída.');
            onImported();
        } catch (importError) {
            setRowErrors(importError.response?.data?.errors ?? []);
            setError(getApiError(importError, 'Não foi possível importar a planilha.'));
        } finally {
            setBusy(null);
        }
    }

    return (
        <section id="importar-treinos" className="section-panel scroll-mt-20">
            <div className="mb-5 flex flex-wrap items-center justify-between gap-4">
                <div>
                    <div className="flex items-center gap-2">
                        <FileSpreadsheet size={21} className="text-accent" />
                        <h2 className="text-xl font-bold text-white">Importar novo treino</h2>
                    </div>
                    <p className="mt-1 text-sm text-slate-400">Atualize seu plano de treino com uma planilha.</p>
                </div>
                <button type="button" disabled={!!busy} onClick={downloadTemplate} className={controlClass}>
                    <Download size={16} /> {busy === 'download' ? 'Baixando…' : 'Baixar modelo'}
                </button>
            </div>

            <SpreadsheetImportGate>
                <div
                    onDragOver={(event) => event.preventDefault()}
                    onDrop={(event) => {
                        event.preventDefault();
                        if (!busy && event.dataTransfer.files.length) {
                            inputRef.current.value = '';
                            selectFile(event.dataTransfer.files[0]);
                        }
                    }}
                >
                    <input
                        ref={inputRef}
                        id={inputId}
                        type="file"
                        accept=".xlsx"
                        onChange={(event) => selectFile(event.target.files[0])}
                        disabled={!!busy}
                        className="peer sr-only"
                    />
                    <label
                        htmlFor={inputId}
                        className="flex cursor-pointer flex-col items-center gap-2 rounded-xl border border-dashed border-slate-700 bg-slate-800/30 px-5 py-8 text-center hover:border-accent/50 hover:bg-slate-800/60 peer-focus-visible:ring-2 peer-focus-visible:ring-accent peer-disabled:cursor-wait"
                    >
                        <UploadCloud size={28} className="mb-2 text-accent" />
                        <span className="font-medium text-white">Selecione ou arraste sua planilha</span>
                        <span className="text-sm text-slate-400">Arquivo .xlsx de até 10 MB</span>
                    </label>
                </div>

                {file && (
                    <div className="mt-4 flex items-center justify-between gap-3 rounded-lg border border-slate-700 bg-slate-800/50 px-4 py-2">
                        <p className="min-w-0 break-all text-sm font-medium text-white">{file.name}</p>
                        <button
                            type="button"
                            onClick={() => selectFile(null)}
                            disabled={!!busy}
                            aria-label="Remover planilha de treino"
                            className="rounded-lg p-2 text-slate-400 hover:bg-slate-700 hover:text-red-400 disabled:opacity-40"
                        >
                            <X size={18} />
                        </button>
                    </div>
                )}

                {preview && (
                    <div className="mt-4 rounded-lg border border-slate-700 bg-slate-800/40 p-4">
                        <h3 className="font-medium text-white">Prévia da importação</h3>
                        <p className="mt-1 text-sm text-slate-400">
                            {preview.totalWorkouts} treinos · {preview.totalExercises} exercícios
                        </p>
                        {preview.workouts.map((workout) => (
                            <details key={workout.name} className="mt-3 text-sm text-slate-300">
                                <summary className="cursor-pointer text-white">
                                    {workout.name} · {actions[workout.action] ?? 'Revisar'} · {workout.exerciseCount} exercícios
                                </summary>
                                {workout.focus && <p className="ml-4 mt-1">{workout.focus}</p>}
                                <ul className="ml-4 mt-2 list-disc space-y-1 pl-4">
                                    {workout.exercises.map((exercise) => (
                                        <li key={exercise.excelRow}>{exercise.exerciseName} · {exercise.type === 'Cardio'
                                            ? `${exercise.targetDurationSeconds}s`
                                            : `${exercise.targetSets} × ${exercise.targetReps}`}</li>
                                    ))}
                                </ul>
                            </details>
                        ))}
                    </div>
                )}

                {feedback && <p role="status" className="mt-4 text-sm text-accent">{feedback}</p>}

                <div className="mt-5 flex flex-wrap justify-end gap-3">
                    {preview?.isValid ? (
                        <button type="button" onClick={confirmImport} disabled={!!busy} className={primaryClass}>
                            <UploadCloud size={17} /> {busy === 'import' ? 'Importando…' : 'Confirmar importação'}
                        </button>
                    ) : (
                        <button type="button" onClick={validateFile} disabled={!file || !!busy} className={primaryClass}>
                            <FileSpreadsheet size={17} /> {busy === 'preview' ? 'Validando…' : 'Validar planilha'}
                        </button>
                    )}
                </div>
            </SpreadsheetImportGate>
            {(error || rowErrors.length > 0) && (
                <div role="alert" className="mt-4 space-y-2 rounded-lg border border-red-500/20 bg-red-500/10 p-3 text-sm text-red-300">
                    {error && <p>{error}</p>}
                    {rowErrors.length > 0 && (
                        <ul className="list-disc space-y-1 pl-5">
                            {rowErrors.map((item, index) => (
                                <li key={index}>
                                    {[item.sheet, item.row > 0 && `linha ${item.row}`, item.column].filter(Boolean).join(' · ')}
                                    {' — '}{item.message}
                                </li>
                            ))}
                        </ul>
                    )}
                </div>
            )}
        </section>
    );
}
