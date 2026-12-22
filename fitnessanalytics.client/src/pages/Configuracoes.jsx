import { useContext } from 'react';
import { Moon, Sun } from 'lucide-react';
import { Link } from 'react-router-dom';
import AccountData from '../components/layout/AccountData';
import BodyConsent from '../components/peso/BodyConsent';
import PageHeading from '../components/layout/PageHeading';
import { ThemeContext } from '../components/layout/ThemeContext';

const options = [
    { value: 'light', label: 'Claro', Icon: Sun },
    { value: 'dark', label: 'Escuro', Icon: Moon },
];

export default function Configuracoes() {
    const { theme, changeTheme } = useContext(ThemeContext);

    return (
        <div className="page-content">
            <PageHeading title="Configurações" />
            <AccountData />
            <BodyConsent />
            <section className="section-panel max-w-xl space-y-3">
                <h2 className="font-semibold">Acesso profissional</h2>
                <p className="text-sm text-slate-400">Convide seu nutricionista ou treinador, ou acompanhe as pessoas que convidaram você.</p>
                <Link to="/profissional" className="button-secondary">Abrir acesso profissional</Link>
            </section>
            <section className="section-panel max-w-xl">
                <fieldset>
                    <legend className="font-semibold">Aparência</legend>
                    <p className="mt-1 text-sm text-slate-400">O Ritmado salva sua escolha neste navegador.</p>
                    <div className="mt-4 grid grid-cols-2 gap-3">
                        {options.map(({ value, label, Icon }) => (
                            <label key={value} className="cursor-pointer">
                                <input className="peer sr-only" type="radio" name="theme" value={value}
                                    checked={theme === value} onChange={() => changeTheme(value)} />
                                <span className="button-secondary w-full justify-center peer-checked:border-accent peer-checked:bg-accent-soft peer-checked:text-accent peer-focus-visible:outline-2 peer-focus-visible:outline-offset-2 peer-focus-visible:outline-accent">
                                    <Icon size={18} aria-hidden="true" /> {label}
                                </span>
                            </label>
                        ))}
                    </div>
                </fieldset>
            </section>
        </div>
    );
}
