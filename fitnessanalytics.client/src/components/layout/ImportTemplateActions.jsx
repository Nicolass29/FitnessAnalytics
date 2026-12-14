import { Download } from 'lucide-react';

export default function ImportTemplateActions({ onDownload, disabled }) {
    return (
        <div className="space-y-2">
            <p className="text-sm text-slate-400">Baixe o modelo, preencha e salve o arquivo. Depois, envie para revisar e confirmar.</p>
            <div role="group" aria-label="Formato do modelo" className="flex flex-wrap items-center gap-2">
                <span className="text-sm font-medium text-slate-400">Baixar modelo</span>
                <button type="button" className="button-secondary" onClick={() => onDownload('xlsx')} disabled={disabled}>
                    <Download size={16} aria-hidden="true" /> Excel
                </button>
                <button type="button" className="button-secondary" onClick={() => onDownload('pdf')} disabled={disabled}>
                    <Download size={16} aria-hidden="true" /> PDF
                </button>
            </div>
        </div>
    );
}