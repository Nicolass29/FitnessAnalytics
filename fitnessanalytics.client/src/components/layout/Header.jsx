import { Moon, Sun } from 'lucide-react';
import { useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { useAuth } from '../../auth/useAuth';
import { getApiError } from '../../service/Api';
import { Brand } from './Slidebar';

const themes = [
    { value: 'light', label: 'Claro', Icon: Sun },
    { value: 'dark', label: 'Escuro', Icon: Moon },
];

export default function Header({ theme, onThemeChange }) {
    const { status, logout } = useAuth();
    const { pathname } = useLocation();
    const [pending, setPending] = useState(false);
    const [error, setError] = useState('');

    async function handleLogout() {
        setError('');
        setPending(true);
        try {
            await logout();
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível sair. Tente novamente.'));
        } finally {
            setPending(false);
        }
    }

    return (
        <header className="app-toolbar sticky top-0 z-30 border-b border-slate-800">
            <div className="mx-auto flex min-h-16 max-w-7xl items-center justify-between gap-2 px-4 sm:px-8 lg:justify-end lg:px-10">
                <div className="min-w-0 lg:hidden"><Brand /></div>
                {status === 'authenticated' && (
                    <button className="ml-auto min-h-11 px-2 text-sm font-medium text-accent" type="button"
                        onClick={handleLogout} disabled={pending}>{pending ? 'Saindo…' : 'Sair'}</button>
                )}
                {status === 'anonymous' && pathname === '/' && (
                    <Link to="/login" className="ml-auto px-2 py-3 text-sm font-medium text-accent">Entrar</Link>
                )}
                <div role="group" aria-label="Tema" className="flex shrink-0 items-center gap-1 rounded-xl border border-slate-800 bg-slate-950 p-1">
                    {themes.map(({ value, label, Icon }) => (
                        <button
                            key={value}
                            type="button"
                            aria-label={label}
                            aria-pressed={theme === value}
                            onClick={() => onThemeChange(value)}
                            className={`flex min-h-8 min-w-8 items-center justify-center gap-1.5 rounded-lg px-2 text-sm font-medium transition-colors ${theme === value
                                ? 'bg-accent-soft text-accent'
                                : 'text-slate-400 hover:bg-slate-800 hover:text-white'}`}
                        >
                            <Icon size={16} aria-hidden="true" />
                            <span className="hidden sm:inline">{label}</span>
                        </button>
                    ))}
                </div>
            </div>
            {error && <p role="alert" className="mx-auto max-w-7xl px-4 pb-2 text-sm sm:px-8 lg:px-10">{error}</p>}
        </header>
    );
}
