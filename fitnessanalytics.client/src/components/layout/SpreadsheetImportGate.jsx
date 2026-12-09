import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/useAuth';

export default function SpreadsheetImportGate({ children }) {
    const { user } = useAuth();
    if (user?.profileComplete) return children;

    return (
        <div className="space-y-2 rounded-xl border border-slate-800 bg-slate-950/55 p-4">
            <p className="font-semibold">Complete o perfil para importar planilhas</p>
            <p className="text-sm text-slate-400">Informe sua data de nascimento, seu sexo e sua altura.</p>
            <Link to="/perfil" className="inline-block text-sm font-semibold text-accent underline underline-offset-4">
                Completar meu perfil
            </Link>
        </div>
    );
}
