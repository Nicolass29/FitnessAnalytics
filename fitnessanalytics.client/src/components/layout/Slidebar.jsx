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
    { label: 'Dashboard', path: '/', icon: LayoutDashboard },
    { label: 'Peso e medidas', path: '/peso', icon: Scale },
    { label: 'Alimentação', path: '/alimentacao', icon: Utensils },
    { label: 'Treinos', path: '/treinos', icon: Dumbbell },
    { label: 'Meu perfil', path: '/perfil', icon: UserRound },
]

export default function Slidebar() {
    return (
        <aside className="flex flex-col border-b border-slate-800 bg-slate-950 p-4 text-white md:fixed md:h-full md:w-64 md:border-r md:p-5">

            <div className="mb-4 flex items-center gap-3 md:mb-10">
                <div className="rounded-xl bg-emerald-500 p-2 text-slate-950">
                    <Activity size={24} />
                </div>

                <div>
                    <p className="whitespace-nowrap text-lg font-bold">Fitness Analytics</p>
                    <p className="text-sm text-slate-400">
                        Gerencie seu treino e nutrição
                    </p>
                </div>
            </div>

            <p className="mb-3 hidden text-xs font-semibold uppercase tracking-wider text-slate-500 md:block">
                Menu
            </p>

            <nav aria-label="Navegação principal" className="flex flex-wrap gap-2 md:flex-col">
                {menuItems.map(({ label, path, icon: Icon }) => (
                    <NavLink
                        key={path}
                        to={path}
                        end={path === '/'}
                        className={({ isActive }) =>
                            `flex items-center gap-3 rounded-xl px-4 py-3 text-sm transition
                            ${isActive
                                ? 'bg-emerald-500/10 text-emerald-400'
                                : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                            }`
                        }
                    >
                        <Icon size={19} />
                        {label}
                    </NavLink>
                ))}
            </nav>
        </aside>
    )
}
