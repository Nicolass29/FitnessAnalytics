
import { useEffect, useState } from 'react';
import Slidebar from '../layout/Slidebar';
import Header from '../layout/Header';

const themeKey = 'fitnessanalytics.theme';

function getSavedTheme() {
    try {
        return localStorage.getItem(themeKey) === 'light' ? 'light' : 'dark';
    } catch {
        return 'dark';
    }
}

export default function MainLayout({ children }) {
    const [theme, setTheme] = useState(getSavedTheme);

    useEffect(() => {
        document.documentElement.dataset.theme = theme;
    }, [theme]);

    function changeTheme(value) {
        setTheme(value);
        try {
            localStorage.setItem(themeKey, value);
        } catch {
            // O tema continua disponível enquanto a página estiver aberta.
        }
    }

    return (
        <div className="min-h-screen bg-slate-950">
            <Slidebar />

            <div className="min-w-0 flex-1 md:ml-64">
                <Header theme={theme} onThemeChange={changeTheme} />

                <main>
                    {children}
                </main>
            </div>
        </div>
    );
}
