import './App.css';
import Dashboard from './pages/Dashboard';
import Inicio from './pages/Inicio';
import Peso from './pages/Peso';
import { BrowserRouter, Navigate, Routes, Route } from 'react-router-dom';
import Alimentacao from './pages/Alimentacao';
import Treinos, { ImportarFicha } from './pages/Treinos';
import Perfil from './pages/Perfil';
import Configuracoes from './pages/Configuracoes';
import MainLayout from './components/layout/MainLayout';
import { AuthProvider } from './auth/AuthProvider';
import { useAuth } from './auth/useAuth';
import { getSetupDestination } from './auth/setupDestination';
import ProtectedRoute from './auth/ProtectedRoute';
import AuthForm from './auth/AuthForm';

function HomeRoute() {
    const { status, user } = useAuth();
    const pending = status === 'authenticated' && getSetupDestination(user);
    if (pending) return <Navigate replace to={pending} />;
    return <MainLayout showNavigation={status === 'authenticated'}><Inicio /></MainLayout>;
}

function App() {
    return (
        <BrowserRouter>
            <AuthProvider>
                <Routes>
                    <Route path="/" element={<HomeRoute />} />
                    <Route path="/entrar" element={<Navigate replace to="/login" />} />
                    <Route element={<ProtectedRoute guestsOnly />}>
                        <Route path="/login" element={<AuthForm key="login" />} />
                        <Route path="/register" element={<AuthForm key="register" registration />} />
                    </Route>
                    <Route element={<ProtectedRoute />}>
                        <Route path="/dashboard" element={<Dashboard />} />
                        <Route path="/peso" element={<Peso />} />
                        <Route path="/alimentacao" element={<Alimentacao />} />
                        <Route path="/treinos" element={<Treinos />} />
                        <Route path="/treinos/importar" element={<ImportarFicha />} />
                        <Route path="/perfil" element={<Perfil />} />
                        <Route path="/configuracoes" element={<Configuracoes />} />
                    </Route>
                </Routes>
            </AuthProvider>
        </BrowserRouter>
    );
}

export default App;
