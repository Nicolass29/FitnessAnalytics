import { UserRound } from 'lucide-react';
import { NavLink } from 'react-router-dom';
import { Brand } from './Slidebar';

export default function Header({ showNavigation }) {
    return (
        <header className="app-toolbar sticky top-0 z-30 border-b border-slate-800">
            <div className="mx-auto flex min-h-16 max-w-7xl items-center justify-between gap-3 px-4 sm:px-8 lg:px-10">
                <div className={showNavigation ? 'min-w-0 lg:hidden' : 'min-w-0'}><Brand /></div>
                {showNavigation && (
                    <NavLink to="/perfil" className={({ isActive }) =>
                        `button-secondary ml-auto shrink-0 ${isActive ? 'border-accent text-accent' : ''}`}>
                        <UserRound size={18} aria-hidden="true" />
                        Meu perfil
                    </NavLink>
                )}
            </div>
        </header>
    );
}
