export default function Header({ theme, onThemeChange }) {
    return (
        <header className="flex flex-wrap items-center justify-between gap-4 border-b border-slate-800 bg-slate-950 px-8 py-5">
            <div>
                <h2 className="text-xl font-bold text-white">
                    Visão geral
                </h2>
                <p className="mt-1 text-sm text-slate-400">
                    Acompanhe sua evolução física.
                </p>
            </div>

            <label className="flex items-center gap-2 text-sm text-slate-400">
                Tema
                <select
                    value={theme}
                    onChange={(event) => onThemeChange(event.target.value)}
                    className="rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-sm text-white"
                >
                    <option value="light">Claro</option>
                    <option value="dark">Escuro</option>
                </select>
            </label>
        </header>
    );
}
