import { lazy, useEffect } from 'react';
import { BrowserRouter, Link, Navigate, Routes, Route, useLocation } from 'react-router-dom';
import './App.css';
import Inicio from './pages/Inicio';
import MainLayout from './components/layout/MainLayout';
import PageHeading from './components/layout/PageHeading';
import { AuthProvider } from './auth/AuthProvider';
import { useAuth } from './auth/useAuth';
import ProtectedRoute from './auth/ProtectedRoute';
import AuthForm from './auth/AuthForm';
import AdultConfirmation from './auth/AdultConfirmation';

const privateRoutes = [
    { path: '/dashboard', title: 'Visão geral', Page: lazy(() => import('./pages/Dashboard')) },
    { path: '/peso', title: 'Peso e medidas', Page: lazy(() => import('./pages/Peso')) },
    { path: '/alimentacao', title: 'Alimentação', Page: lazy(() => import('./pages/Alimentacao')) },
    { path: '/treinos', title: 'Treino de hoje', Page: lazy(() => import('./pages/Treinos')) },
    {
        path: '/treinos/importar',
        title: 'Importar minha ficha',
        Page: lazy(() => import('./pages/Treinos').then(({ ImportarFicha }) => ({ default: ImportarFicha })))
    },
    { path: '/profissional', title: 'Acesso profissional', Page: lazy(() => import('./pages/Profissional')) },
    { path: '/perfil', title: 'Meu perfil', Page: lazy(() => import('./pages/Perfil')) },
    { path: '/configuracoes', title: 'Configurações', Page: lazy(() => import('./pages/Configuracoes')) }
];

function HomeRoute() {
    const { status, user } = useAuth();
    if (status === 'authenticated' && !user.adultConfirmed) return <Navigate replace to="/confirmar-idade" />;
    return <MainLayout showNavigation={status === 'authenticated'}><Inicio /></MainLayout>;
}

function NotFound() {
    const { status, user } = useAuth();
    const isAuthenticated = status === 'authenticated' && user.adultConfirmed;
    return (
        <MainLayout showNavigation={isAuthenticated}>
            <div className="page-content">
                <PageHeading
                    title="Página não encontrada"
                    description="Confira o endereço ou volte para uma página conhecida."
                    actions={
                        <Link to={isAuthenticated ? '/dashboard' : '/'} className="button-primary">
                            {isAuthenticated ? 'Ir para a visão geral' : 'Ir para o início'}
                        </Link>
                    }
                />
            </div>
        </MainLayout>
    );
}

const routeTitles = new Map([
    ['/', ''],
    ['/login', 'Entrar'],
    ['/register', 'Criar conta'],
    ['/confirmar-email', 'Confirmar e-mail'],
    ['/confirmar-idade', 'Confirmar maioridade'],
    ...privateRoutes.map(({ path, title }) => [path, title])
]);

function AppRoutes() {
    const { pathname } = useLocation();

    useEffect(() => {
        const path = pathname.toLowerCase().replace(/\/+$/, '') || '/';
        const title = routeTitles.get(path) ?? 'Página não encontrada';
        document.title = title ? `${title} | Ritmado` : 'Ritmado';
    }, [pathname]);

    return (
        <Routes>
            <Route path="/" element={<HomeRoute />} />
            <Route path="/entrar" element={<Navigate replace to="/login" />} />
            <Route element={<ProtectedRoute guestsOnly />}>
                <Route path="/login" element={<AuthForm key="login" />} />
                <Route path="/register" element={<AuthForm key="register" registration />} />
                <Route path="/confirmar-email" element={<AuthForm key="confirm-email" confirmation />} />
            </Route>
            <Route element={<ProtectedRoute adultConfirmation />}>
                <Route path="/confirmar-idade" element={<AdultConfirmation />} />
            </Route>
            <Route element={<ProtectedRoute />}>
                {privateRoutes.map(({ path, Page }) => <Route key={path} path={path} element={<Page />} />)}
            </Route>
            <Route path="*" element={<NotFound />} />
        </Routes>
    );
}

export default function App() {
    return (
        <BrowserRouter>
            <AuthProvider><AppRoutes /></AuthProvider>
        </BrowserRouter>
    );
}