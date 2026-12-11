import {
    LayoutDashboard,
    Scale,
    Utensils,
    Dumbbell,
    Settings,
    LogOut,
} from 'lucide-react'

import { Link, NavLink } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'

const menuItems = [
    { label: 'Visão geral', shortLabel: 'Resumo', path: '/dashboard', icon: LayoutDashboard },
    { label: 'Peso e medidas', shortLabel: 'Medidas', path: '/peso', icon: Scale },
    { label: 'Alimentação', shortLabel: 'Dieta', path: '/alimentacao', icon: Utensils },
    { label: 'Treinos', shortLabel: 'Treinos', path: '/treinos', icon: Dumbbell },
    { label: 'Configurações', shortLabel: 'Ajustes', path: '/configuracoes', icon: Settings },
]

const navigationItem = 'flex min-w-0 flex-col items-center gap-1 rounded-xl px-1 py-2 text-xs lg:flex-row lg:gap-3 lg:px-3.5 lg:py-3 lg:text-sm'

export function Brand() {
    return (
        <Link to="/" className="inline-flex min-w-0 items-center gap-2.5 text-base font-semibold tracking-tight sm:text-lg">
            <img src="/favicon-64.png" alt="" width={36} height={36} className="shrink-0 rounded-xl" />
            Ritmado
        </Link>
    );
}

export default function Slidebar() {
    const { logout } = useAuth()

    return (
        <aside className="app-navigation fixed inset-x-0 bottom-0 z-40 border-t border-slate-800 lg:inset-y-0 lg:right-auto lg:flex lg:w-64 lg:flex-col lg:overflow-y-auto lg:border-t-0 lg:border-r lg:px-5 lg:py-7">
            <div className="hidden px-2 pb-8 lg:block"><Brand /></div>

            <nav aria-label="Navegação principal" className="mx-auto grid max-w-xl grid-cols-6 gap-0.5 px-2 py-1.5 lg:mx-0 lg:flex lg:flex-1 lg:flex-col lg:gap-1.5 lg:px-0 lg:py-0">
                {menuItems.map(({ label, shortLabel, path, icon: Icon }) => (
                    <NavLink
                        key={path}
                        to={path}
                        aria-label={label}
                        className={({ isActive }) =>
                            `app-nav-link ${navigationItem}
                            ${isActive
                                ? 'bg-accent-soft font-semibold text-accent'
                                : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                            }`
                        }
                    >
                        <Icon size={19} className="shrink-0" aria-hidden="true" />
                        <span className="lg:hidden">{shortLabel}</span>
                        <span className="hidden lg:inline">{label}</span>
                    </NavLink>
                ))}
                <div className="lg:mt-auto lg:border-t lg:border-slate-800 lg:pt-3">
                    <button type="button" onClick={logout}
                        className={`${navigationItem} w-full text-rose-400 hover:bg-rose-500/10`}>
                        <LogOut size={19} className="shrink-0" aria-hidden="true" />
                        <span>Sair</span>
                    </button>
                </div>
            </nav>
        </aside>
    )
}
