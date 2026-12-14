
import { Suspense, useLayoutEffect, useRef, useState } from 'react';
import { useLocation } from 'react-router-dom';
import Slidebar from '../layout/Slidebar';
import Header from '../layout/Header';
import { ThemeContext } from './ThemeContext';
import PageErrorBoundary from './PageErrorBoundary';

const themeKey = 'fitnessanalytics.theme';

function getSavedTheme() {
    try {
        return localStorage.getItem(themeKey) === 'dark' ? 'dark' : 'light';
    } catch {
        return 'light';
    }
}

export default function MainLayout({ children, showNavigation = false }) {
    const [theme, setTheme] = useState(getSavedTheme);
    const { pathname, hash } = useLocation();

    const main = useRef(null);
    const previousPath = useRef(pathname);

    useLayoutEffect(() => {
        if (!hash) {
            window.scrollTo(0, 0);
            if (previousPath.current !== pathname) main.current?.focus({ preventScroll: true });
        }
        previousPath.current = pathname;
    }, [pathname, hash]);

    useLayoutEffect(() => {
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
        <div className="app-shell min-h-screen">
            <a href="#main-content" className="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-50 focus:rounded-lg focus:bg-accent-fill focus:px-4 focus:py-2 focus:text-on-accent">
                Ir para o conteúdo
            </a>
            {showNavigation && <Slidebar />}

            <div className={showNavigation ? 'min-w-0 lg:ml-64' : 'min-w-0'}>
                <Header showNavigation={showNavigation} />

                <main id="main-content" ref={main} tabIndex={-1} className={showNavigation ? 'app-main' : undefined}>
                    <ThemeContext.Provider value={{ theme, changeTheme }}>
                        <PageErrorBoundary key={pathname}>
                            <Suspense fallback={<p role="status" className="page-content text-slate-400">Carregando página…</p>}>
                                {children}
                            </Suspense>
                        </PageErrorBoundary>
                    </ThemeContext.Provider>
                </main>
            </div>
        </div>
    );
}
