import { Moon, Sun } from 'lucide-react';

export default function Header({ theme, onThemeChange }) {
    const Icon = theme === 'light' ? Sun : Moon;

    return (
        <div className="mx-auto flex max-w-7xl justify-end px-4 pt-4 sm:px-8 lg:px-10">
            <label className="flex items-center gap-2 rounded-xl border border-slate-800 bg-slate-900 py-1 pl-3 pr-2 text-sm text-slate-400">
                <Icon size={16} aria-hidden="true" />
                <span>Tema</span>
                <select
                    value={theme}
                    onChange={(event) => onThemeChange(event.target.value)}
                    className="rounded-md bg-slate-900 py-1.5 pl-1 pr-2 font-semibold text-white"
                >
                    <option value="light">Claro</option>
                    <option value="dark">Escuro</option>
                </select>
            </label>
        </div>
    );
}
