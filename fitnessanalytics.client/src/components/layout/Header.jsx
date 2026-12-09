import { Moon, Sun } from 'lucide-react';
import { Brand } from './Slidebar';

const themes = [
    { value: 'light', label: 'Claro', Icon: Sun },
    { value: 'dark', label: 'Escuro', Icon: Moon },
];

export default function Header({ theme, onThemeChange, csrfToken }) {
    return (
        <header className="app-toolbar sticky top-0 z-30 border-b border-slate-800">
            <div className="mx-auto flex min-h-16 max-w-7xl items-center justify-between gap-2 px-4 sm:px-8 lg:justify-end lg:px-10">
                <div className="min-w-0 lg:hidden"><Brand /></div>
                {csrfToken && (
                    <form action="/api/auth/logout" method="post" className="ml-auto">
                        <input type="hidden" name="__RequestVerificationToken" value={csrfToken} />
                        <button className="min-h-11 px-2 text-sm font-medium text-accent" type="submit">Sair</button>
                    </form>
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
        </header>
    );
}
