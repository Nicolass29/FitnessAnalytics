import { Moon, Sun } from 'lucide-react';
import { useAuth } from '../../auth/useAuth';
import { Brand } from './Slidebar';

const themes = [
    { value: 'light', label: 'Claro', Icon: Sun },
    { value: 'dark', label: 'Escuro', Icon: Moon },
];

export default function Header({ theme, onThemeChange, showNavigation }) {
    const { logout } = useAuth();

    return (
        <header className="app-toolbar sticky top-0 z-30 border-b border-slate-800">
            <div className="mx-auto flex min-h-16 max-w-7xl items-center justify-between gap-2 px-4 sm:px-8 lg:px-10">
                <div className={showNavigation ? 'min-w-0 lg:hidden' : 'min-w-0'}><Brand /></div>
                {showNavigation && (
                    <button className="ml-auto min-h-11 rounded-xl px-3 text-sm font-semibold text-accent hover:bg-accent-soft" type="button"
                        onClick={logout}>Sair</button>
                )}
                <div role="group" aria-label="Tema" className="flex shrink-0 items-center gap-1 rounded-xl border border-slate-800 bg-slate-950 p-1">
                    {themes.map(({ value, label, Icon }) => (
                        <button
                            key={value}
                            type="button"
                            aria-label={label}
                            aria-pressed={theme === value}
                            onClick={() => onThemeChange(value)}
                            className={`flex min-h-9 min-w-9 items-center justify-center gap-1.5 rounded-lg px-2.5 text-sm font-semibold ${theme === value
                                ? 'bg-accent-soft text-accent'
                                : 'text-slate-400 hover:bg-slate-800 hover:text-white'}`}
                        >
                            <Icon size={16} aria-hidden="true" />
                            <span className="hidden sm:inline">{label}</span>
                        </button>
                    ))}
                </div>
            </div>
        </header>
    );
}
