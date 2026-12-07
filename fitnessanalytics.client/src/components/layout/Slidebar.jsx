import {
    LayoutDashboard,
    Scale,
    Utensils,
    Dumbbell,
    UserRound,
    Activity,
} from 'lucide-react'

import { NavLink } from 'react-router-dom'

const menuItems = [
    { label: 'Visão geral', path: '/', icon: LayoutDashboard },
    { label: 'Peso e medidas', path: '/peso', icon: Scale },
    { label: 'Alimentação', path: '/alimentacao', icon: Utensils },
    { label: 'Treinos', path: '/treinos', icon: Dumbbell },
    { label: 'Meu perfil', path: '/perfil', icon: UserRound },
]

export default function Slidebar() {
    return (
        <aside className="flex flex-col border-b border-slate-800 bg-slate-900 px-4 py-4 md:fixed md:inset-y-0 md:w-60 md:overflow-y-auto md:border-b-0 md:border-r md:px-5 md:py-7">
            <div className="mb-3 flex items-center gap-3 md:mb-9">
                <div className="rounded-xl bg-accent-soft p-2 text-accent">
                    <Activity size={22} aria-hidden="true" />
                </div>
                <p className="text-lg font-semibold tracking-tight">Fitness Analytics</p>
            </div>

            <nav aria-label="Navegação principal" className="flex flex-wrap gap-1 md:flex-col">
                {menuItems.map(({ label, path, icon: Icon }) => (
                    <NavLink
                        key={path}
                        to={path}
                        end={path === '/'}
                        className={({ isActive }) =>
                            `flex items-center gap-2 rounded-lg px-3 py-2 text-sm transition md:gap-3 md:py-3
                            ${isActive
                                ? 'bg-accent-soft font-semibold text-accent'
                                : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                            }`
                        }
                    >
                        <Icon size={18} aria-hidden="true" />
                        {label}
                    </NavLink>
                ))}
            </nav>
        </aside>
    )
}
